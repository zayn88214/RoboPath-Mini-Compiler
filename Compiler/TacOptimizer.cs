using System.Globalization;

namespace RoboPath.Compiler;

public sealed record TacOptimizationResult(
    IReadOnlyList<TacInstruction> Instructions,
    int OriginalCount,
    int OptimizedCount,
    IReadOnlyList<string> AppliedPasses,
    IReadOnlySet<string> TempNames)
{
    public int RemovedCount => Math.Max(0, OriginalCount - OptimizedCount);
    public double ReductionPercent => OriginalCount > 0 ? RemovedCount * 100.0 / OriginalCount : 0.0;
}

/// <summary>
/// Optional Phase 4b optimizer over linear Three-Address Code (TAC).
/// Performs constant folding, algebraic simplification, compiler-temp constant propagation,
/// dead-branch elimination, unreachable-code removal, and redundant jump/label cleanup.
/// Leaves the unoptimized TAC pipeline intact as the compiler default.
/// </summary>
public static class TacOptimizer
{
    private const int MaxFixpointPasses = 12;

    public static TacOptimizationResult Optimize(IReadOnlyList<TacInstruction> source)
    {
        if (source.Count == 0)
        {
            return new TacOptimizationResult(
                Array.Empty<TacInstruction>(),
                0,
                0,
                Array.Empty<string>(),
                new HashSet<string>(StringComparer.Ordinal));
        }

        var tempNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var inst in source)
        {
            if (inst.OpCode is TacOpCode.BinaryOp or TacOpCode.UnaryOp or TacOpCode.Sensor && inst.Target is not null)
            {
                tempNames.Add(inst.Target);
            }
        }

        var current = source.ToList();
        var passes = new List<string>();
        bool foldedAny = false;
        bool simplifiedAny = false;
        bool propagatedAny = false;
        bool deadBranchAny = false;
        bool unreachableAny = false;
        bool deadTempAny = false;
        bool labelJumpAny = false;

        for (int iteration = 0; iteration < MaxFixpointPasses; iteration++)
        {
            bool changed = false;

            var (afterFold, f, s, p) = FoldAndSimplify(current, tempNames);
            if (f || s || p)
            {
                foldedAny |= f;
                simplifiedAny |= s;
                propagatedAny |= p;
                changed = true;
            }
            current = afterFold;

            var (afterBranch, db) = EliminateDeadBranches(current);
            if (db)
            {
                deadBranchAny = true;
                changed = true;
            }
            current = afterBranch;

            var (afterReach, ur) = RemoveUnreachableCode(current);
            if (ur)
            {
                unreachableAny = true;
                changed = true;
            }
            current = afterReach;

            var (afterTemps, dt) = RemoveDeadTemps(current, tempNames);
            if (dt)
            {
                deadTempAny = true;
                changed = true;
            }
            current = afterTemps;

            var (afterJumps, lj) = CleanupJumpsAndLabels(current);
            if (lj)
            {
                labelJumpAny = true;
                changed = true;
            }
            current = afterJumps;

            if (!changed) break;
        }

        if (foldedAny) passes.Add("Constant Folding");
        if (simplifiedAny) passes.Add("Algebraic Simplification");
        if (propagatedAny) passes.Add("Temp Copy/Const Propagation");
        if (deadBranchAny) passes.Add("Dead-Branch Elimination");
        if (unreachableAny) passes.Add("Unreachable Code Removal");
        if (deadTempAny) passes.Add("Dead Temp Elimination");
        if (labelJumpAny) passes.Add("Jump & Label Cleanup");

        var reindexed = new List<TacInstruction>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            reindexed.Add(current[i] with { Index = i });
        }

        return new TacOptimizationResult(
            reindexed.AsReadOnly(),
            source.Count,
            reindexed.Count,
            passes.AsReadOnly(),
            tempNames);
    }

    private static (List<TacInstruction> Result, bool Folded, bool Simplified, bool Propagated)
        FoldAndSimplify(List<TacInstruction> instructions, HashSet<string> tempNames)
    {
        var output = new List<TacInstruction>(instructions.Count);
        // Track compiler-temp constant and copy bindings inside a single basic block only.
        var tempValues = new Dictionary<string, string>(StringComparer.Ordinal);
        bool folded = false;
        bool simplified = false;
        bool propagated = false;

        foreach (var inst in instructions)
        {
            // Labels and jumps invalidate intra-block temp tracking
            if (inst.OpCode is TacOpCode.Label)
            {
                tempValues.Clear();
                output.Add(inst);
                continue;
            }

            // Substitute known compiler-temp operands where safe (never replace user variables
            // across arbitrary writes because user vars can be mutated outside tempValues).
            var updated = SubstituteTempOperands(inst, tempValues, ref propagated);

            switch (updated.OpCode)
            {
                case TacOpCode.UnaryOp:
                {
                    if (TryParseInt(updated.Arg1, out int opVal))
                    {
                        int? result = updated.Operator switch
                        {
                            "!" => opVal == 0 ? 1 : 0,
                            "-" => unchecked(-opVal),
                            _ => null
                        };
                        if (result.HasValue)
                        {
                            updated = updated with
                            {
                                OpCode = TacOpCode.Assign,
                                Arg1 = FormatInt(result.Value),
                                Operator = null,
                                Arg2 = null
                            };
                            folded = true;
                        }
                    }
                    break;
                }

                case TacOpCode.BinaryOp:
                {
                    bool leftIsConst = TryParseInt(updated.Arg1, out int left);
                    bool rightIsConst = TryParseInt(updated.Arg2, out int right);

                    if (leftIsConst && rightIsConst)
                    {
                        if (TryFoldBinary(updated.Operator, left, right, out int foldedVal))
                        {
                            updated = updated with
                            {
                                OpCode = TacOpCode.Assign,
                                Arg1 = FormatInt(foldedVal),
                                Operator = null,
                                Arg2 = null
                            };
                            folded = true;
                        }
                    }
                    else
                    {
                        var simp = TrySimplifyAlgebraic(updated, leftIsConst, left, rightIsConst, right);
                        if (simp is not null)
                        {
                            updated = simp;
                            simplified = true;
                        }
                    }
                    break;
                }
            }

            if (updated.OpCode == TacOpCode.Assign && updated.Target is not null && updated.Arg1 is not null)
            {
                if (tempNames.Contains(updated.Target))
                {
                    // Safe to propagate constants and copies of temps; for user variables only
                    // copy when RHS is a literal so subsequent mutations to the user var stay sound.
                    if (TryParseInt(updated.Arg1, out _) || tempNames.Contains(updated.Arg1))
                    {
                        tempValues[updated.Target] = updated.Arg1;
                    }
                    else
                    {
                        tempValues.Remove(updated.Target);
                    }
                }
                else
                {
                    // User variable mutated: invalidate any temp holding its old value
                    var staleKeys = tempValues.Where(kv => kv.Value == updated.Target).Select(kv => kv.Key).ToList();
                    foreach (var k in staleKeys) tempValues.Remove(k);
                }
            }
            else if (updated.Target is not null && tempNames.Contains(updated.Target))
            {
                tempValues.Remove(updated.Target);
            }

            output.Add(updated);

            if (updated.OpCode is TacOpCode.Goto or TacOpCode.IfFalse or TacOpCode.Halt)
            {
                tempValues.Clear();
            }
        }

        return (output, folded, simplified, propagated);
    }

    private static TacInstruction SubstituteTempOperands(
        TacInstruction inst,
        Dictionary<string, string> tempValues,
        ref bool propagated)
    {
        if (tempValues.Count == 0) return inst;

        string? arg1 = inst.Arg1;
        string? arg2 = inst.Arg2;

        if (inst.OpCode is TacOpCode.Assign or TacOpCode.UnaryOp or TacOpCode.BinaryOp or TacOpCode.IfFalse or TacOpCode.Step)
        {
            if (arg1 is not null && tempValues.TryGetValue(arg1, out string? sub1) && sub1 != arg1)
            {
                arg1 = sub1;
                propagated = true;
            }
        }

        if (inst.OpCode == TacOpCode.BinaryOp && arg2 is not null &&
            tempValues.TryGetValue(arg2, out string? sub2) && sub2 != arg2)
        {
            arg2 = sub2;
            propagated = true;
        }

        return (arg1 == inst.Arg1 && arg2 == inst.Arg2)
            ? inst
            : inst with { Arg1 = arg1, Arg2 = arg2 };
    }

    private static bool TryFoldBinary(string? op, int left, int right, out int result)
    {
        result = 0;
        switch (op)
        {
            case "+": result = unchecked(left + right); return true;
            case "-": result = unchecked(left - right); return true;
            case "*": result = unchecked(left * right); return true;
            case "/":
                if (right == 0 || (left == int.MinValue && right == -1)) return false;
                result = left / right;
                return true;
            case "==": result = left == right ? 1 : 0; return true;
            case "!=": result = left != right ? 1 : 0; return true;
            case "<": result = left < right ? 1 : 0; return true;
            case "<=": result = left <= right ? 1 : 0; return true;
            case ">": result = left > right ? 1 : 0; return true;
            case ">=": result = left >= right ? 1 : 0; return true;
            case "&&": result = (left != 0 && right != 0) ? 1 : 0; return true;
            case "||": result = (left != 0 || right != 0) ? 1 : 0; return true;
            default: return false;
        }
    }

    private static TacInstruction? TrySimplifyAlgebraic(
        TacInstruction inst,
        bool leftConst,
        int left,
        bool rightConst,
        int right)
    {
        return inst.Operator switch
        {
            "+" when rightConst && right == 0 => ToAssign(inst, inst.Arg1!),
            "+" when leftConst && left == 0 => ToAssign(inst, inst.Arg2!),
            "-" when rightConst && right == 0 => ToAssign(inst, inst.Arg1!),
            "-" when inst.Arg1 == inst.Arg2 => ToAssign(inst, "0"),
            "*" when (rightConst && right == 1) => ToAssign(inst, inst.Arg1!),
            "*" when (leftConst && left == 1) => ToAssign(inst, inst.Arg2!),
            "*" when (rightConst && right == 0) || (leftConst && left == 0) => ToAssign(inst, "0"),
            "/" when rightConst && right == 1 => ToAssign(inst, inst.Arg1!),
            "&&" when rightConst && right == 0 => ToAssign(inst, "0"),
            "&&" when leftConst && left == 0 => ToAssign(inst, "0"),
            "&&" when rightConst && right != 0 => ToAssign(inst, inst.Arg1!),
            "&&" when leftConst && left != 0 => ToAssign(inst, inst.Arg2!),
            "||" when rightConst && right != 0 => ToAssign(inst, "1"),
            "||" when leftConst && left != 0 => ToAssign(inst, "1"),
            "||" when rightConst && right == 0 => ToAssign(inst, inst.Arg1!),
            "||" when leftConst && left == 0 => ToAssign(inst, inst.Arg2!),
            _ => null
        };
    }

    private static TacInstruction ToAssign(TacInstruction inst, string value) =>
        inst with { OpCode = TacOpCode.Assign, Arg1 = value, Operator = null, Arg2 = null };

    private static (List<TacInstruction> Result, bool Changed) EliminateDeadBranches(List<TacInstruction> instructions)
    {
        var output = new List<TacInstruction>(instructions.Count);
        bool changed = false;

        foreach (var inst in instructions)
        {
            if (inst.OpCode == TacOpCode.IfFalse && TryParseInt(inst.Arg1, out int cond))
            {
                if (cond != 0)
                {
                    // Condition is always true -> never jump
                    changed = true;
                    continue;
                }

                // Condition is always false -> unconditional jump
                output.Add(inst with { OpCode = TacOpCode.Goto, Arg1 = null, Operator = null, Arg2 = null });
                changed = true;
                continue;
            }

            output.Add(inst);
        }

        return (output, changed);
    }

    private static (List<TacInstruction> Result, bool Changed) RemoveUnreachableCode(List<TacInstruction> instructions)
    {
        var output = new List<TacInstruction>(instructions.Count);
        bool unreachable = false;
        bool changed = false;

        foreach (var inst in instructions)
        {
            if (inst.OpCode == TacOpCode.Label)
            {
                unreachable = false;
                output.Add(inst);
                continue;
            }

            if (unreachable)
            {
                changed = true;
                continue;
            }

            output.Add(inst);

            if (inst.OpCode is TacOpCode.Goto or TacOpCode.Halt)
            {
                unreachable = true;
            }
        }

        return (output, changed);
    }

    private static (List<TacInstruction> Result, bool Changed) RemoveDeadTemps(
        List<TacInstruction> instructions,
        HashSet<string> tempNames)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var inst in instructions)
        {
            switch (inst.OpCode)
            {
                case TacOpCode.Assign:
                case TacOpCode.UnaryOp:
                case TacOpCode.IfFalse:
                case TacOpCode.Step:
                    if (inst.Arg1 is not null) used.Add(inst.Arg1);
                    break;
                case TacOpCode.BinaryOp:
                    if (inst.Arg1 is not null) used.Add(inst.Arg1);
                    if (inst.Arg2 is not null) used.Add(inst.Arg2);
                    break;
            }
        }

        var output = new List<TacInstruction>(instructions.Count);
        bool changed = false;

        foreach (var inst in instructions)
        {
            // Keep division binary ops even if unused so potential runtime division-by-zero checks are preserved
            bool isUnsafeDiv = inst.OpCode == TacOpCode.BinaryOp && inst.Operator == "/";
            if (!isUnsafeDiv &&
                inst.OpCode is TacOpCode.Assign or TacOpCode.UnaryOp or TacOpCode.BinaryOp or TacOpCode.Sensor &&
                inst.Target is not null &&
                tempNames.Contains(inst.Target) &&
                !used.Contains(inst.Target))
            {
                changed = true;
                continue;
            }

            output.Add(inst);
        }

        return (output, changed);
    }

    private static (List<TacInstruction> Result, bool Changed) CleanupJumpsAndLabels(List<TacInstruction> instructions)
    {
        bool changed = false;
        var temp = new List<TacInstruction>(instructions.Count);

        // Remove GOTO L immediately followed by L:
        for (int i = 0; i < instructions.Count; i++)
        {
            var inst = instructions[i];
            if (inst.OpCode == TacOpCode.Goto && i + 1 < instructions.Count &&
                instructions[i + 1].OpCode == TacOpCode.Label &&
                instructions[i + 1].Target == inst.Target)
            {
                changed = true;
                continue;
            }
            temp.Add(inst);
        }

        // Collect referenced labels
        var referencedLabels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var inst in temp)
        {
            if (inst.OpCode is TacOpCode.Goto or TacOpCode.IfFalse && inst.Target is not null)
            {
                referencedLabels.Add(inst.Target);
            }
        }

        var output = new List<TacInstruction>(temp.Count);
        foreach (var inst in temp)
        {
            if (inst.OpCode == TacOpCode.Label && inst.Target is not null &&
                !referencedLabels.Contains(inst.Target))
            {
                changed = true;
                continue;
            }
            output.Add(inst);
        }

        return (output, changed);
    }

    private static bool TryParseInt(string? value, out int parsed) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out parsed);

    private static string FormatInt(int value) => value.ToString(CultureInfo.InvariantCulture);
}
