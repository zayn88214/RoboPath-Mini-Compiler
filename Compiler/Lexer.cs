using System.Globalization;
using System.Text;

namespace RoboPath.Compiler;

/// <summary>
/// Phase 1: Lexical Analysis.
/// Scans RoboPath source code into a stream of typed tokens while reporting invalid characters
/// and unsupported literals with exact line and column coordinates.
/// </summary>
public sealed class Lexer
{
    private static readonly Dictionary<string, TokenType> Keywords = new(StringComparer.Ordinal)
    {
        ["int"] = TokenType.IntKeyword,
        ["if"] = TokenType.IfKeyword,
        ["else"] = TokenType.ElseKeyword,
        ["while"] = TokenType.WhileKeyword,
        ["step"] = TokenType.StepKeyword,
        ["turn"] = TokenType.TurnKeyword,
        ["paint"] = TokenType.PaintKeyword,
        ["left"] = TokenType.LeftKeyword,
        ["right"] = TokenType.RightKeyword,
        ["true"] = TokenType.BoolLiteral,
        ["false"] = TokenType.BoolLiteral
    };

    private static readonly HashSet<string> Sensors = new(StringComparer.Ordinal)
    {
        "wall_ahead",
        "on_goal",
        "wall_left",
        "wall_right",
        "at_boundary"
    };

    private readonly string _source;
    private readonly List<Token> _tokens = new();
    private readonly List<CompilerDiagnostic> _diagnostics = new();

    private int _index;
    private int _line = 1;
    private int _column = 1;

    public Lexer(string source)
    {
        _source = source ?? string.Empty;
    }

    public LexerResult Tokenize()
    {
        _tokens.Clear();
        _diagnostics.Clear();
        _index = 0;
        _line = 1;
        _column = 1;

        // Ignore optional leading UTF-8 BOM without shifting line/column coordinates
        if (!IsAtEnd && Current == '\uFEFF')
        {
            _index++;
        }

        while (!IsAtEnd)
        {
            SkipWhitespaceAndComments();
            if (IsAtEnd) break;

            int startLine = _line;
            int startCol = _column;
            char ch = Current;

            if (IsIdentifierStart(ch))
            {
                ReadIdentifierOrKeyword(startLine, startCol);
                continue;
            }

            if (char.IsAsciiDigit(ch))
            {
                ReadNumber(startLine, startCol);
                continue;
            }

            if (ch == '"' || ch == '\'')
            {
                ReadUnsupportedStringLiteral(ch, startLine, startCol);
                continue;
            }

            ReadOperatorOrSeparator(startLine, startCol);
        }

        _tokens.Add(new Token(TokenType.EndOfFile, "EOF", _line, _column));
        return new LexerResult(_tokens.AsReadOnly(), _diagnostics.AsReadOnly());
    }

    private bool IsAtEnd => _index >= _source.Length;
    private char Current => IsAtEnd ? '\0' : _source[_index];
    private char Peek(int offset = 1) => (_index + offset < _source.Length) ? _source[_index + offset] : '\0';

    private char Advance()
    {
        char ch = _source[_index++];
        if (ch == '\r')
        {
            if (!IsAtEnd && _source[_index] == '\n')
            {
                _index++;
            }
            _line++;
            _column = 1;
        }
        else if (ch == '\n')
        {
            _line++;
            _column = 1;
        }
        else
        {
            _column++;
        }
        return ch;
    }

    private void SkipWhitespaceAndComments()
    {
        while (!IsAtEnd)
        {
            char ch = Current;

            if (ch == ' ' || ch == '\t' || ch == '\r' || ch == '\n')
            {
                Advance();
                continue;
            }

            // Single-line comment //
            if (ch == '/' && Peek() == '/')
            {
                while (!IsAtEnd && Current != '\n' && Current != '\r')
                {
                    Advance();
                }
                continue;
            }

            // Multi-line comment /* ... */
            if (ch == '/' && Peek() == '*')
            {
                int commentLine = _line;
                int commentCol = _column;
                Advance(); // '/'
                Advance(); // '*'

                bool closed = false;
                while (!IsAtEnd)
                {
                    if (Current == '*' && Peek() == '/')
                    {
                        Advance();
                        Advance();
                        closed = true;
                        break;
                    }
                    Advance();
                }

                if (!closed)
                {
                    AddError(commentLine, commentCol, "Unterminated block comment '/* ... */'.");
                }
                continue;
            }

            break;
        }
    }

    private void ReadIdentifierOrKeyword(int startLine, int startCol)
    {
        var sb = new StringBuilder();
        while (!IsAtEnd && IsIdentifierPart(Current))
        {
            sb.Append(Advance());
        }

        string text = sb.ToString();

        if (Sensors.Contains(text))
        {
            _tokens.Add(new Token(TokenType.Sensor, text, startLine, startCol, text));
            return;
        }

        if (Keywords.TryGetValue(text, out TokenType kwType))
        {
            object? literal = kwType == TokenType.BoolLiteral ? text == "true" : null;
            _tokens.Add(new Token(kwType, text, startLine, startCol, literal));
            return;
        }

        _tokens.Add(new Token(TokenType.Identifier, text, startLine, startCol));
    }

    private void ReadNumber(int startLine, int startCol)
    {
        var sb = new StringBuilder();
        while (!IsAtEnd && char.IsAsciiDigit(Current))
        {
            sb.Append(Advance());
        }

        // Detect unsupported floating-point literals like 3.14 or malformed 1.2.3
        if (!IsAtEnd && Current == '.' && char.IsAsciiDigit(Peek()))
        {
            while (!IsAtEnd && Current == '.' && char.IsAsciiDigit(Peek()))
            {
                sb.Append(Advance()); // '.'
                while (!IsAtEnd && char.IsAsciiDigit(Current))
                {
                    sb.Append(Advance());
                }
            }
            AddError(startLine, startCol,
                $"Invalid literal '{sb}': floating-point numbers are not supported; RoboPath only supports 'int'.");
            return;
        }

        // Detect malformed tokens like 12abc
        if (!IsAtEnd && IsIdentifierStart(Current))
        {
            while (!IsAtEnd && IsIdentifierPart(Current))
            {
                sb.Append(Advance());
            }
            AddError(startLine, startCol,
                $"Invalid token '{sb}': identifiers cannot start with a digit.");
            return;
        }

        string lexeme = sb.ToString();
        if (!int.TryParse(lexeme, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
        {
            AddError(startLine, startCol,
                $"Integer literal '{lexeme}' exceeds the 32-bit signed integer range.");
            value = 0;
        }

        _tokens.Add(new Token(TokenType.Number, lexeme, startLine, startCol, value));
    }

    private void ReadUnsupportedStringLiteral(char quote, int startLine, int startCol)
    {
        var sb = new StringBuilder();
        sb.Append(Advance()); // opening quote
        while (!IsAtEnd && Current != quote && Current != '\n' && Current != '\r')
        {
            sb.Append(Advance());
        }
        bool closed = false;
        if (!IsAtEnd && Current == quote)
        {
            sb.Append(Advance());
            closed = true;
        }

        string prefix = closed ? "Unexpected literal" : "Unterminated literal";
        AddError(startLine, startCol,
            $"{prefix} {sb}: strings and characters are excluded from RoboPath (only 'int' is supported).");
    }

    private void ReadOperatorOrSeparator(int startLine, int startCol)
    {
        char ch = Advance();

        switch (ch)
        {
            case '+': _tokens.Add(new Token(TokenType.Plus, "+", startLine, startCol)); break;
            case '-': _tokens.Add(new Token(TokenType.Minus, "-", startLine, startCol)); break;
            case '*': _tokens.Add(new Token(TokenType.Star, "*", startLine, startCol)); break;
            case '/': _tokens.Add(new Token(TokenType.Slash, "/", startLine, startCol)); break;
            case '(': _tokens.Add(new Token(TokenType.LeftParen, "(", startLine, startCol)); break;
            case ')': _tokens.Add(new Token(TokenType.RightParen, ")", startLine, startCol)); break;
            case '{': _tokens.Add(new Token(TokenType.LeftBrace, "{", startLine, startCol)); break;
            case '}': _tokens.Add(new Token(TokenType.RightBrace, "}", startLine, startCol)); break;
            case '[': _tokens.Add(new Token(TokenType.LeftBracket, "[", startLine, startCol)); break;
            case ']': _tokens.Add(new Token(TokenType.RightBracket, "]", startLine, startCol)); break;
            case ';': _tokens.Add(new Token(TokenType.Semicolon, ";", startLine, startCol)); break;
            case ',': _tokens.Add(new Token(TokenType.Comma, ",", startLine, startCol)); break;

            case '=':
                if (Current == '=')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.EqualEqual, "==", startLine, startCol));
                }
                else
                {
                    _tokens.Add(new Token(TokenType.Assign, "=", startLine, startCol));
                }
                break;

            case '!':
                if (Current == '=')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.NotEqual, "!=", startLine, startCol));
                }
                else
                {
                    _tokens.Add(new Token(TokenType.Bang, "!", startLine, startCol));
                }
                break;

            case '<':
                if (Current == '=')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.LessEqual, "<=", startLine, startCol));
                }
                else
                {
                    _tokens.Add(new Token(TokenType.Less, "<", startLine, startCol));
                }
                break;

            case '>':
                if (Current == '=')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.GreaterEqual, ">=", startLine, startCol));
                }
                else
                {
                    _tokens.Add(new Token(TokenType.Greater, ">", startLine, startCol));
                }
                break;

            case '&':
                if (Current == '&')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.AndAnd, "&&", startLine, startCol));
                }
                else
                {
                    AddError(startLine, startCol, "Invalid operator '&'. Did you mean logical AND '&&'?");
                }
                break;

            case '|':
                if (Current == '|')
                {
                    Advance();
                    _tokens.Add(new Token(TokenType.OrOr, "||", startLine, startCol));
                }
                else
                {
                    AddError(startLine, startCol, "Invalid operator '|'. Did you mean logical OR '||'?");
                }
                break;

            case '.':
                AddError(startLine, startCol, "Unexpected character '.'. Floating-point values and member access are not supported.");
                break;

            default:
                AddError(startLine, startCol, $"Invalid character '{ch}' (U+{(int)ch:X4}) in source input.");
                break;
        }
    }

    private void AddError(int line, int column, string message)
    {
        _diagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Lexical,
            DiagnosticSeverity.Error,
            line,
            column,
            message));
    }

    private static bool IsIdentifierStart(char c) =>
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
    private static bool IsIdentifierPart(char c) =>
        IsIdentifierStart(c) || char.IsAsciiDigit(c);
}

public sealed record LexerResult(
    IReadOnlyList<Token> Tokens,
    IReadOnlyList<CompilerDiagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
