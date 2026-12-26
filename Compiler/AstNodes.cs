namespace RoboPath.Compiler;

public abstract record AstNode(int Line, int Column)
{
    public abstract string NodeLabel { get; }
}

public sealed record ProgramNode(
    IReadOnlyList<StatementNode> Statements,
    int Line = 1,
    int Column = 1) : AstNode(Line, Column)
{
    public override string NodeLabel => $"Program ({Statements.Count} statements)";
}

public abstract record StatementNode(int Line, int Column) : AstNode(Line, Column);

public sealed record BlockNode(
    IReadOnlyList<StatementNode> Statements,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => $"Block ({Statements.Count} statements)";
}

public sealed record VarDeclNode(
    string TypeName,
    string Name,
    ExpressionNode? Initializer,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => Initializer is null
        ? $"VarDecl: {TypeName} {Name}"
        : $"VarDecl: {TypeName} {Name} = ...";
}

public sealed record AssignmentNode(
    string Name,
    ExpressionNode Value,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => $"Assign: {Name} = ...";
}

public sealed record StepNode(
    IReadOnlyList<ExpressionNode> Arguments,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => $"Step ({Arguments.Count} arg)";
}

public sealed record TurnNode(
    string? Direction,
    ExpressionNode? InvalidArgument,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => Direction is not null
        ? $"Turn: {Direction}"
        : "Turn: <invalid>";
}

public sealed record PaintNode(
    IReadOnlyList<ExpressionNode> Arguments,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => Arguments.Count == 0
        ? "Paint"
        : $"Paint ({Arguments.Count} invalid args)";
}

public sealed record IfNode(
    ExpressionNode Condition,
    StatementNode ThenBranch,
    StatementNode? ElseBranch,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => ElseBranch is null ? "If" : "If / Else";
}

public sealed record WhileNode(
    ExpressionNode Condition,
    StatementNode Body,
    int Line,
    int Column) : StatementNode(Line, Column)
{
    public override string NodeLabel => "While";
}

public abstract record ExpressionNode(int Line, int Column) : AstNode(Line, Column);

public sealed record BinaryExprNode(
    ExpressionNode Left,
    string Operator,
    ExpressionNode Right,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"BinaryOp ({Operator})";
}

public sealed record UnaryExprNode(
    string Operator,
    ExpressionNode Operand,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"UnaryOp ({Operator})";
}

public sealed record NumberLiteralNode(
    int Value,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"IntLiteral: {Value}";
}

public sealed record BoolLiteralNode(
    bool Value,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"BoolLiteral: {(Value ? "true" : "false")}";
}

public sealed record SensorExprNode(
    string SensorName,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"Sensor: {SensorName}";
}

public sealed record IdentifierExprNode(
    string Name,
    int Line,
    int Column) : ExpressionNode(Line, Column)
{
    public override string NodeLabel => $"Identifier: {Name}";
}
