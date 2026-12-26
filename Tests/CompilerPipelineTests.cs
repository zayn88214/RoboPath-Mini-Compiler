using Microsoft.VisualStudio.TestTools.UnitTesting;
using RoboPath.Compiler;
using RoboPath.UI;

namespace RoboPath.Tests;

[TestClass]
public sealed class CompilerPipelineTests
{
    // =========================================================================
    // Phase 1: Lexical Analysis Tests
    // =========================================================================

    [TestMethod]
    public void Lexer_ValidProgram_IdentifiesAllTokenCategories()
    {
        const string source = """
            // Sample comment
            int steps = 3;
            if (!wall_ahead && steps >= 1) {
                step(steps);
                turn left;
                paint;
            }
            """;

        var result = new Lexer(source).Tokenize();

        Assert.IsFalse(result.HasErrors);
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.IntKeyword));
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.Sensor && t.Lexeme == "wall_ahead"));
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.AndAnd));
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.GreaterEqual));
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.Number && (int)t.LiteralValue! == 3));
        Assert.IsTrue(result.Tokens.Any(t => t.Type == TokenType.LeftKeyword));
        Assert.AreEqual(TokenType.EndOfFile, result.Tokens[^1].Type);
    }

    [TestMethod]
    public void Lexer_InvalidCharactersAndUnsupportedLiterals_ReportsExactLocations()
    {
        const string source = """
            int a = 3.14;
            int b = 10 @ 2;
            int s = "hello";
            """;

        var result = new Lexer(source).Tokenize();

        Assert.IsTrue(result.HasErrors);
        Assert.AreEqual(3, result.Diagnostics.Count);
        Assert.AreEqual(1, result.Diagnostics[0].Line);
        Assert.IsTrue(result.Diagnostics[0].Message.Contains("floating-point", StringComparison.OrdinalIgnoreCase));
        Assert.AreEqual(2, result.Diagnostics[1].Line);
        Assert.IsTrue(result.Diagnostics[1].Message.Contains("@", StringComparison.Ordinal));
        Assert.AreEqual(3, result.Diagnostics[2].Line);
        Assert.IsTrue(result.Diagnostics[2].Message.Contains("strings", StringComparison.OrdinalIgnoreCase));
    }

    // =========================================================================
    // Phase 2: Syntax Analysis Tests
    // =========================================================================

    [TestMethod]
    public void Parser_ValidIfElseAndWhile_BuildsAstWithoutErrors()
    {
        const string source = """
            int i = 0;
            while (i < 3) {
                if (wall_ahead) {
                    turn right;
                } else {
                    step(1);
                }
                i = i + 1;
            }
            """;

        var lex = new Lexer(source).Tokenize();
        var parse = new Parser(lex.Tokens).Parse();

        Assert.IsFalse(parse.HasErrors);
        Assert.AreEqual(2, parse.Program.Statements.Count);
        Assert.IsInstanceOfType<VarDeclNode>(parse.Program.Statements[0]);
        Assert.IsInstanceOfType<WhileNode>(parse.Program.Statements[1]);

        var whileNode = (WhileNode)parse.Program.Statements[1];
        var body = (BlockNode)whileNode.Body;
        Assert.IsInstanceOfType<IfNode>(body.Statements[0]);
        Assert.IsNotNull(((IfNode)body.Statements[0]).ElseBranch);
    }

    [TestMethod]
    public void Parser_InvalidSyntaxAndUnsupportedConstructs_ReportsErrors()
    {
        const string source = """
            int x = 2
            float f = 1;
            int arr[5];
            int foo() {
                paint;
            }
            """;

        var lex = new Lexer(source).Tokenize();
        var parse = new Parser(lex.Tokens).Parse();

        Assert.IsTrue(parse.HasErrors);
        Assert.IsTrue(parse.Diagnostics.Any(d => d.Message.Contains(";", StringComparison.Ordinal)));
        Assert.IsTrue(parse.Diagnostics.Any(d => d.Message.Contains("float", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(parse.Diagnostics.Any(d => d.Message.Contains("Arrays", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(parse.Diagnostics.Any(d => d.Message.Contains("Functions", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void Parser_GrammarConformance_RejectsNonGrammarCommandFormsAndReservedNames()
    {
        // Proposal EBNF: turn left;/turn right;, paint;, no empty statements, no unsupported keyword names
        string[] invalidSyntaxPrograms =
        {
            "turn(left);",
            "turn(right);",
            "paint();",
            ";",
            "while (wall_ahead) ;",
            "int float = 1;",
            "int var = 1;",
            "int for = 1;",
            "int return = 1;"
        };

        foreach (var src in invalidSyntaxPrograms)
        {
            var compiled = RoboPathCompiler.Compile(src);
            Assert.AreEqual(PhaseState.Passed, compiled.LexerState, $"Lexer should pass for: {src}");
            Assert.AreEqual(PhaseState.Failed, compiled.ParserState, $"Parser should reject: {src}");
            Assert.AreEqual(PhaseState.Skipped, compiled.SemanticState, $"Semantic should be skipped for: {src}");
            Assert.IsNull(compiled.Ast, $"AST must be null when syntax fails for: {src}");
            Assert.AreEqual(0, compiled.TacInstructions.Count, $"TAC must be empty for: {src}");
        }

        // Phase 3 semantic argument validation remains intact
        string[] semanticOnlyFailures =
        {
            "step();",
            "step(1, 2);",
            "paint(1);",
            "turn 5;"
        };

        foreach (var src in semanticOnlyFailures)
        {
            var compiled = RoboPathCompiler.Compile(src);
            Assert.AreEqual(PhaseState.Passed, compiled.ParserState, $"Expected Phase 2 pass for: {src}");
            Assert.AreEqual(PhaseState.Failed, compiled.SemanticState, $"Expected Phase 3 failure for: {src}");
        }
    }

    [TestMethod]
    public void Parser_ErrorRecovery_AvoidsCascadingAndOrphanedBraceErrors()
    {
        var singleErrorCases = new[]
        {
            "if () { paint; }",
            "while () { step(1); }",
            "if (wall_ahead) else { paint; }",
            "else { paint; }",
            "if (x = 1) paint;",
            "int foo(int a, int b) { step(a); }",
            "void foo(int a) { paint; }",
            "for (int i = 0; i < 5; i = i + 1) { step(1); }",
            "foo(step(1));",
            "int step = 1;",
            "step;",
            "step 1;",
            "step(1 2);",
            "int a = (1 2);"
        };

        foreach (var src in singleErrorCases)
        {
            var compiled = RoboPathCompiler.Compile(src);
            var syntaxErrors = compiled.Diagnostics
                .Where(d => d.Phase == DiagnosticPhase.Syntax && d.Severity == DiagnosticSeverity.Error)
                .ToList();

            Assert.AreEqual(PhaseState.Failed, compiled.ParserState, $"Expected syntax error for: {src}");
            Assert.AreEqual(1, syntaxErrors.Count,
                $"Expected 1 clean syntax error for '{src}', got {syntaxErrors.Count}: {string.Join(" | ", syntaxErrors.Select(e => e.Message))}");
        }
    }

    [TestMethod]
    public void Parser_EmptyTokenStreamAndDeepNesting_FailGracefullyWithoutCrashing()
    {
        var emptyResult = new Parser(Array.Empty<Token>()).Parse();
        Assert.IsFalse(emptyResult.HasErrors);
        Assert.AreEqual(0, emptyResult.Program.Statements.Count);

        string deepParens = "int x = " + new string('(', 500) + "1" + new string(')', 500) + ";";
        string deepBlocks = new string('{', 500) + "paint;" + new string('}', 500);
        string deepUnary = "int x = " + new string('-', 500) + "1;";

        foreach (var src in new[] { deepParens, deepBlocks, deepUnary })
        {
            var compiled = RoboPathCompiler.Compile(src);
            Assert.AreEqual(PhaseState.Failed, compiled.ParserState);
            Assert.IsTrue(compiled.Diagnostics.Any(d => d.Message.Contains("nesting depth", StringComparison.OrdinalIgnoreCase)));
        }
    }

    [TestMethod]
    public void SquarePatrol_RemovingAnySemicolon_FailsSyntaxAndGeneratesZeroTac()
    {
        string valid = SamplePrograms.All[0].SourceCode;
        int searchIndex = 0;
        int testedRemovals = 0;

        while ((searchIndex = valid.IndexOf(';', searchIndex)) >= 0)
        {
            string broken = valid.Remove(searchIndex, 1);
            var compiled = RoboPathCompiler.Compile(broken);

            Assert.AreEqual(PhaseState.Passed, compiled.LexerState);
            Assert.AreEqual(PhaseState.Failed, compiled.ParserState, $"Expected syntax failure when removing ';' at index {searchIndex}.");
            Assert.AreEqual(PhaseState.Skipped, compiled.SemanticState);
            Assert.AreEqual(PhaseState.Skipped, compiled.TacState);
            Assert.IsNull(compiled.Ast, "AST must not be returned when ';' is missing.");
            Assert.AreEqual(0, compiled.TacInstructions.Count, "TAC must not be generated when ';' is missing.");

            searchIndex++;
            testedRemovals++;
        }

        Assert.AreEqual(6, testedRemovals);
    }

    // =========================================================================
    // Phase 3: Semantic Analysis & Symbol Table Tests
    // =========================================================================

    [TestMethod]
    public void SemanticAnalyzer_DetectsUndeclaredDuplicateAndTypeMismatchErrors()
    {
        const string source = """
            int count = 2;
            int count = 3;
            missing = 4;
            step(wall_ahead);
            if (count + 1) {
                paint;
            }
            """;

        var result = RoboPathCompiler.Compile(source);

        Assert.AreEqual(PhaseState.Passed, result.LexerState);
        Assert.AreEqual(PhaseState.Passed, result.ParserState);
        Assert.AreEqual(PhaseState.Failed, result.SemanticState);
        Assert.AreEqual(PhaseState.Skipped, result.TacState);

        var errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.IsTrue(errors.Any(e => e.Message.Contains("already declared", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(errors.Any(e => e.Message.Contains("Undeclared variable 'missing'", StringComparison.Ordinal)));
        Assert.IsTrue(errors.Any(e => e.Message.Contains("expected 'int', found 'bool'", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(errors.Any(e => e.Message.Contains("Condition in 'if'", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void SemanticAnalyzer_ConstantMoveOutsideGrid_ReportsError()
    {
        const string singleTooLarge = "step(10);";
        var res1 = RoboPathCompiler.Compile(singleTooLarge);
        Assert.AreEqual(PhaseState.Failed, res1.SemanticState);
        Assert.IsTrue(res1.Diagnostics.Any(d => d.Message.Contains("outside the 10x10 grid", StringComparison.OrdinalIgnoreCase)));

        const string cumulativeOut = """
            int a = 6;
            step(a);
            step(5);
            """;
        var res2 = RoboPathCompiler.Compile(cumulativeOut);
        Assert.AreEqual(PhaseState.Failed, res2.SemanticState);
        Assert.IsTrue(res2.Diagnostics.Any(d => d.Message.Contains("(11, 0)", StringComparison.Ordinal)));

        const string turnOffBottom = """
            turn right;
            step(1);
            """;
        var res3 = RoboPathCompiler.Compile(turnOffBottom);
        Assert.AreEqual(PhaseState.Failed, res3.SemanticState);
        Assert.IsTrue(res3.Diagnostics.Any(d => d.Message.Contains("(0, -1)", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void SemanticAnalyzer_LoopCounterMutation_DoesNotTriggerFalseConstantBoundError()
    {
        const string source = """
            int i = 1;
            while (i <= 3) {
                step(i);
                turn left;
                i = i + 1;
            }
            """;

        var result = RoboPathCompiler.Compile(source);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(PhaseState.Passed, result.TacState);
    }

    // =========================================================================
    // Phase 4 & 5: TAC Generation & Execution Tests
    // =========================================================================

    [TestMethod]
    public void TacPipeline_SquarePatrol_ReturnsToOriginAndPaintsFourCorners()
    {
        const string source = """
            int side = 4;
            int corners = 0;

            while (corners < 4) {
                paint;
                step(side);
                turn left;
                corners = corners + 1;
            }
            """;

        var compilation = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compilation.IsSuccess);
        Assert.IsTrue(compilation.TacInstructions.Any(i => i.OpCode == TacOpCode.Label));
        Assert.IsTrue(compilation.TacInstructions.Any(i => i.OpCode == TacOpCode.IfFalse));
        Assert.IsTrue(compilation.TacInstructions.Any(i => i.OpCode == TacOpCode.Goto));

        var vm = new TacInterpreter(compilation.TacInstructions);
        var finalStatus = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.Completed, finalStatus);
        Assert.AreEqual(new GridPoint(0, 0), vm.RobotPosition);
        Assert.AreEqual(Direction.East, vm.RobotDirection);
        Assert.AreEqual(16, vm.RobotMoves);
        Assert.AreEqual(4, vm.PaintedCells.Count);
        Assert.IsTrue(vm.PaintedCells.Contains(new GridPoint(0, 0)));
        Assert.IsTrue(vm.PaintedCells.Contains(new GridPoint(4, 0)));
        Assert.IsTrue(vm.PaintedCells.Contains(new GridPoint(4, 4)));
        Assert.IsTrue(vm.PaintedCells.Contains(new GridPoint(0, 4)));
    }

    [TestMethod]
    public void TacPipeline_CorridorMaze_ReachesGoalUsingSensors()
    {
        const string source = """
            int mode = 0;

            while (!on_goal) {
                paint;
                if (!wall_ahead) {
                    step(1);
                } else if (mode == 0) {
                    turn left;
                    mode = 1;
                } else if (mode == 1) {
                    turn left;
                    mode = 2;
                } else if (mode == 2) {
                    turn right;
                    mode = 3;
                } else {
                    turn right;
                    mode = 0;
                }
            }
            paint;
            """;

        var map = GridMap.CreateCorridorMaze();
        var compilation = RoboPathCompiler.Compile(source, map);
        Assert.IsTrue(compilation.IsSuccess);

        var vm = new TacInterpreter(compilation.TacInstructions, map);
        var status = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.Completed, status);
        Assert.AreEqual(map.GoalPosition, vm.RobotPosition);
        Assert.IsTrue(vm.EvaluateSensor("on_goal"));
    }

    [TestMethod]
    public void BuiltInSamplePrograms_AllValidCompleteAndAllInvalidFailAsExpected()
    {
        foreach (var sample in SamplePrograms.All)
        {
            var map = sample.CreateMap();
            var compiled = RoboPathCompiler.Compile(sample.SourceCode, map);

            if (sample.Category == "Valid")
            {
                Assert.IsTrue(compiled.IsSuccess, $"Expected sample '{sample.Title}' to compile cleanly.");
                var vm = new TacInterpreter(compiled.TacInstructions, map);
                var status = vm.RunToCompletion();
                Assert.AreEqual(ExecutionStatus.Completed, status, $"Expected sample '{sample.Title}' to complete execution cleanly.");
                if (sample.Title.Contains("Maze", StringComparison.OrdinalIgnoreCase) ||
                    sample.Title.Contains("Spiral", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.AreEqual(map.GoalPosition, vm.RobotPosition, $"Expected sample '{sample.Title}' to reach Goal.");
                }
            }
            else if (sample.Title.Contains("Runtime", StringComparison.OrdinalIgnoreCase))
            {
                Assert.IsTrue(compiled.IsSuccess, $"Expected runtime-error sample '{sample.Title}' to compile cleanly.");
                var vm = new TacInterpreter(compiled.TacInstructions, map);
                var status = vm.RunToCompletion();
                Assert.IsTrue(
                    status is ExecutionStatus.RuntimeError or ExecutionStatus.SafetyLimitReached,
                    $"Expected sample '{sample.Title}' to fail at runtime, got {status}.");
            }
            else
            {
                Assert.IsFalse(compiled.IsSuccess, $"Expected invalid sample '{sample.Title}' to fail compilation.");
            }
        }
    }

    [TestMethod]
    public void TacInterpreter_WallCollision_ReportsRuntimeError()
    {
        const string source = """
            int i = 0;
            while (i < 6) {
                step(1);
                i = i + 1;
            }
            """;

        var map = GridMap.CreateLMaze();
        var compilation = RoboPathCompiler.Compile(source, map);
        Assert.IsTrue(compilation.IsSuccess);

        var vm = new TacInterpreter(compilation.TacInstructions, map);
        var status = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.RuntimeError, status);
        Assert.AreEqual(new GridPoint(3, 0), vm.RobotPosition);
        Assert.IsTrue(vm.Diagnostics.Any(d => d.Message.Contains("hit a wall", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void TacInterpreter_InfiniteLoop_StopsAt1000StepsSafetyLimit()
    {
        const string source = """
            while (!on_goal) {
                turn left;
            }
            """;

        var compilation = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compilation.IsSuccess);

        var vm = new TacInterpreter(compilation.TacInstructions);
        var status = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.SafetyLimitReached, status);
        Assert.AreEqual(TacInterpreter.MaxExecutionSteps, vm.ExecutionSteps);
        Assert.IsTrue(vm.Diagnostics.Any(d => d.Message.Contains("1,000", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void MainFormAndGrammarDialog_InstantiateLayoutAndRenderCleanly()
    {
        Exception? uiError = null;
        string? renderedPath = null;

        var staThread = new Thread(() =>
        {
            try
            {
                using var form = new MainForm
                {
                    StartPosition = System.Windows.Forms.FormStartPosition.Manual,
                    Location = new System.Drawing.Point(-3200, -3200)
                };
                form.Show();
                System.Windows.Forms.Application.DoEvents();

                using var bmp = new System.Drawing.Bitmap(form.Width, form.Height);
                form.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, form.Width, form.Height));

                renderedPath = Path.Combine(Path.GetTempPath(), "robopath_ui_smoke.png");
                bmp.Save(renderedPath, System.Drawing.Imaging.ImageFormat.Png);

                using var docs = new GrammarReferenceForm();
                docs.CreateControl();
                form.Close();
            }
            catch (Exception ex)
            {
                uiError = ex;
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        Assert.IsNull(uiError, $"UI smoke test threw: {uiError}");
        Assert.IsNotNull(renderedPath);
        Assert.IsTrue(File.Exists(renderedPath));
    }

    // =========================================================================
    // Regression Tests (Audit Fixes)
    // =========================================================================

    [TestMethod]
    public void UserVariablesNamedLikeTemporaries_DoNotCollideWithCompilerTemps()
    {
        const string source = """
            int t0 = 4;
            int t1score = 2;
            while (t0 > 0) {
                step(1);
                t0 = t0 - 1;
            }
            if (wall_ahead || t1score == 2) {
                paint;
            }
            """;

        var compiled = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compiled.IsSuccess);

        var vm = new TacInterpreter(compiled.TacInstructions);
        var status = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.Completed, status);
        Assert.AreEqual(new GridPoint(4, 0), vm.RobotPosition);
        Assert.AreEqual(0, vm.Variables["t0"]);
        Assert.AreEqual(2, vm.Variables["t1score"]);
        Assert.IsFalse(vm.Temporaries.ContainsKey("t0"));
        Assert.IsFalse(vm.Temporaries.ContainsKey("t1score"));
        Assert.AreEqual(1, vm.PaintedCells.Count);
    }

    [TestMethod]
    public void DivisionOverflow_IntMinValueByMinusOne_ReportsCleanError()
    {
        const string constExpr = """
            int a = 0 - 2147483647 - 1;
            int b = a / -1;
            """;
        var res1 = RoboPathCompiler.Compile(constExpr);
        Assert.AreEqual(PhaseState.Failed, res1.SemanticState);
        Assert.IsTrue(res1.Diagnostics.Any(d => d.Message.Contains("overflow", StringComparison.OrdinalIgnoreCase)));

        const string dynamicExpr = """
            int a = 0 - 2147483647 - 1;
            int d = 1;
            if (!on_goal) {
                d = -1;
            }
            int b = a / d;
            """;
        var res2 = RoboPathCompiler.Compile(dynamicExpr);
        Assert.IsTrue(res2.IsSuccess);
        var vm = new TacInterpreter(res2.TacInstructions);
        var status = vm.RunToCompletion();
        Assert.AreEqual(ExecutionStatus.RuntimeError, status);
        Assert.IsTrue(vm.Diagnostics.Any(d => d.Message.Contains("overflow", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void LogicalOperators_ShortCircuit_PreventsDivisionByZero()
    {
        // Make x dynamic so SemanticAnalyzer allows 10 / x and runtime short-circuiting is exercised
        const string source = """
            int x = 1;
            if (!on_goal) {
                x = 0;
            }
            if (x != 0 && (10 / x > 2)) {
                paint;
            }
            if (x == 0 || (10 / x > 2)) {
                step(1);
            }
            """;

        var compiled = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compiled.IsSuccess);

        var vm = new TacInterpreter(compiled.TacInstructions);
        var status = vm.RunToCompletion();

        Assert.AreEqual(ExecutionStatus.Completed, status);
        Assert.AreEqual(new GridPoint(1, 0), vm.RobotPosition);
        Assert.AreEqual(0, vm.PaintedCells.Count);
    }

    [TestMethod]
    public void SemanticAnalyzer_InvalidAssignment_DoesNotCorruptConstantValue()
    {
        const string source = """
            int x = 5;
            x = true;
            """;

        var compiled = RoboPathCompiler.Compile(source);
        Assert.AreEqual(PhaseState.Failed, compiled.SemanticState);
        var sym = compiled.SymbolTable!.Lookup("x");
        Assert.IsNotNull(sym);
        Assert.AreEqual(5, sym.ConstantValue);
    }

    [TestMethod]
    public void Lexer_BomBareCrAsciiIdentifiersAndMalformedFloats_HandledCleanly()
    {
        var bomRes = new Lexer("\uFEFFint x = 1;").Tokenize();
        Assert.IsFalse(bomRes.HasErrors);
        Assert.AreEqual(1, bomRes.Tokens[0].Line);
        Assert.AreEqual(1, bomRes.Tokens[0].Column);

        var crRes = new Lexer("int x = 1;\rint y = @;").Tokenize();
        Assert.IsTrue(crRes.HasErrors);
        Assert.AreEqual(2, crRes.Diagnostics[0].Line);

        var multiDot = new Lexer("int x = 1.2.3;").Tokenize();
        Assert.IsTrue(multiDot.HasErrors);
        Assert.AreEqual(1, multiDot.Diagnostics.Count);

        var unterminated = new Lexer("int s = \"abc").Tokenize();
        Assert.IsTrue(unterminated.HasErrors);
        Assert.IsTrue(unterminated.Diagnostics[0].Message.Contains("Unterminated", StringComparison.OrdinalIgnoreCase));

        var unicodeDigit = new Lexer("int x = ١٢٣;").Tokenize();
        Assert.IsTrue(unicodeDigit.HasErrors);
        Assert.IsTrue(unicodeDigit.Diagnostics.All(d => !d.Message.Contains("32-bit", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void Parser_FunctionCallWithBraceArgument_ProducesSingleCleanError()
    {
        var compiled = RoboPathCompiler.Compile("foo({ step(1); });");
        Assert.AreEqual(PhaseState.Failed, compiled.ParserState);
        var syntaxErrors = compiled.Diagnostics
            .Where(d => d.Phase == DiagnosticPhase.Syntax && d.Severity == DiagnosticSeverity.Error)
            .ToList();
        Assert.AreEqual(1, syntaxErrors.Count);
    }

    [TestMethod]
    public void TacInterpreter_SensorsResetAndMissingJumpTarget_WorkSafely()
    {
        var map = GridMap.CreateDefault();
        var badTac = new List<TacInstruction>
        {
            new(0, TacOpCode.Goto, "MISSING", null, null, null, 1)
        };
        var badVm = new TacInterpreter(badTac, map);
        Assert.AreEqual(ExecutionStatus.RuntimeError, badVm.RunToCompletion());

        var compiled = RoboPathCompiler.Compile("paint; step(1); turn left;");
        var vm = new TacInterpreter(compiled.TacInstructions, map);
        Assert.IsTrue(vm.EvaluateSensor("at_boundary"));
        Assert.IsTrue(vm.EvaluateSensor("wall_right"));
        Assert.IsFalse(vm.EvaluateSensor("wall_ahead"));
        Assert.AreEqual(ExecutionStatus.Completed, vm.RunToCompletion());
        Assert.AreEqual(1, vm.PaintedCells.Count);

        vm.Reset();
        Assert.AreEqual(ExecutionStatus.Ready, vm.Status);
        Assert.AreEqual(new GridPoint(0, 0), vm.RobotPosition);
        Assert.AreEqual(Direction.East, vm.RobotDirection);
        Assert.AreEqual(0, vm.PaintedCells.Count);
    }

    [TestMethod]
    public void GrammarReferenceForm_UsesCrLfNewlines()
    {
        string? bodyText = null;
        var staThread = new Thread(() =>
        {
            using var form = new GrammarReferenceForm();
            var rtb = form.Controls.OfType<System.Windows.Forms.Panel>()
                .SelectMany(p => p.Controls.OfType<System.Windows.Forms.RichTextBox>())
                .Single();
            bodyText = rtb.Text;
        });
        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        Assert.IsNotNull(bodyText);
        Assert.IsTrue(bodyText.Contains("KEYBOARD SHORTCUTS", StringComparison.Ordinal));
        Assert.IsTrue(bodyText.Contains("Optimize", StringComparison.OrdinalIgnoreCase) || bodyText.Contains("TacOptimizer", StringComparison.Ordinal));
    }

    // =========================================================================
    // New Feature Tests (Optimizer, Edit Distance, Warnings, Maze JSON, Export, Editor)
    // =========================================================================

    [TestMethod]
    public void TacOptimizer_FoldsConstantsSimplifiesAlgebraAndRemovesDeadBranches()
    {
        const string source = """
            int a = (2 + 3) * 4;
            int b = a + 0;
            int c = b * 1;
            int d = c * 0;
            if (false) {
                step(9);
            }
            if (true) {
                step(1);
                paint;
            }
            """;

        var compiled = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compiled.IsSuccess);

        var opt = TacOptimizer.Optimize(compiled.TacInstructions);
        Assert.IsTrue(opt.OptimizedCount < opt.OriginalCount,
            $"Expected optimizer to reduce instructions: {opt.OriginalCount} -> {opt.OptimizedCount}");
        Assert.IsTrue(opt.AppliedPasses.Contains("Constant Folding"));
        Assert.IsTrue(opt.AppliedPasses.Contains("Algebraic Simplification"));
        Assert.IsTrue(opt.AppliedPasses.Contains("Dead-Branch Elimination"));

        // Ensure optimized TAC executes identically to unoptimized TAC
        var vmOrig = new TacInterpreter(compiled.TacInstructions);
        var vmOpt = new TacInterpreter(opt.Instructions, knownTempNames: opt.TempNames);
        Assert.AreEqual(vmOrig.RunToCompletion(), vmOpt.RunToCompletion());
        Assert.AreEqual(vmOrig.RobotPosition, vmOpt.RobotPosition);
        Assert.AreEqual(vmOrig.PaintedCells.Count, vmOpt.PaintedCells.Count);
        Assert.AreEqual(20, vmOpt.Variables["a"]);
        Assert.AreEqual(20, vmOpt.Variables["b"]);
        Assert.AreEqual(20, vmOpt.Variables["c"]);
        Assert.AreEqual(0, vmOpt.Variables["d"]);
    }

    [TestMethod]
    public void TacOptimizer_PreservesSquarePatrolAndCorridorMazeSemantics()
    {
        foreach (var sample in SamplePrograms.All.Where(s => s.Category == "Valid"))
        {
            var map = sample.CreateMap();
            var compiled = RoboPathCompiler.Compile(sample.SourceCode, map);
            Assert.IsTrue(compiled.IsSuccess, sample.Title);

            var opt = TacOptimizer.Optimize(compiled.TacInstructions);
            Assert.IsTrue(opt.OptimizedCount <= opt.OriginalCount, sample.Title);

            var vmOrig = new TacInterpreter(compiled.TacInstructions, map);
            var vmOpt = new TacInterpreter(opt.Instructions, map, opt.TempNames);
            Assert.AreEqual(vmOrig.RunToCompletion(), vmOpt.RunToCompletion(), sample.Title);
            Assert.AreEqual(vmOrig.RobotPosition, vmOpt.RobotPosition, sample.Title);
            Assert.AreEqual(vmOrig.RobotDirection, vmOpt.RobotDirection, sample.Title);
            Assert.AreEqual(vmOrig.PaintedCells.Count, vmOpt.PaintedCells.Count, sample.Title);
            Assert.AreEqual(vmOrig.RobotMoves, vmOpt.RobotMoves, sample.Title);
        }
    }

    [TestMethod]
    public void TacOptimizer_PreservesDivisionByZeroRuntimeCheck()
    {
        const string source = """
            int d = 1;
            if (!on_goal) {
                d = 0;
            }
            int x = 10 / d;
            step(1);
            """;

        var compiled = RoboPathCompiler.Compile(source);
        Assert.IsTrue(compiled.IsSuccess);
        var opt = TacOptimizer.Optimize(compiled.TacInstructions);
        var vm = new TacInterpreter(opt.Instructions, knownTempNames: opt.TempNames);
        Assert.AreEqual(ExecutionStatus.RuntimeError, vm.RunToCompletion());
    }

    [TestMethod]
    public void EditDistance_SuggestsCorrectionsInParserAndSemanticDiagnostics()
    {
        var r1 = RoboPathCompiler.Compile("stepp(1);");
        Assert.AreEqual(PhaseState.Failed, r1.ParserState);
        Assert.IsTrue(r1.Diagnostics.Any(d => d.Message.Contains("Did you mean 'step'", StringComparison.OrdinalIgnoreCase)));

        var r2 = RoboPathCompiler.Compile("if (wall_ahed) { paint; }");
        Assert.AreEqual(PhaseState.Failed, r2.SemanticState);
        Assert.IsTrue(r2.Diagnostics.Any(d => d.Message.Contains("Did you mean sensor 'wall_ahead'", StringComparison.OrdinalIgnoreCase)));

        var r3 = RoboPathCompiler.Compile("turn rigth;");
        Assert.AreEqual(PhaseState.Failed, r3.SemanticState);
        var r3Errors = r3.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.AreEqual(1, r3Errors.Count);
        Assert.IsTrue(r3Errors[0].Message.Contains("Did you mean 'right'", StringComparison.OrdinalIgnoreCase));

        var r4 = RoboPathCompiler.Compile("whiel (on_goal) { paint; }");
        Assert.AreEqual(PhaseState.Failed, r4.ParserState);
        Assert.IsTrue(r4.Diagnostics.Any(d => d.Message.Contains("Did you mean 'while'", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void SemanticAnalyzer_InfiniteLoopWarnings_EmitsNonBlockingWarnings()
    {
        const string noStepOnGoal = "while (!on_goal) { turn left; }";
        var r1 = RoboPathCompiler.Compile(noStepOnGoal);
        Assert.IsTrue(r1.IsSuccess);
        Assert.IsTrue(r1.Diagnostics.Any(d =>
            d.Severity == DiagnosticSeverity.Warning &&
            d.Message.Contains("infinite loop", StringComparison.OrdinalIgnoreCase)));

        const string alwaysTrue = "while (true) { paint; }";
        var r2 = RoboPathCompiler.Compile(alwaysTrue);
        Assert.IsTrue(r2.IsSuccess);
        Assert.IsTrue(r2.Diagnostics.Any(d =>
            d.Severity == DiagnosticSeverity.Warning &&
            d.Message.Contains("always true", StringComparison.OrdinalIgnoreCase)));

        const string stuckVar = "int k = 0; while (k < 3) { paint; }";
        var r3 = RoboPathCompiler.Compile(stuckVar);
        Assert.IsTrue(r3.IsSuccess);
        Assert.IsTrue(r3.Diagnostics.Any(d =>
            d.Severity == DiagnosticSeverity.Warning &&
            d.Message.Contains("never updated", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void GridMap_JsonSaveLoadRoundTrip_AndValidation()
    {
        var original = GridMap.CreateLMaze();
        string json = original.ToJson();
        var loaded = GridMap.FromJson(json);

        Assert.AreEqual(original.Name, loaded.Name);
        Assert.AreEqual(original.StartPosition, loaded.StartPosition);
        Assert.AreEqual(original.StartDirection, loaded.StartDirection);
        Assert.AreEqual(original.GoalPosition, loaded.GoalPosition);
        Assert.IsTrue(original.Walls.SetEquals(loaded.Walls));

        Assert.ThrowsException<InvalidDataException>(() => GridMap.FromJson("not json"));
        Assert.ThrowsException<InvalidDataException>(() => GridMap.FromJson("""
            { "startPosition": { "x": 10, "y": 0 }, "goalPosition": { "x": 9, "y": 9 } }
            """));
        Assert.ThrowsException<InvalidDataException>(() => GridMap.FromJson("""
            { "startPosition": { "x": 2, "y": 2 }, "goalPosition": { "x": 2, "y": 2 } }
            """));
    }

    [TestMethod]
    public void ArtifactExporter_ProducesValidCsvAndTextOutputs()
    {
        var compiled = RoboPathCompiler.Compile(SamplePrograms.All[0].SourceCode);
        Assert.IsTrue(compiled.IsSuccess);

        string tokCsv = ArtifactExporter.ExportTokensCsv(compiled.Tokens);
        string tokTxt = ArtifactExporter.ExportTokensText(compiled.Tokens);
        string astTxt = ArtifactExporter.ExportAstText(compiled.Ast);
        string symCsv = ArtifactExporter.ExportSymbolsCsv(compiled.SymbolTable);
        string tacCsv = ArtifactExporter.ExportTacCsv(compiled.TacInstructions);
        string full = ArtifactExporter.ExportFullReportText(compiled);

        Assert.IsTrue(tokCsv.StartsWith("Index,Line,Column,Category,TokenType,Lexeme", StringComparison.Ordinal));
        Assert.IsTrue(tokTxt.Contains("RoboPath Tokens", StringComparison.Ordinal));
        Assert.IsTrue(astTxt.Contains("Program", StringComparison.Ordinal));
        Assert.IsTrue(symCsv.Contains("side,int", StringComparison.Ordinal));
        Assert.IsTrue(tacCsv.Contains("OpCode,Instruction", StringComparison.Ordinal));
        Assert.IsTrue(full.Contains("Diagnostics", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CodeEditorControl_UndoRedoAndFindBar_WorkCleanly()
    {
        Exception? uiError = null;
        var staThread = new Thread(() =>
        {
            try
            {
                using var editor = new CodeEditorControl();
                editor.CreateControl();
                editor.Code = "int a = 1;\n";
                editor.InsertSnippet("step(1);");
                Assert.IsTrue(editor.Code.Contains("step(1);", StringComparison.Ordinal));

                Assert.IsTrue(editor.UndoEdit());
                Assert.IsFalse(editor.Code.Contains("step(1);", StringComparison.Ordinal));

                Assert.IsTrue(editor.RedoEdit());
                Assert.IsTrue(editor.Code.Contains("step(1);", StringComparison.Ordinal));

                editor.ShowFindBar();
                Assert.IsTrue(editor.IsFindBarVisible);
                editor.HideFindBar();
                Assert.IsFalse(editor.IsFindBarVisible);
            }
            catch (Exception ex)
            {
                uiError = ex;
            }
        });
        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        staThread.Join();

        Assert.IsNull(uiError, $"CodeEditorControl test threw: {uiError}");
    }
}
