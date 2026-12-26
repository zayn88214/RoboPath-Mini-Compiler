namespace RoboPath.Compiler;

public enum TokenType
{
    // Keywords
    IntKeyword,
    IfKeyword,
    ElseKeyword,
    WhileKeyword,
    StepKeyword,
    TurnKeyword,
    PaintKeyword,
    LeftKeyword,
    RightKeyword,

    // Sensors & boolean literals
    Sensor,
    BoolLiteral,

    // Identifiers & literals
    Identifier,
    Number,

    // Arithmetic & assignment operators
    Plus,
    Minus,
    Star,
    Slash,
    Assign,

    // Relational & logical operators
    EqualEqual,
    NotEqual,
    Less,
    LessEqual,
    Greater,
    GreaterEqual,
    AndAnd,
    OrOr,
    Bang,

    // Separators
    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    LeftBracket,
    RightBracket,
    Semicolon,
    Comma,

    EndOfFile
}

public enum TokenCategory
{
    Keyword,
    Sensor,
    Identifier,
    Literal,
    Operator,
    Separator,
    EndOfFile
}

public sealed record Token(
    TokenType Type,
    string Lexeme,
    int Line,
    int Column,
    object? LiteralValue = null)
{
    public TokenCategory Category => Type switch
    {
        TokenType.IntKeyword or TokenType.IfKeyword or TokenType.ElseKeyword or TokenType.WhileKeyword
            or TokenType.StepKeyword or TokenType.TurnKeyword or TokenType.PaintKeyword
            or TokenType.LeftKeyword or TokenType.RightKeyword => TokenCategory.Keyword,

        TokenType.Sensor => TokenCategory.Sensor,

        TokenType.Identifier => TokenCategory.Identifier,

        TokenType.Number or TokenType.BoolLiteral => TokenCategory.Literal,

        TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Assign
            or TokenType.EqualEqual or TokenType.NotEqual or TokenType.Less or TokenType.LessEqual
            or TokenType.Greater or TokenType.GreaterEqual or TokenType.AndAnd or TokenType.OrOr
            or TokenType.Bang => TokenCategory.Operator,

        TokenType.LeftParen or TokenType.RightParen or TokenType.LeftBrace or TokenType.RightBrace
            or TokenType.LeftBracket or TokenType.RightBracket or TokenType.Semicolon
            or TokenType.Comma => TokenCategory.Separator,

        _ => TokenCategory.EndOfFile
    };

    public override string ToString() => $"{Type}('{Lexeme}') @ {Line}:{Column}";
}
