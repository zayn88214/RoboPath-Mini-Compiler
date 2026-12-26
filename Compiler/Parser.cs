namespace RoboPath.Compiler;

/// <summary>
/// Phase 2: Syntax Analysis.
/// Recursive-descent parser validating the RoboPath grammar and constructing an AST.
/// Includes clear diagnostics for unsupported constructs (functions, arrays, non-int types)
/// and panic-mode synchronization for error recovery.
/// </summary>
public sealed class Parser
{
    private const int MaxNestingDepth = 128;

    private static readonly Token SyntheticEof = new(TokenType.EndOfFile, "EOF", 1, 1);

    private static readonly HashSet<string> UnsupportedTypes = new(StringComparer.Ordinal)
    {
        "float", "double", "decimal", "string", "char", "bool", "boolean", "void", "var"
    };

    private readonly IReadOnlyList<Token> _tokens;
    private readonly List<CompilerDiagnostic> _diagnostics = new();
    private int _position;
    private int _nestingDepth;
    private bool _depthLimitExceeded;

    public Parser(IReadOnlyList<Token> tokens)
    {
        _tokens = tokens ?? throw new ArgumentNullException(nameof(tokens));
    }

    public ParseResult Parse()
    {
        _diagnostics.Clear();
        _position = 0;
        _nestingDepth = 0;
        _depthLimitExceeded = false;

        var statements = new List<StatementNode>();
        while (!IsAtEnd && !_depthLimitExceeded)
        {
            var stmt = ParseStatement();
            if (stmt is not null)
            {
                statements.Add(stmt);
            }
        }

        var program = new ProgramNode(statements);
        return new ParseResult(program, _diagnostics.AsReadOnly());
    }

    private Token Current => _tokens.Count == 0
        ? SyntheticEof
        : (_position < _tokens.Count ? _tokens[_position] : _tokens[^1]);
    private Token Peek(int offset = 1) =>
        _tokens.Count == 0
            ? SyntheticEof
            : ((_position + offset < _tokens.Count) ? _tokens[_position + offset] : _tokens[^1]);
    private bool IsAtEnd => Current.Type == TokenType.EndOfFile;

    private Token Advance()
    {
        var token = Current;
        if (!IsAtEnd) _position++;
        return token;
    }

    private bool Check(TokenType type) => Current.Type == type;

    private bool Match(params TokenType[] types)
    {
        foreach (var type in types)
        {
            if (Check(type))
            {
                Advance();
                return true;
            }
        }
        return false;
    }

    private Token Consume(TokenType expected, string errorMessage)
    {
        if (Check(expected))
        {
            return Advance();
        }

        AddError(Current.Line, Current.Column, errorMessage);
        return Current;
    }

    private StatementNode? ParseStatement()
    {
        try
        {
            return Current.Type switch
            {
                TokenType.IntKeyword => ParseVarDeclaration(),
                TokenType.IfKeyword => ParseIfStatement(),
                TokenType.WhileKeyword => ParseWhileStatement(),
                TokenType.StepKeyword => ParseStepStatement(),
                TokenType.TurnKeyword => ParseTurnStatement(),
                TokenType.PaintKeyword => ParsePaintStatement(),
                TokenType.LeftBrace => ParseBlockStatement(),
                TokenType.Identifier => ParseIdentifierLedStatement(),
                TokenType.ElseKeyword => HandleUnexpectedElse(),
                TokenType.Semicolon => SkipEmptySemicolon(),
                _ => HandleUnexpectedStatementToken()
            };
        }
        catch (ParseSyncException)
        {
            Synchronize();
            return null;
        }
    }

    private StatementNode? HandleUnexpectedElse()
    {
        var tok = Advance();
        AddError(tok.Line, tok.Column, "Unexpected 'else' without a matching 'if' statement.");
        Synchronize();
        return null;
    }

    private StatementNode? SkipEmptySemicolon()
    {
        var tok = Advance();
        AddError(tok.Line, tok.Column, "Unexpected empty statement ';'.");
        return null;
    }

    private StatementNode? HandleUnexpectedStatementToken()
    {
        var tok = Current;
        AddError(tok.Line, tok.Column, $"Unexpected token '{tok.Lexeme}' at start of statement.");
        Advance();
        Synchronize();
        return null;
    }

    private StatementNode? ParseIdentifierLedStatement()
    {
        var ident = Current;

        if (UnsupportedTypes.Contains(ident.Lexeme))
        {
            Advance();
            AddError(ident.Line, ident.Column,
                $"Unsupported type '{ident.Lexeme}': only 'int' variables are supported in RoboPath.");
            if (Check(TokenType.Identifier) && Peek().Type == TokenType.LeftParen)
            {
                Advance(); // function name
                SkipBalancedParens();
            }
            Synchronize();
            return null;
        }

        if (string.Equals(ident.Lexeme, "for", StringComparison.Ordinal))
        {
            Advance();
            AddError(ident.Line, ident.Column,
                "Unsupported loop 'for': RoboPath uses 'while' loops for iteration.");
            SkipBalancedParens();
            Synchronize();
            return null;
        }

        if (string.Equals(ident.Lexeme, "return", StringComparison.Ordinal))
        {
            Advance();
            AddError(ident.Line, ident.Column,
                "Unsupported keyword 'return': functions and procedures are outside RoboPath's scope.");
            Synchronize();
            return null;
        }

        // Check for array indexing or function call
        if (Peek().Type == TokenType.LeftParen)
        {
            Advance();
            string? suggestion = EditDistance.SuggestClosest(ident.Lexeme, new[] { "step", "if", "while" }, maxDistance: 2);
            string hint = suggestion is not null ? $" Did you mean '{suggestion}'?" : string.Empty;
            AddError(ident.Line, ident.Column,
                $"Unsupported call '{ident.Lexeme}(...)': functions and custom procedures are outside RoboPath's scope.{hint}");
            SkipBalancedParens();
            Synchronize();
            return null;
        }

        if (Peek().Type == TokenType.LeftBracket)
        {
            Advance();
            AddError(ident.Line, ident.Column,
                $"Unsupported array syntax '{ident.Lexeme}[...]': arrays are excluded from RoboPath.");
            Synchronize();
            return null;
        }

        // Standard assignment: IDENTIFIER '=' Expression ';'
        Advance(); // identifier
        if (!Match(TokenType.Assign))
        {
            string? suggestion = EditDistance.SuggestClosest(ident.Lexeme, EditDistance.Keywords, maxDistance: 2);
            string hint = suggestion is not null ? $" Did you mean '{suggestion}'?" : string.Empty;
            AddError(Current.Line, Current.Column,
                $"Expected '=' after variable '{ident.Lexeme}' in assignment statement.{hint}");
            throw new ParseSyncException();
        }

        var valueExpr = ParseExpression();
        ExpectSemicolon($"Expected ';' after assignment to '{ident.Lexeme}'.");
        return new AssignmentNode(ident.Lexeme, valueExpr, ident.Line, ident.Column);
    }

    private StatementNode ParseVarDeclaration()
    {
        var intTok = Advance(); // 'int'

        if (!Check(TokenType.Identifier))
        {
            AddError(Current.Line, Current.Column,
                $"Expected variable name after 'int', found '{Current.Lexeme}'.");
            if (Current.Type is TokenType.StepKeyword or TokenType.TurnKeyword or TokenType.PaintKeyword
                    or TokenType.LeftKeyword or TokenType.RightKeyword or TokenType.BoolLiteral or TokenType.Sensor
                && Peek().Type == TokenType.Assign)
            {
                Advance();
            }
            throw new ParseSyncException();
        }

        var nameTok = Advance();

        if (IsReservedUnsupportedIdentifier(nameTok.Lexeme))
        {
            AddError(nameTok.Line, nameTok.Column,
                $"Invalid variable name '{nameTok.Lexeme}': reserved unsupported keyword cannot be used as an identifier.");
            throw new ParseSyncException();
        }

        // Detect function definition attempt: int foo(...)
        if (Check(TokenType.LeftParen))
        {
            AddError(nameTok.Line, nameTok.Column,
                $"Functions are outside RoboPath's scope (cannot declare function '{nameTok.Lexeme}').");
            SkipBalancedParens();
            throw new ParseSyncException();
        }

        // Detect array declaration attempt: int arr[10];
        if (Check(TokenType.LeftBracket))
        {
            AddError(nameTok.Line, nameTok.Column,
                $"Arrays are excluded from RoboPath (cannot declare '{nameTok.Lexeme}[]').");
            throw new ParseSyncException();
        }

        ExpressionNode? initializer = null;
        if (Match(TokenType.Assign))
        {
            initializer = ParseExpression();
        }

        ExpectSemicolon($"Expected ';' after declaration of '{nameTok.Lexeme}'.");
        return new VarDeclNode("int", nameTok.Lexeme, initializer, intTok.Line, intTok.Column);
    }

    private StatementNode ParseStepStatement()
    {
        var stepTok = Advance(); // 'step'
        if (!Match(TokenType.LeftParen))
        {
            AddError(Current.Line, Current.Column, "Expected '(' after 'step'. Syntax: step(n);");
            throw new ParseSyncException();
        }

        var args = new List<ExpressionNode>();
        if (!Check(TokenType.RightParen) && !Check(TokenType.Semicolon) && !IsAtEnd)
        {
            args.Add(ParseExpression());
            while (Match(TokenType.Comma))
            {
                args.Add(ParseExpression());
            }
        }

        if (!Match(TokenType.RightParen))
        {
            AddError(Current.Line, Current.Column, "Expected ')' after 'step' argument.");
            if (!Check(TokenType.Semicolon) && !IsAtEnd)
            {
                throw new ParseSyncException();
            }
        }

        ExpectSemicolon("Expected ';' after step(...) statement.");
        return new StepNode(args, stepTok.Line, stepTok.Column);
    }

    private StatementNode ParseTurnStatement()
    {
        var turnTok = Advance(); // 'turn'
        string? direction = null;
        ExpressionNode? invalidArg = null;

        if (Check(TokenType.LeftParen))
        {
            AddError(Current.Line, Current.Column,
                "Command 'turn' does not use parentheses. Syntax: turn left; or turn right;");
            SkipBalancedParens();
            ExpectSemicolon("Expected ';' after turn statement.");
            return new TurnNode(null, null, turnTok.Line, turnTok.Column);
        }
        else if (Match(TokenType.LeftKeyword))
        {
            direction = "left";
        }
        else if (Match(TokenType.RightKeyword))
        {
            direction = "right";
        }
        else if (!Check(TokenType.Semicolon) && !IsAtEnd)
        {
            // Capture e.g. `turn 5;` or `turn up;` so semantic analysis reports cleanly
            invalidArg = ParseExpression();
        }
        else
        {
            AddError(Current.Line, Current.Column, "Expected 'left' or 'right' after 'turn'.");
        }

        ExpectSemicolon("Expected ';' after turn statement.");
        return new TurnNode(direction, invalidArg, turnTok.Line, turnTok.Column);
    }

    private StatementNode ParsePaintStatement()
    {
        var paintTok = Advance(); // 'paint'
        var args = new List<ExpressionNode>();

        if (Match(TokenType.LeftParen))
        {
            if (!Check(TokenType.RightParen) && !Check(TokenType.Semicolon) && !IsAtEnd)
            {
                args.Add(ParseExpression());
                while (Match(TokenType.Comma))
                {
                    args.Add(ParseExpression());
                }
            }

            if (args.Count == 0 && Check(TokenType.RightParen))
            {
                AddError(paintTok.Line, paintTok.Column,
                    "Command 'paint' does not take parentheses or arguments. Syntax: paint;");
            }

            if (!Match(TokenType.RightParen))
            {
                AddError(Current.Line, Current.Column, "Expected ')' after 'paint('.");
                if (!Check(TokenType.Semicolon) && !IsAtEnd)
                {
                    throw new ParseSyncException();
                }
            }
        }

        ExpectSemicolon("Expected ';' after 'paint' statement.");
        return new PaintNode(args, paintTok.Line, paintTok.Column);
    }

    private StatementNode ParseIfStatement()
    {
        var ifTok = Advance(); // 'if'
        EnterNesting(ifTok.Line, ifTok.Column);
        try
        {
            Consume(TokenType.LeftParen, "Expected '(' after 'if'.");
            var condition = ParseConditionExpression(ifTok.Line, ifTok.Column, "if");

            StatementNode thenBranch;
            if (Check(TokenType.ElseKeyword))
            {
                AddError(Current.Line, Current.Column, "Expected statement or block before 'else'.");
                thenBranch = new BlockNode(Array.Empty<StatementNode>(), Current.Line, Current.Column);
            }
            else
            {
                thenBranch = ParseBlockOrStatement();
            }

            StatementNode? elseBranch = null;
            if (!_depthLimitExceeded && Match(TokenType.ElseKeyword))
            {
                elseBranch = ParseBlockOrStatement();
            }

            return new IfNode(condition, thenBranch, elseBranch, ifTok.Line, ifTok.Column);
        }
        finally
        {
            ExitNesting();
        }
    }

    private StatementNode ParseWhileStatement()
    {
        var whileTok = Advance(); // 'while'
        EnterNesting(whileTok.Line, whileTok.Column);
        try
        {
            Consume(TokenType.LeftParen, "Expected '(' after 'while'.");
            var condition = ParseConditionExpression(whileTok.Line, whileTok.Column, "while");

            var body = ParseBlockOrStatement();
            return new WhileNode(condition, body, whileTok.Line, whileTok.Column);
        }
        finally
        {
            ExitNesting();
        }
    }

    private ExpressionNode ParseConditionExpression(int line, int column, string keyword)
    {
        ExpressionNode condition;
        try
        {
            condition = ParseExpression();
        }
        catch (ParseSyncException)
        {
            if (_depthLimitExceeded) throw;
            SynchronizeCondition();
            condition = new BoolLiteralNode(false, line, column);
        }

        if (!Match(TokenType.RightParen))
        {
            if (Check(TokenType.Assign))
            {
                AddError(Current.Line, Current.Column,
                    $"Unexpected '=' in '{keyword}' condition (use '==' for comparison).");
                SynchronizeCondition();
                Match(TokenType.RightParen);
            }
            else
            {
                AddError(Current.Line, Current.Column, $"Expected ')' after '{keyword}' condition.");
            }
        }

        return condition;
    }

    private StatementNode ParseBlockOrStatement()
    {
        if (Check(TokenType.LeftBrace))
        {
            return ParseBlockStatement();
        }

        var single = ParseStatement();
        return single ?? new BlockNode(Array.Empty<StatementNode>(), Current.Line, Current.Column);
    }

    private BlockNode ParseBlockStatement()
    {
        var openBrace = Consume(TokenType.LeftBrace, "Expected '{' to open block.");
        EnterNesting(openBrace.Line, openBrace.Column);
        try
        {
            var statements = new List<StatementNode>();

            while (!Check(TokenType.RightBrace) && !IsAtEnd && !_depthLimitExceeded)
            {
                var stmt = ParseStatement();
                if (stmt is not null)
                {
                    statements.Add(stmt);
                }
            }

            if (!_depthLimitExceeded)
            {
                Consume(TokenType.RightBrace, $"Expected '}}' to close block opened at line {openBrace.Line}.");
            }
            return new BlockNode(statements, openBrace.Line, openBrace.Column);
        }
        finally
        {
            ExitNesting();
        }
    }

    private ExpressionNode ParseExpression() => ParseOr();

    private ExpressionNode ParseOr()
    {
        var expr = ParseAnd();
        while (Check(TokenType.OrOr))
        {
            var op = Advance();
            var right = ParseAnd();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseAnd()
    {
        var expr = ParseEquality();
        while (Check(TokenType.AndAnd))
        {
            var op = Advance();
            var right = ParseEquality();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseEquality()
    {
        var expr = ParseRelational();
        while (Check(TokenType.EqualEqual) || Check(TokenType.NotEqual))
        {
            var op = Advance();
            var right = ParseRelational();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseRelational()
    {
        var expr = ParseAdditive();
        while (Check(TokenType.Less) || Check(TokenType.LessEqual) ||
               Check(TokenType.Greater) || Check(TokenType.GreaterEqual))
        {
            var op = Advance();
            var right = ParseAdditive();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseAdditive()
    {
        var expr = ParseMultiplicative();
        while (Check(TokenType.Plus) || Check(TokenType.Minus))
        {
            var op = Advance();
            var right = ParseMultiplicative();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseMultiplicative()
    {
        var expr = ParseUnary();
        while (Check(TokenType.Star) || Check(TokenType.Slash))
        {
            var op = Advance();
            var right = ParseUnary();
            expr = new BinaryExprNode(expr, op.Lexeme, right, op.Line, op.Column);
        }
        return expr;
    }

    private ExpressionNode ParseUnary()
    {
        if (Check(TokenType.Bang) || Check(TokenType.Minus))
        {
            var op = Advance();
            EnterNesting(op.Line, op.Column);
            try
            {
                var operand = ParseUnary();
                return new UnaryExprNode(op.Lexeme, operand, op.Line, op.Column);
            }
            finally
            {
                ExitNesting();
            }
        }

        return ParsePrimary();
    }

    private ExpressionNode ParsePrimary()
    {
        var tok = Current;

        if (Match(TokenType.Number))
        {
            return new NumberLiteralNode((int)(tok.LiteralValue ?? 0), tok.Line, tok.Column);
        }

        if (Match(TokenType.BoolLiteral))
        {
            return new BoolLiteralNode((bool)(tok.LiteralValue ?? false), tok.Line, tok.Column);
        }

        if (Match(TokenType.Sensor))
        {
            return new SensorExprNode(tok.Lexeme, tok.Line, tok.Column);
        }

        if (Match(TokenType.Identifier))
        {
            if (Check(TokenType.LeftParen))
            {
                AddError(tok.Line, tok.Column,
                    $"Function calls ('{tok.Lexeme}(...)') are not supported in RoboPath.");
                SkipBalancedParens();
                throw new ParseSyncException();
            }

            if (Check(TokenType.LeftBracket))
            {
                AddError(tok.Line, tok.Column,
                    $"Array indexing ('{tok.Lexeme}[...]') is not supported in RoboPath.");
                throw new ParseSyncException();
            }

            return new IdentifierExprNode(tok.Lexeme, tok.Line, tok.Column);
        }

        if (Match(TokenType.LeftParen))
        {
            EnterNesting(tok.Line, tok.Column);
            try
            {
                var inner = ParseExpression();
                if (!Match(TokenType.RightParen))
                {
                    AddError(Current.Line, Current.Column, "Expected ')' after grouped expression.");
                    if (!Check(TokenType.Semicolon) && !Check(TokenType.RightBrace) && !IsAtEnd)
                    {
                        throw new ParseSyncException();
                    }
                }
                return inner;
            }
            finally
            {
                ExitNesting();
            }
        }

        AddError(tok.Line, tok.Column,
            $"Expected an expression, found '{tok.Lexeme}'.");
        throw new ParseSyncException();
    }

    private void ExpectSemicolon(string message)
    {
        if (Match(TokenType.Semicolon)) return;

        // Report on the previous token's line if we ran onto a new line
        var prev = _position > 0 ? _tokens[_position - 1] : Current;
        AddError(prev.Line, prev.Column + prev.Lexeme.Length, message);
    }

    private static bool IsReservedUnsupportedIdentifier(string lexeme) =>
        UnsupportedTypes.Contains(lexeme) ||
        string.Equals(lexeme, "for", StringComparison.Ordinal) ||
        string.Equals(lexeme, "return", StringComparison.Ordinal);

    private void EnterNesting(int line, int column)
    {
        _nestingDepth++;
        if (_nestingDepth > MaxNestingDepth)
        {
            if (!_depthLimitExceeded)
            {
                _depthLimitExceeded = true;
                AddError(line, column, $"Maximum nesting depth ({MaxNestingDepth}) exceeded.");
            }
            throw new ParseSyncException();
        }
    }

    private void ExitNesting()
    {
        if (_nestingDepth > 0) _nestingDepth--;
    }

    private void SkipBalancedParens()
    {
        if (!Check(TokenType.LeftParen)) return;
        Advance(); // '('

        // Look ahead to see whether a matching ')' exists (handles foo({ step(1); }) without
        // leaving an orphan ')', while still stopping before '{' on unclosed headers like foo(int a {).
        int scanPos = _position;
        int scanDepth = 1;
        int firstBracePos = -1;
        while (scanPos < _tokens.Count && _tokens[scanPos].Type != TokenType.EndOfFile && scanDepth > 0)
        {
            var t = _tokens[scanPos].Type;
            if (t == TokenType.LeftBrace && firstBracePos < 0) firstBracePos = scanPos;
            if (t == TokenType.LeftParen) scanDepth++;
            else if (t == TokenType.RightParen) scanDepth--;
            scanPos++;
        }

        if (scanDepth == 0)
        {
            _position = scanPos;
            return;
        }

        _position = firstBracePos >= 0 ? firstBracePos : scanPos;
    }

    private void SynchronizeCondition()
    {
        int parenDepth = 0;
        while (!IsAtEnd)
        {
            if (Current.Type == TokenType.LeftParen)
            {
                parenDepth++;
                Advance();
                continue;
            }

            if (Current.Type == TokenType.RightParen)
            {
                if (parenDepth == 0) return;
                parenDepth--;
                Advance();
                continue;
            }

            if (parenDepth == 0 && Current.Type is TokenType.LeftBrace or TokenType.RightBrace
                or TokenType.Semicolon or TokenType.IntKeyword or TokenType.IfKeyword
                or TokenType.WhileKeyword or TokenType.StepKeyword or TokenType.TurnKeyword
                or TokenType.PaintKeyword)
            {
                return;
            }

            Advance();
        }
    }

    private void Synchronize()
    {
        while (!IsAtEnd)
        {
            if (Current.Type == TokenType.Semicolon)
            {
                Advance();
                return;
            }

            if (Current.Type is TokenType.LeftBrace or TokenType.RightBrace)
            {
                return;
            }

            switch (Current.Type)
            {
                case TokenType.IntKeyword:
                case TokenType.IfKeyword:
                case TokenType.WhileKeyword:
                case TokenType.StepKeyword:
                case TokenType.TurnKeyword:
                case TokenType.PaintKeyword:
                    return;
            }

            Advance();
        }
    }

    private void AddError(int line, int column, string message)
    {
        _diagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Syntax,
            DiagnosticSeverity.Error,
            line,
            column,
            message));
    }

    private sealed class ParseSyncException : Exception { }
}

public sealed record ParseResult(
    ProgramNode Program,
    IReadOnlyList<CompilerDiagnostic> Diagnostics)
{
    public bool HasErrors => Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error);
}
