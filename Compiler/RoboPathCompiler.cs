namespace RoboPath.Compiler;

public enum PhaseState
{
    Pending,
    Passed,
    Failed,
    Skipped
}

public sealed record CompilationResult(
    PhaseState LexerState,
    PhaseState ParserState,
    PhaseState SemanticState,
    PhaseState TacState,
    IReadOnlyList<Token> Tokens,
    ProgramNode? Ast,
    SymbolTable? SymbolTable,
    IReadOnlyList<TacInstruction> TacInstructions,
    IReadOnlyList<CompilerDiagnostic> Diagnostics)
{
    public bool IsSuccess =>
        LexerState == PhaseState.Passed &&
        ParserState == PhaseState.Passed &&
        SemanticState == PhaseState.Passed &&
        TacState == PhaseState.Passed;
}

/// <summary>
/// Orchestrates Phases 1 through 4 of the RoboPath compiler pipeline:
/// Lexer -> Parser -> SemanticAnalyzer -> TacGenerator.
/// </summary>
public static class RoboPathCompiler
{
    public static CompilationResult Compile(string source, GridMap? gridMap = null)
    {
        var allDiagnostics = new List<CompilerDiagnostic>();

        // Phase 1: Lexical Analysis
        var lexer = new Lexer(source);
        var lexResult = lexer.Tokenize();
        allDiagnostics.AddRange(lexResult.Diagnostics);

        if (lexResult.HasErrors)
        {
            return new CompilationResult(
                PhaseState.Failed,
                PhaseState.Skipped,
                PhaseState.Skipped,
                PhaseState.Skipped,
                lexResult.Tokens,
                null,
                null,
                Array.Empty<TacInstruction>(),
                allDiagnostics);
        }

        // Phase 2: Syntax Analysis
        var parser = new Parser(lexResult.Tokens);
        var parseResult = parser.Parse();
        allDiagnostics.AddRange(parseResult.Diagnostics);

        if (parseResult.HasErrors)
        {
            return new CompilationResult(
                PhaseState.Passed,
                PhaseState.Failed,
                PhaseState.Skipped,
                PhaseState.Skipped,
                lexResult.Tokens,
                null,
                null,
                Array.Empty<TacInstruction>(),
                allDiagnostics);
        }

        // Phase 3: Semantic Analysis
        var semantic = new SemanticAnalyzer(gridMap);
        var semanticResult = semantic.Analyze(parseResult.Program);
        allDiagnostics.AddRange(semanticResult.Diagnostics);

        if (semanticResult.HasErrors)
        {
            return new CompilationResult(
                PhaseState.Passed,
                PhaseState.Passed,
                PhaseState.Failed,
                PhaseState.Skipped,
                lexResult.Tokens,
                parseResult.Program,
                semanticResult.SymbolTable,
                Array.Empty<TacInstruction>(),
                allDiagnostics);
        }

        // Phase 4: Intermediate Code (TAC) Generation
        var tacGen = new TacGenerator();
        var tac = tacGen.Generate(parseResult.Program);

        allDiagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.IntermediateCode,
            DiagnosticSeverity.Success,
            0,
            0,
            $"Compilation succeeded: {lexResult.Tokens.Count - 1} tokens, {parseResult.Program.Statements.Count} top-level statements, {tac.Count} TAC instructions generated."));

        return new CompilationResult(
            PhaseState.Passed,
            PhaseState.Passed,
            PhaseState.Passed,
            PhaseState.Passed,
            lexResult.Tokens,
            parseResult.Program,
            semanticResult.SymbolTable,
            tac,
            allDiagnostics);
    }
}
