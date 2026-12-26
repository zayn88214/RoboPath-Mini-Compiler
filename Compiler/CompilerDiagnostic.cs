namespace RoboPath.Compiler;

public enum DiagnosticPhase
{
    Lexical,
    Syntax,
    Semantic,
    IntermediateCode,
    Execution,
    System
}

public enum DiagnosticSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public sealed record CompilerDiagnostic(
    DiagnosticPhase Phase,
    DiagnosticSeverity Severity,
    int Line,
    int Column,
    string Message)
{
    public string Location => Line > 0 ? $"Ln {Line}, Col {Column}" : "-";
}
