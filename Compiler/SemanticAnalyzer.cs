namespace RoboPath.Compiler;

/// <summary>
/// Phase 3: Semantic Analysis.
/// Uses the SymbolTable to validate variable declarations, undeclared variable usage,
/// command argument types, condition types, division by zero, and constant moves outside the 10x10 grid.
/// </summary>
public sealed class SemanticAnalyzer
{
    private readonly List<CompilerDiagnostic> _diagnostics = new();
    private readonly SymbolTable _symbolTable = new();
    private readonly GridMap _gridMap;

    private bool _positionKnown;
    private int _staticX;
    private int _staticY;
    private Direction _staticDirection;

    public SemanticAnalyzer(GridMap? gridMap = null)
    {
        _gridMap = gridMap ?? GridMap.CreateDefault();
    }

    public SemanticResult Analyze(ProgramNode program)
    {
        _diagnostics.Clear();
        _positionKnown = true;
        _staticX = _gridMap.StartPosition.X;
        _staticY = _gridMap.StartPosition.Y;
        _staticDirection = _gridMap.StartDirection;

        foreach (var stmt in program.Statements)
        {
            AnalyzeStatement(stmt);
        }

        return new SemanticResult(_symbolTable, _diagnostics.AsReadOnly());
    }

    private void AnalyzeStatement(StatementNode stmt)
    {
        switch (stmt)
        {
            case BlockNode block:
                AnalyzeBlock(block, $"block@L{block.Line}");
                break;

            case VarDeclNode varDecl:
                AnalyzeVarDecl(varDecl);
                break;

            case AssignmentNode assign:
                AnalyzeAssignment(assign);
                break;

            case StepNode step:
                AnalyzeStep(step);
                break;

            case TurnNode turn:
                AnalyzeTurn(turn);
                break;

            case PaintNode paint:
                AnalyzePaint(paint);
                break;

            case IfNode ifNode:
                AnalyzeIf(ifNode);
                break;

            case WhileNode whileNode:
                AnalyzeWhile(whileNode);
                break;
        }
    }

    private void AnalyzeBlock(BlockNode block, string scopeName)
    {
        _symbolTable.PushScope(scopeName);
        foreach (var stmt in block.Statements)
        {
            AnalyzeStatement(stmt);
        }
        _symbolTable.PopScope();
    }

    private void AnalyzeVarDecl(VarDeclNode decl)
    {
        RoboType initType = RoboType.Int;
        int? constValue = null;
        bool initialized = false;

        if (decl.Initializer is not null)
        {
            initialized = true;
            (initType, constValue) = AnalyzeExpression(decl.Initializer);
            if (initType != RoboType.Int && initType != RoboType.Error)
            {
                AddError(decl.Initializer.Line, decl.Initializer.Column,
                    $"Type mismatch: cannot initialize 'int' variable '{decl.Name}' with a '{FormatType(initType)}' expression.");
                constValue = null;
            }
        }

        if (!_symbolTable.TryDeclare(
                decl.Name,
                RoboType.Int,
                decl.Line,
                decl.Column,
                initialized,
                constValue,
                out var existing))
        {
            AddError(decl.Line, decl.Column,
                $"Variable '{decl.Name}' is already declared (first declared at line {existing?.DeclaredLine}).");
        }
    }

    private void AnalyzeAssignment(AssignmentNode assign)
    {
        var symbol = _symbolTable.Lookup(assign.Name);
        var (rhsType, constVal) = AnalyzeExpression(assign.Value);

        if (symbol is null)
        {
            string hint = FormatIdentifierSuggestion(assign.Name);
            AddError(assign.Line, assign.Column,
                $"Undeclared variable '{assign.Name}'.{hint} Declare it first using 'int {assign.Name};'.");
            return;
        }

        if (rhsType != RoboType.Int && rhsType != RoboType.Error)
        {
            AddError(assign.Value.Line, assign.Value.Column,
                $"Type mismatch: cannot assign '{FormatType(rhsType)}' value to 'int' variable '{assign.Name}'.");
            return;
        }

        if (rhsType == RoboType.Error)
        {
            symbol.ConstantValue = null;
            return;
        }

        symbol.IsInitialized = true;
        symbol.ConstantValue = constVal;
    }

    private void AnalyzeStep(StepNode step)
    {
        if (step.Arguments.Count == 0)
        {
            AddError(step.Line, step.Column,
                "Command 'step' requires 1 integer argument, e.g., step(2);.");
            return;
        }

        if (step.Arguments.Count > 1)
        {
            AddError(step.Line, step.Column,
                $"Command 'step' expects exactly 1 argument, but found {step.Arguments.Count}.");
        }

        var arg = step.Arguments[0];
        var (argType, constSteps) = AnalyzeExpression(arg);

        if (argType != RoboType.Int && argType != RoboType.Error)
        {
            AddError(arg.Line, arg.Column,
                $"Invalid argument type for 'step': expected 'int', found '{FormatType(argType)}'.");
            return;
        }

        if (constSteps.HasValue)
        {
            int steps = constSteps.Value;

            if (steps <= 0)
            {
                AddError(step.Line, step.Column,
                    $"Invalid constant move 'step({steps})': step count must be at least 1.");
                return;
            }

            if (steps >= GridMap.GridSize)
            {
                AddError(step.Line, step.Column,
                    $"Constant move 'step({steps})' always moves outside the 10x10 grid (maximum valid single move is {GridMap.GridSize - 1}).");
                return;
            }

            if (_positionKnown)
            {
                var (dx, dy) = _staticDirection.ToDelta();
                int targetX = _staticX + dx * steps;
                int targetY = _staticY + dy * steps;

                if (targetX < 0 || targetX >= GridMap.GridSize || targetY < 0 || targetY >= GridMap.GridSize)
                {
                    AddError(step.Line, step.Column,
                        $"Constant move 'step({steps})' moves robot from ({_staticX}, {_staticY}) to ({targetX}, {targetY}), outside the 10x10 grid (0..9, 0..9).");
                    return;
                }

                _staticX = targetX;
                _staticY = targetY;
            }
        }
        else
        {
            // Dynamic step distance means exact static coordinates can no longer be guaranteed.
            _positionKnown = false;
        }
    }

    private void AnalyzeTurn(TurnNode turn)
    {
        if (turn.InvalidArgument is not null)
        {
            if (turn.InvalidArgument is IdentifierExprNode idExpr)
            {
                string? suggestion = EditDistance.SuggestClosest(idExpr.Name, EditDistance.Directions, maxDistance: 2);
                if (suggestion is not null)
                {
                    AddError(turn.InvalidArgument.Line, turn.InvalidArgument.Column,
                        $"Invalid direction '{idExpr.Name}' for 'turn'. Did you mean '{suggestion}'?");
                    return;
                }
            }
            var (argType, _) = AnalyzeExpression(turn.InvalidArgument);
            AddError(turn.InvalidArgument.Line, turn.InvalidArgument.Column,
                $"Invalid argument for 'turn': expected direction 'left' or 'right', found '{FormatType(argType)}'.");
            return;
        }

        if (turn.Direction is null)
        {
            AddError(turn.Line, turn.Column, "Command 'turn' requires direction 'left' or 'right'.");
            return;
        }

        if (_positionKnown)
        {
            _staticDirection = turn.Direction == "left"
                ? _staticDirection.TurnLeft()
                : _staticDirection.TurnRight();
        }
    }

    private void AnalyzePaint(PaintNode paint)
    {
        if (paint.Arguments.Count > 0)
        {
            foreach (var arg in paint.Arguments)
            {
                AnalyzeExpression(arg);
            }
            AddError(paint.Line, paint.Column,
                $"Command 'paint' does not take any arguments (found {paint.Arguments.Count}).");
        }
    }

    private void AnalyzeIf(IfNode ifNode)
    {
        var (condType, _) = AnalyzeExpression(ifNode.Condition);
        if (condType != RoboType.Bool && condType != RoboType.Error)
        {
            AddError(ifNode.Condition.Line, ifNode.Condition.Column,
                $"Condition in 'if' must be a boolean expression (sensor or comparison), found '{FormatType(condType)}'.");
        }

        // Branching makes exact robot position and mutated constants dynamic.
        _positionKnown = false;
        var assignedVars = new HashSet<string>(StringComparer.Ordinal);
        CollectAssignedVariables(ifNode.ThenBranch, assignedVars);
        if (ifNode.ElseBranch is not null)
        {
            CollectAssignedVariables(ifNode.ElseBranch, assignedVars);
        }

        _symbolTable.InvalidateConstants(assignedVars);

        _symbolTable.PushScope($"if@L{ifNode.Line}");
        AnalyzeStatementAsChild(ifNode.ThenBranch);
        _symbolTable.PopScope();

        if (ifNode.ElseBranch is not null)
        {
            _symbolTable.PushScope($"else@L{ifNode.ElseBranch.Line}");
            AnalyzeStatementAsChild(ifNode.ElseBranch);
            _symbolTable.PopScope();
        }

        _symbolTable.InvalidateConstants(assignedVars);
        _positionKnown = false;
    }

    private void AnalyzeWhile(WhileNode whileNode)
    {
        // Invalidate constants mutated inside the loop BEFORE analyzing condition/body
        // so loop counters (e.g. i = i + 1) are not treated as compile-time constants.
        var assignedVars = new HashSet<string>(StringComparer.Ordinal);
        CollectAssignedVariables(whileNode.Body, assignedVars);
        _symbolTable.InvalidateConstants(assignedVars);
        _positionKnown = false;

        var (condType, condConst) = AnalyzeExpression(whileNode.Condition);
        if (condType != RoboType.Bool && condType != RoboType.Error)
        {
            AddError(whileNode.Condition.Line, whileNode.Condition.Column,
                $"Condition in 'while' must be a boolean expression (sensor or comparison), found '{FormatType(condType)}'.");
        }
        else if (condType == RoboType.Bool)
        {
            CheckPotentialInfiniteLoop(whileNode, condConst, assignedVars);
        }

        _symbolTable.PushScope($"while@L{whileNode.Line}");
        AnalyzeStatementAsChild(whileNode.Body);
        _symbolTable.PopScope();

        _symbolTable.InvalidateConstants(assignedVars);
        _positionKnown = false;
    }

    private void AnalyzeStatementAsChild(StatementNode stmt)
    {
        if (stmt is BlockNode block)
        {
            foreach (var inner in block.Statements)
            {
                AnalyzeStatement(inner);
            }
        }
        else
        {
            AnalyzeStatement(stmt);
        }
    }

    private (RoboType Type, int? ConstValue) AnalyzeExpression(ExpressionNode expr)
    {
        switch (expr)
        {
            case NumberLiteralNode num:
                return (RoboType.Int, num.Value);

            case BoolLiteralNode b:
                return (RoboType.Bool, b.Value ? 1 : 0);

            case SensorExprNode:
                return (RoboType.Bool, null);

            case IdentifierExprNode ident:
            {
                var symbol = _symbolTable.Lookup(ident.Name);
                if (symbol is null)
                {
                    string hint = FormatIdentifierSuggestion(ident.Name);
                    AddError(ident.Line, ident.Column,
                        $"Undeclared variable '{ident.Name}'.{hint} Declare it first using 'int {ident.Name};'.");
                    return (RoboType.Error, null);
                }

                if (!symbol.IsInitialized)
                {
                    AddWarning(ident.Line, ident.Column,
                        $"Variable '{ident.Name}' may be read before assignment (defaults to 0).");
                }

                return (symbol.Type, symbol.ConstantValue);
            }

            case UnaryExprNode unary:
            {
                var (opType, opConst) = AnalyzeExpression(unary.Operand);
                if (opType == RoboType.Error) return (RoboType.Error, null);

                if (unary.Operator == "-")
                {
                    if (opType != RoboType.Int)
                    {
                        AddError(unary.Line, unary.Column,
                            $"Unary '-' requires an 'int' operand, found '{FormatType(opType)}'.");
                        return (RoboType.Error, null);
                    }
                    return (RoboType.Int, opConst.HasValue ? unchecked(-opConst.Value) : null);
                }

                if (unary.Operator == "!")
                {
                    if (opType != RoboType.Bool)
                    {
                        AddError(unary.Line, unary.Column,
                            $"Logical '!' requires a 'bool' operand, found '{FormatType(opType)}'.");
                        return (RoboType.Error, null);
                    }
                    return (RoboType.Bool, opConst.HasValue ? (opConst.Value == 0 ? 1 : 0) : null);
                }

                return (RoboType.Error, null);
            }

            case BinaryExprNode bin:
                return AnalyzeBinaryExpression(bin);

            default:
                return (RoboType.Error, null);
        }
    }

    private (RoboType Type, int? ConstValue) AnalyzeBinaryExpression(BinaryExprNode bin)
    {
        var (leftType, leftConst) = AnalyzeExpression(bin.Left);
        var (rightType, rightConst) = AnalyzeExpression(bin.Right);

        if (leftType == RoboType.Error || rightType == RoboType.Error)
        {
            return (RoboType.Error, null);
        }

        switch (bin.Operator)
        {
            case "+":
            case "-":
            case "*":
            case "/":
                if (leftType != RoboType.Int || rightType != RoboType.Int)
                {
                    AddError(bin.Line, bin.Column,
                        $"Arithmetic operator '{bin.Operator}' requires 'int' operands, found '{FormatType(leftType)}' and '{FormatType(rightType)}'.");
                    return (RoboType.Error, null);
                }

                if (bin.Operator == "/" && rightConst == 0)
                {
                    AddError(bin.Line, bin.Column,
                        "Division by zero detected in constant expression.");
                    return (RoboType.Int, null);
                }

                if (bin.Operator == "/" && leftConst == int.MinValue && rightConst == -1)
                {
                    AddError(bin.Line, bin.Column,
                        "Integer overflow detected in constant expression: cannot divide -2147483648 by -1.");
                    return (RoboType.Int, null);
                }

                if (leftConst.HasValue && rightConst.HasValue)
                {
                    int result = bin.Operator switch
                    {
                        "+" => unchecked(leftConst.Value + rightConst.Value),
                        "-" => unchecked(leftConst.Value - rightConst.Value),
                        "*" => unchecked(leftConst.Value * rightConst.Value),
                        "/" => leftConst.Value / rightConst.Value,
                        _ => 0
                    };
                    return (RoboType.Int, result);
                }

                return (RoboType.Int, null);

            case "<":
            case "<=":
            case ">":
            case ">=":
                if (leftType != RoboType.Int || rightType != RoboType.Int)
                {
                    AddError(bin.Line, bin.Column,
                        $"Relational operator '{bin.Operator}' requires 'int' operands, found '{FormatType(leftType)}' and '{FormatType(rightType)}'.");
                    return (RoboType.Error, null);
                }

                if (leftConst.HasValue && rightConst.HasValue)
                {
                    bool cmp = bin.Operator switch
                    {
                        "<" => leftConst.Value < rightConst.Value,
                        "<=" => leftConst.Value <= rightConst.Value,
                        ">" => leftConst.Value > rightConst.Value,
                        ">=" => leftConst.Value >= rightConst.Value,
                        _ => false
                    };
                    return (RoboType.Bool, cmp ? 1 : 0);
                }

                return (RoboType.Bool, null);

            case "==":
            case "!=":
                if (leftType != rightType)
                {
                    AddError(bin.Line, bin.Column,
                        $"Equality operator '{bin.Operator}' cannot compare '{FormatType(leftType)}' with '{FormatType(rightType)}'.");
                    return (RoboType.Error, null);
                }

                if (leftConst.HasValue && rightConst.HasValue)
                {
                    bool eq = bin.Operator == "=="
                        ? leftConst.Value == rightConst.Value
                        : leftConst.Value != rightConst.Value;
                    return (RoboType.Bool, eq ? 1 : 0);
                }

                return (RoboType.Bool, null);

            case "&&":
            case "||":
                if (leftType != RoboType.Bool || rightType != RoboType.Bool)
                {
                    AddError(bin.Line, bin.Column,
                        $"Logical operator '{bin.Operator}' requires 'bool' operands, found '{FormatType(leftType)}' and '{FormatType(rightType)}'.");
                    return (RoboType.Error, null);
                }

                if (leftConst.HasValue && rightConst.HasValue)
                {
                    bool logical = bin.Operator == "&&"
                        ? (leftConst.Value != 0 && rightConst.Value != 0)
                        : (leftConst.Value != 0 || rightConst.Value != 0);
                    return (RoboType.Bool, logical ? 1 : 0);
                }

                return (RoboType.Bool, null);

            default:
                return (RoboType.Error, null);
        }
    }

    private static void CollectAssignedVariables(StatementNode stmt, HashSet<string> target)
    {
        switch (stmt)
        {
            case BlockNode block:
                foreach (var inner in block.Statements)
                {
                    CollectAssignedVariables(inner, target);
                }
                break;

            case AssignmentNode assign:
                target.Add(assign.Name);
                break;

            case IfNode ifNode:
                CollectAssignedVariables(ifNode.ThenBranch, target);
                if (ifNode.ElseBranch is not null)
                {
                    CollectAssignedVariables(ifNode.ElseBranch, target);
                }
                break;

            case WhileNode whileNode:
                CollectAssignedVariables(whileNode.Body, target);
                break;
        }
    }

    private void CheckPotentialInfiniteLoop(
        WhileNode whileNode,
        int? condConst,
        HashSet<string> assignedVars)
    {
        bool hasStep = ContainsStep(whileNode.Body);
        var condSensors = new HashSet<string>(StringComparer.Ordinal);
        var condVars = new HashSet<string>(StringComparer.Ordinal);
        CollectConditionDeps(whileNode.Condition, condSensors, condVars);

        if (condSensors.Count == 0 && condVars.Count > 0 && !condVars.Any(assignedVars.Contains))
        {
            string names = string.Join(", ", condVars.OrderBy(v => v, StringComparer.Ordinal));
            AddWarning(whileNode.Line, whileNode.Column,
                $"Potential infinite loop: condition variable(s) ({names}) are never updated inside the loop body.");
            return;
        }

        if (condConst == 1)
        {
            string reason = hasStep
                ? "condition is always true; loop will continue until a runtime collision or the 1,000-step safety limit."
                : "condition is always true and the body never calls 'step(...)'; loop will hit the 1,000-step safety limit.";
            AddWarning(whileNode.Line, whileNode.Column, $"Potential infinite loop: {reason}");
            return;
        }

        if (condSensors.Contains("on_goal") && condSensors.Count == 1 && condVars.Count == 0 && !hasStep)
        {
            AddWarning(whileNode.Line, whileNode.Column,
                "Potential infinite loop: 'while' checks 'on_goal' but its body never calls 'step(...)'. The robot may spin until the 1,000-step safety limit.");
        }
    }

    private static bool ContainsStep(StatementNode stmt)
    {
        return stmt switch
        {
            StepNode => true,
            BlockNode b => b.Statements.Any(ContainsStep),
            IfNode iff => ContainsStep(iff.ThenBranch) || (iff.ElseBranch is not null && ContainsStep(iff.ElseBranch)),
            WhileNode w => ContainsStep(w.Body),
            _ => false
        };
    }

    private static void CollectConditionDeps(
        ExpressionNode expr,
        HashSet<string> sensors,
        HashSet<string> vars)
    {
        switch (expr)
        {
            case SensorExprNode s:
                sensors.Add(s.SensorName);
                break;
            case IdentifierExprNode id:
                vars.Add(id.Name);
                break;
            case UnaryExprNode un:
                CollectConditionDeps(un.Operand, sensors, vars);
                break;
            case BinaryExprNode bin:
                CollectConditionDeps(bin.Left, sensors, vars);
                CollectConditionDeps(bin.Right, sensors, vars);
                break;
        }
    }

    private string FormatIdentifierSuggestion(string name)
    {
        var sensorSuggestion = EditDistance.SuggestClosest(name, EditDistance.Sensors, maxDistance: name.Length >= 7 ? 3 : 2);
        var varNames = _symbolTable.AllSymbols.Select(s => s.Name).ToList();
        var bestOverall = EditDistance.SuggestClosest(name, EditDistance.Sensors, varNames, new[] { "true", "false" });
        if (bestOverall is null) return string.Empty;

        string kind = EditDistance.Sensors.Contains(bestOverall)
            ? "sensor "
            : (bestOverall is "true" or "false" ? "boolean literal " : string.Empty);
        if (sensorSuggestion == bestOverall) kind = "sensor ";
        return $" Did you mean {kind}'{bestOverall}'?";
    }

    private static string FormatType(RoboType type) => type switch
    {
        RoboType.Int => "int",
        RoboType.Bool => "bool",
        _ => "error"
    };

    private void AddError(int line, int column, string message)
    {
        _diagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Semantic,
            DiagnosticSeverity.Error,
            line,
            column,
            message));
    }

    private void AddWarning(int line, int column, string message)
    {
        _diagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Semantic,
            DiagnosticSeverity.Warning,
            line,
            column,
            message));
    }
}

public sealed record SemanticResult(
    SymbolTable SymbolTable,
    IReadOnlyList<CompilerDiagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
