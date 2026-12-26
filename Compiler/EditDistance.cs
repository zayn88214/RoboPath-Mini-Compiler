namespace RoboPath.Compiler;

/// <summary>
/// Computes Damerau-Levenshtein edit distance to offer helpful "Did you mean...?"
/// diagnostics for misspelled keywords, commands, sensors, and identifiers.
/// </summary>
internal static class EditDistance
{
    public static readonly string[] Keywords =
    {
        "int", "if", "else", "while", "step", "turn", "paint", "left", "right", "true", "false"
    };

    public static readonly string[] Sensors =
    {
        "wall_ahead", "on_goal", "wall_left", "wall_right", "at_boundary"
    };

    public static readonly string[] Directions = { "left", "right" };

    public static string? SuggestClosest(string input, IEnumerable<string> candidates, int maxDistance = 2)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        string? best = null;
        int bestDist = int.MaxValue;
        int effectiveMax = input.Length <= 3 ? 1 : maxDistance;

        foreach (var candidate in candidates)
        {
            if (string.Equals(input, candidate, StringComparison.Ordinal)) continue;
            int dist = ComputeDamerauLevenshtein(input, candidate);
            if (dist <= effectiveMax && dist < bestDist)
            {
                bestDist = dist;
                best = candidate;
            }
            else if (dist == bestDist && best is not null &&
                     string.CompareOrdinal(candidate, best) < 0)
            {
                best = candidate;
            }
        }

        return best;
    }

    public static string? SuggestClosest(string input, params IEnumerable<string>[] candidateGroups)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in candidateGroups)
        {
            foreach (var item in group) seen.Add(item);
        }
        return SuggestClosest(input, seen, maxDistance: input.Length >= 7 ? 3 : 2);
    }

    public static int ComputeDamerauLevenshtein(string a, string b)
    {
        int n = a.Length;
        int m = b.Length;
        if (n == 0) return m;
        if (m == 0) return n;

        var d = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 1]) ? 0 : 1;
                int del = d[i - 1, j] + 1;
                int ins = d[i, j - 1] + 1;
                int sub = d[i - 1, j - 1] + cost;
                int val = Math.Min(Math.Min(del, ins), sub);

                if (i > 1 && j > 1 &&
                    char.ToLowerInvariant(a[i - 1]) == char.ToLowerInvariant(b[j - 2]) &&
                    char.ToLowerInvariant(a[i - 2]) == char.ToLowerInvariant(b[j - 1]))
                {
                    val = Math.Min(val, d[i - 2, j - 2] + 1);
                }

                d[i, j] = val;
            }
        }

        return d[n, m];
    }
}
