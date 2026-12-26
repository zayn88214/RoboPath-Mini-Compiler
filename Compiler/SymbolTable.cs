namespace RoboPath.Compiler;

public enum RoboType
{
    Int,
    Bool,
    Error
}

public sealed class SymbolEntry
{
    public string Name { get; }
    public RoboType Type { get; }
    public int ScopeDepth { get; }
    public string ScopeName { get; }
    public int DeclaredLine { get; }
    public int DeclaredColumn { get; }
    public bool IsInitialized { get; set; }
    public int? ConstantValue { get; set; }

    public SymbolEntry(
        string name,
        RoboType type,
        int scopeDepth,
        string scopeName,
        int declaredLine,
        int declaredColumn,
        bool isInitialized = false,
        int? constantValue = null)
    {
        Name = name;
        Type = type;
        ScopeDepth = scopeDepth;
        ScopeName = scopeName;
        DeclaredLine = declaredLine;
        DeclaredColumn = declaredColumn;
        IsInitialized = isInitialized;
        ConstantValue = constantValue;
    }
}

/// <summary>
/// Lexical-scoped Symbol Table tracking declared variables, types, initialization status,
/// and compile-time constant values for semantic checking.
/// </summary>
public sealed class SymbolTable
{
    private readonly Stack<Dictionary<string, SymbolEntry>> _scopes = new();
    private readonly Stack<string> _scopeNames = new();
    private readonly List<SymbolEntry> _allSymbols = new();

    public SymbolTable()
    {
        PushScope("global");
    }

    public IReadOnlyList<SymbolEntry> AllSymbols => _allSymbols;
    public int CurrentDepth => _scopes.Count - 1;

    public void PushScope(string scopeName)
    {
        _scopes.Push(new Dictionary<string, SymbolEntry>(StringComparer.Ordinal));
        _scopeNames.Push(scopeName);
    }

    public void PopScope()
    {
        if (_scopes.Count > 1)
        {
            _scopes.Pop();
            _scopeNames.Pop();
        }
    }

    public SymbolEntry? Lookup(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.TryGetValue(name, out var entry))
            {
                return entry;
            }
        }
        return null;
    }

    public bool TryDeclare(
        string name,
        RoboType type,
        int line,
        int column,
        bool isInitialized,
        int? constantValue,
        out SymbolEntry? existingSymbol)
    {
        existingSymbol = Lookup(name);
        if (existingSymbol is not null)
        {
            return false;
        }

        var entry = new SymbolEntry(
            name,
            type,
            CurrentDepth,
            _scopeNames.Peek(),
            line,
            column,
            isInitialized,
            constantValue);

        _scopes.Peek()[name] = entry;
        _allSymbols.Add(entry);
        return true;
    }

    public void InvalidateConstants(IEnumerable<string> variableNames)
    {
        foreach (var name in variableNames)
        {
            var entry = Lookup(name);
            if (entry is not null)
            {
                entry.ConstantValue = null;
            }
        }
    }
}
