namespace RoboPath.Compiler;

public enum TacOpCode
{
    Label,
    Assign,
    BinaryOp,
    UnaryOp,
    Sensor,
    Goto,
    IfFalse,
    Step,
    Turn,
    Paint,
    Halt
}

public sealed record TacInstruction(
    int Index,
    TacOpCode OpCode,
    string? Target,
    string? Arg1,
    string? Operator,
    string? Arg2,
    int SourceLine)
{
    public string FormatText() => OpCode switch
    {
        TacOpCode.Label => $"{Target}:",
        TacOpCode.Assign => $"{Target} = {Arg1}",
        TacOpCode.BinaryOp => $"{Target} = {Arg1} {Operator} {Arg2}",
        TacOpCode.UnaryOp => $"{Target} = {Operator}{Arg1}",
        TacOpCode.Sensor => $"{Target} = SENSOR {Arg1}",
        TacOpCode.Goto => $"GOTO {Target}",
        TacOpCode.IfFalse => $"IF_FALSE {Arg1} GOTO {Target}",
        TacOpCode.Step => $"STEP {Arg1}",
        TacOpCode.Turn => $"TURN {Arg1}",
        TacOpCode.Paint => "PAINT",
        TacOpCode.Halt => "HALT",
        _ => OpCode.ToString()
    };

    public override string ToString() => $"{Index:D2}: {FormatText()}";
}

/// <summary>
/// Phase 4: Intermediate Code Generation.
/// Lowers the validated AST into linear Three-Address Code (TAC) using temporaries (t0, t1, ...),
/// labels (L0, L1, ...), and conditional/unconditional jumps without performing optimization.
/// </summary>
public sealed class TacGenerator
{
    private readonly List<TacInstruction> _instructions = new();
    private readonly HashSet<string> _userNames = new(StringComparer.Ordinal);
    private int _tempCounter;
    private int _labelCounter;

    public IReadOnlyList<TacInstruction> Generate(ProgramNode program)
    {
        _instructions.Clear();
        _userNames.Clear();
        _tempCounter = 0;
        _labelCounter = 0;

        foreach (var stmt in program.Statements)
        {
            CollectUserNames(stmt);
        }

        foreach (var stmt in program.Statements)
        {
            EmitStatement(stmt);
        }

        int lastLine = program.Statements.Count > 0 ? program.Statements[^1].Line : 1;
        Emit(TacOpCode.Halt, null, null, null, null, lastLine);

        return _instructions.AsReadOnly();
    }

    private string NewTemp()
    {
        string name;
        do
        {
            name = $"t{_tempCounter++}";
        } while (_userNames.Contains(name));
        return name;
    }

    private string NewLabel() => $"L{_labelCounter++}";

    private void CollectUserNames(StatementNode stmt)
    {
        switch (stmt)
        {
            case BlockNode b:
                foreach (var inner in b.Statements) CollectUserNames(inner);
                break;
            case VarDeclNode v:
                _userNames.Add(v.Name);
                if (v.Initializer is not null) CollectUserNamesExpr(v.Initializer);
                break;
            case AssignmentNode a:
                _userNames.Add(a.Name);
                CollectUserNamesExpr(a.Value);
                break;
            case StepNode s:
                foreach (var arg in s.Arguments) CollectUserNamesExpr(arg);
                break;
            case TurnNode t when t.InvalidArgument is not null:
                CollectUserNamesExpr(t.InvalidArgument);
                break;
            case PaintNode p:
                foreach (var arg in p.Arguments) CollectUserNamesExpr(arg);
                break;
            case IfNode iff:
                CollectUserNamesExpr(iff.Condition);
                CollectUserNames(iff.ThenBranch);
                if (iff.ElseBranch is not null) CollectUserNames(iff.ElseBranch);
                break;
            case WhileNode w:
                CollectUserNamesExpr(w.Condition);
                CollectUserNames(w.Body);
                break;
        }
    }

    private void CollectUserNamesExpr(ExpressionNode expr)
    {
        switch (expr)
        {
            case IdentifierExprNode id:
                _userNames.Add(id.Name);
                break;
            case UnaryExprNode un:
                CollectUserNamesExpr(un.Operand);
                break;
            case BinaryExprNode bin:
                CollectUserNamesExpr(bin.Left);
                CollectUserNamesExpr(bin.Right);
                break;
        }
    }

    private void Emit(
        TacOpCode op,
        string? target,
        string? arg1,
        string? opStr,
        string? arg2,
        int sourceLine)
    {
        _instructions.Add(new TacInstruction(
            _instructions.Count,
            op,
            target,
            arg1,
            opStr,
            arg2,
            sourceLine));
    }

    private void EmitStatement(StatementNode stmt)
    {
        switch (stmt)
        {
            case BlockNode block:
                foreach (var inner in block.Statements)
                {
                    EmitStatement(inner);
                }
                break;

            case VarDeclNode decl:
            {
                string rhs = decl.Initializer is not null
                    ? EmitExpression(decl.Initializer)
                    : "0";
                Emit(TacOpCode.Assign, decl.Name, rhs, null, null, decl.Line);
                break;
            }

            case AssignmentNode assign:
            {
                string rhs = EmitExpression(assign.Value);
                Emit(TacOpCode.Assign, assign.Name, rhs, null, null, assign.Line);
                break;
            }

            case StepNode step:
            {
                string stepsOperand = EmitExpression(step.Arguments[0]);
                Emit(TacOpCode.Step, null, stepsOperand, null, null, step.Line);
                break;
            }

            case TurnNode turn:
                Emit(TacOpCode.Turn, null, turn.Direction, null, null, turn.Line);
                break;

            case PaintNode paint:
                Emit(TacOpCode.Paint, null, null, null, null, paint.Line);
                break;

            case IfNode ifNode:
                EmitIf(ifNode);
                break;

            case WhileNode whileNode:
                EmitWhile(whileNode);
                break;
        }
    }

    private void EmitIf(IfNode ifNode)
    {
        string condTemp = EmitExpression(ifNode.Condition);
        string elseOrEndLabel = NewLabel();

        Emit(TacOpCode.IfFalse, elseOrEndLabel, condTemp, null, null, ifNode.Line);
        EmitStatement(ifNode.ThenBranch);

        if (ifNode.ElseBranch is not null)
        {
            string endLabel = NewLabel();
            Emit(TacOpCode.Goto, endLabel, null, null, null, ifNode.ElseBranch.Line);
            Emit(TacOpCode.Label, elseOrEndLabel, null, null, null, ifNode.ElseBranch.Line);
            EmitStatement(ifNode.ElseBranch);
            Emit(TacOpCode.Label, endLabel, null, null, null, ifNode.ElseBranch.Line);
        }
        else
        {
            Emit(TacOpCode.Label, elseOrEndLabel, null, null, null, ifNode.Line);
        }
    }

    private void EmitWhile(WhileNode whileNode)
    {
        string startLabel = NewLabel();
        string exitLabel = NewLabel();

        Emit(TacOpCode.Label, startLabel, null, null, null, whileNode.Line);
        string condTemp = EmitExpression(whileNode.Condition);
        Emit(TacOpCode.IfFalse, exitLabel, condTemp, null, null, whileNode.Line);
        EmitStatement(whileNode.Body);
        Emit(TacOpCode.Goto, startLabel, null, null, null, whileNode.Line);
        Emit(TacOpCode.Label, exitLabel, null, null, null, whileNode.Line);
    }

    private string EmitExpression(ExpressionNode expr)
    {
        switch (expr)
        {
            case NumberLiteralNode num:
                return num.Value.ToString();

            case BoolLiteralNode b:
                return b.Value ? "1" : "0";

            case IdentifierExprNode ident:
                return ident.Name;

            case SensorExprNode sensor:
            {
                string t = NewTemp();
                Emit(TacOpCode.Sensor, t, sensor.SensorName, null, null, sensor.Line);
                return t;
            }

            case UnaryExprNode unary:
            {
                string operand = EmitExpression(unary.Operand);
                string t = NewTemp();
                Emit(TacOpCode.UnaryOp, t, operand, unary.Operator, null, unary.Line);
                return t;
            }

            case BinaryExprNode bin:
            {
                if (bin.Operator == "&&")
                {
                    // Short-circuit AND: skip RHS when LHS is false
                    string t = NewTemp();
                    string falseLabel = NewLabel();
                    string endLabel = NewLabel();
                    string left = EmitExpression(bin.Left);
                    Emit(TacOpCode.IfFalse, falseLabel, left, null, null, bin.Line);
                    string right = EmitExpression(bin.Right);
                    Emit(TacOpCode.BinaryOp, t, right, "&&", "1", bin.Line);
                    Emit(TacOpCode.Goto, endLabel, null, null, null, bin.Line);
                    Emit(TacOpCode.Label, falseLabel, null, null, null, bin.Line);
                    Emit(TacOpCode.BinaryOp, t, "0", "&&", "0", bin.Line);
                    Emit(TacOpCode.Label, endLabel, null, null, null, bin.Line);
                    return t;
                }

                if (bin.Operator == "||")
                {
                    // Short-circuit OR: skip RHS when LHS is true
                    string t = NewTemp();
                    string evalRightLabel = NewLabel();
                    string endLabel = NewLabel();
                    string left = EmitExpression(bin.Left);
                    Emit(TacOpCode.IfFalse, evalRightLabel, left, null, null, bin.Line);
                    Emit(TacOpCode.BinaryOp, t, "1", "||", "0", bin.Line);
                    Emit(TacOpCode.Goto, endLabel, null, null, null, bin.Line);
                    Emit(TacOpCode.Label, evalRightLabel, null, null, null, bin.Line);
                    string right = EmitExpression(bin.Right);
                    Emit(TacOpCode.BinaryOp, t, right, "||", "0", bin.Line);
                    Emit(TacOpCode.Label, endLabel, null, null, null, bin.Line);
                    return t;
                }

                string lhs = EmitExpression(bin.Left);
                string rhs = EmitExpression(bin.Right);
                string temp = NewTemp();
                Emit(TacOpCode.BinaryOp, temp, lhs, bin.Operator, rhs, bin.Line);
                return temp;
            }

            default:
                return "0";
        }
    }
}
