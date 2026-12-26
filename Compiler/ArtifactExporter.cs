using System.Text;

namespace RoboPath.Compiler;

/// <summary>
/// Exports RoboPath compiler pipeline artifacts (Tokens, AST, Symbol Table, TAC)
/// as human-readable text or CSV files for inspection and viva documentation.
/// </summary>
public static class ArtifactExporter
{
    public static string ExportTokensCsv(IReadOnlyList<Token> tokens)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Index,Line,Column,Category,TokenType,Lexeme");
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            sb.AppendLine($"{i + 1},{t.Line},{t.Column},{Csv(t.Category.ToString())},{Csv(t.Type.ToString())},{Csv(t.Lexeme)}");
        }
        return sb.ToString();
    }

    public static string ExportTokensText(IReadOnlyList<Token> tokens)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RoboPath Tokens");
        sb.AppendLine(new string('=', 72));
        sb.AppendLine($"{"#",-5} {"Ln:Col",-9} {"Category",-13} {"Token Type",-18} Lexeme");
        sb.AppendLine(new string('-', 72));
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            sb.AppendLine($"{i + 1,-5} {$"{t.Line}:{t.Column}",-9} {t.Category,-13} {t.Type,-18} {t.Lexeme}");
        }
        return sb.ToString();
    }

    public static string ExportAstText(ProgramNode? ast)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RoboPath Abstract Syntax Tree (AST)");
        sb.AppendLine(new string('=', 72));
        if (ast is null)
        {
            sb.AppendLine("AST not generated (compile errors occurred in Phase 1 or Phase 2).");
            return sb.ToString();
        }
        WriteAstNode(sb, ast, "", isLast: true);
        return sb.ToString();
    }

    public static string ExportSymbolsCsv(SymbolTable? table)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Name,Type,Scope,DeclaredLine,Initialized,ConstantValue");
        if (table is not null)
        {
            foreach (var sym in table.AllSymbols)
            {
                sb.AppendLine(
                    $"{Csv(sym.Name)},{Csv(sym.Type.ToString().ToLowerInvariant())},{Csv(sym.ScopeName)},{sym.DeclaredLine},{(sym.IsInitialized ? "Yes" : "No")},{Csv(sym.ConstantValue?.ToString() ?? "dynamic")}");
            }
        }
        return sb.ToString();
    }

    public static string ExportSymbolsText(SymbolTable? table)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RoboPath Symbol Table");
        sb.AppendLine(new string('=', 72));
        if (table is null || table.AllSymbols.Count == 0)
        {
            sb.AppendLine("(No symbols recorded.)");
            return sb.ToString();
        }
        sb.AppendLine($"{"Name",-14} {"Type",-6} {"Scope",-14} {"Line",-6} {"Init",-6} Constant");
        sb.AppendLine(new string('-', 72));
        foreach (var sym in table.AllSymbols)
        {
            sb.AppendLine(
                $"{sym.Name,-14} {sym.Type.ToString().ToLowerInvariant(),-6} {sym.ScopeName,-14} {sym.DeclaredLine,-6} {(sym.IsInitialized ? "Yes" : "No"),-6} {sym.ConstantValue?.ToString() ?? "dynamic"}");
        }
        return sb.ToString();
    }

    public static string ExportTacCsv(IReadOnlyList<TacInstruction> instructions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Index,OpCode,Instruction,SourceLine");
        foreach (var inst in instructions)
        {
            sb.AppendLine($"{inst.Index},{Csv(inst.OpCode.ToString())},{Csv(inst.FormatText())},{inst.SourceLine}");
        }
        return sb.ToString();
    }

    public static string ExportTacText(IReadOnlyList<TacInstruction> instructions, string label = "Three-Address Code (TAC)")
    {
        var sb = new StringBuilder();
        sb.AppendLine($"RoboPath — {label}");
        sb.AppendLine(new string('=', 72));
        if (instructions.Count == 0)
        {
            sb.AppendLine("(No TAC instructions generated.)");
            return sb.ToString();
        }
        foreach (var inst in instructions)
        {
            string ln = inst.SourceLine > 0 ? $"// line {inst.SourceLine}" : "";
            sb.AppendLine($"{inst.Index:D2}: {inst.FormatText(),-36} {ln}".TrimEnd());
        }
        return sb.ToString();
    }

    public static string ExportFullReportText(
        CompilationResult result,
        IReadOnlyList<TacInstruction>? displayedTac = null,
        string? tacLabel = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RoboPath Compiler Pipeline Report");
        sb.AppendLine($"Lexical: {result.LexerState} | Syntax: {result.ParserState} | Semantic: {result.SemanticState} | TAC: {result.TacState}");
        sb.AppendLine();
        sb.AppendLine(ExportTokensText(result.Tokens));
        sb.AppendLine(ExportAstText(result.Ast));
        sb.AppendLine(ExportSymbolsText(result.SymbolTable));
        sb.AppendLine(ExportTacText(displayedTac ?? result.TacInstructions, tacLabel ?? "Three-Address Code (TAC)"));
        sb.AppendLine();
        sb.AppendLine("Diagnostics");
        sb.AppendLine(new string('=', 72));
        foreach (var d in result.Diagnostics)
        {
            sb.AppendLine($"[{d.Severity.ToString().ToUpperInvariant()}] ({d.Phase}, {d.Location}) {d.Message}");
        }
        return sb.ToString();
    }

    private static void WriteAstNode(StringBuilder sb, AstNode node, string indent, bool isLast)
    {
        string connector = isLast ? "+-- " : "|-- ";
        sb.AppendLine($"{indent}{connector}{node.NodeLabel} [Ln {node.Line}]");
        string childIndent = indent + (isLast ? "    " : "|   ");

        var children = new List<AstNode>();
        switch (node)
        {
            case ProgramNode p:
                children.AddRange(p.Statements);
                break;
            case BlockNode b:
                children.AddRange(b.Statements);
                break;
            case VarDeclNode v when v.Initializer is not null:
                children.Add(v.Initializer);
                break;
            case AssignmentNode a:
                children.Add(a.Value);
                break;
            case StepNode st:
                children.AddRange(st.Arguments);
                break;
            case TurnNode tu when tu.InvalidArgument is not null:
                children.Add(tu.InvalidArgument);
                break;
            case PaintNode pa:
                children.AddRange(pa.Arguments);
                break;
            case IfNode iff:
                children.Add(iff.Condition);
                children.Add(iff.ThenBranch);
                if (iff.ElseBranch is not null) children.Add(iff.ElseBranch);
                break;
            case WhileNode wh:
                children.Add(wh.Condition);
                children.Add(wh.Body);
                break;
            case BinaryExprNode bin:
                children.Add(bin.Left);
                children.Add(bin.Right);
                break;
            case UnaryExprNode un:
                children.Add(un.Operand);
                break;
        }

        for (int i = 0; i < children.Count; i++)
        {
            WriteAstNode(sb, children[i], childIndent, i == children.Count - 1);
        }
    }

    private static string Csv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}
