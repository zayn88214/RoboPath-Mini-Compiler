using System.Globalization;

namespace RoboPath.Compiler;

public enum ExecutionStatus
{
    Ready,
    Running,
    Completed,
    RuntimeError,
    SafetyLimitReached
}

public sealed record ExecutionStepResult(
    ExecutionStatus Status,
    int ExecutedInstructionIndex,
    int SourceLine,
    bool RobotMoved,
    string? Message);

/// <summary>
/// Phase 5: Execution & Runtime Error Checking.
/// Interprets generated Three-Address Code (TAC) instruction by instruction on a fixed 10x10 grid,
/// enforcing wall/boundary collision checks, division-by-zero checks, and the 1,000-step safety limit.
/// </summary>
public sealed class TacInterpreter
{
    public const int MaxExecutionSteps = 1000;

    private readonly IReadOnlyList<TacInstruction> _instructions;
    private readonly GridMap _gridMap;
    private readonly Dictionary<string, int> _labelToIndex = new(StringComparer.Ordinal);
    private readonly HashSet<string> _compilerTempNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _variables = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _temporaries = new(StringComparer.Ordinal);
    private readonly HashSet<GridPoint> _paintedCells = new();
    private readonly List<GridPoint> _trail = new();
    private readonly List<CompilerDiagnostic> _runtimeDiagnostics = new();

    private int _pendingMoveRemaining;
    private int _pendingMoveSourceLine;
    private int _pendingMoveInstructionIndex;

    public TacInterpreter(
        IReadOnlyList<TacInstruction> instructions,
        GridMap? gridMap = null,
        IReadOnlySet<string>? knownTempNames = null)
    {
        _instructions = instructions ?? throw new ArgumentNullException(nameof(instructions));
        _gridMap = (gridMap ?? GridMap.CreateDefault()).Clone();

        if (knownTempNames is not null)
        {
            foreach (var name in knownTempNames)
            {
                _compilerTempNames.Add(name);
            }
        }

        for (int i = 0; i < _instructions.Count; i++)
        {
            var inst = _instructions[i];
            if (inst.OpCode == TacOpCode.Label && inst.Target is not null)
            {
                _labelToIndex[inst.Target] = i;
            }
            if (inst.OpCode is TacOpCode.BinaryOp or TacOpCode.UnaryOp or TacOpCode.Sensor && inst.Target is not null)
            {
                _compilerTempNames.Add(inst.Target);
            }
        }

        Reset();
    }

    public int ProgramCounter { get; private set; }
    public int ExecutionSteps { get; private set; }
    public int RobotMoves { get; private set; }
    public GridPoint RobotPosition { get; private set; }
    public Direction RobotDirection { get; private set; }
    public ExecutionStatus Status { get; private set; }
    public GridMap Grid => _gridMap;
    public IReadOnlyDictionary<string, int> Variables => _variables;
    public IReadOnlyDictionary<string, int> Temporaries => _temporaries;
    public IReadOnlySet<GridPoint> PaintedCells => _paintedCells;
    public IReadOnlyList<GridPoint> Trail => _trail;
    public IReadOnlyList<CompilerDiagnostic> Diagnostics => _runtimeDiagnostics;

    public bool IsFinished =>
        Status is ExecutionStatus.Completed or ExecutionStatus.RuntimeError or ExecutionStatus.SafetyLimitReached;

    public void Reset()
    {
        ProgramCounter = 0;
        ExecutionSteps = 0;
        RobotMoves = 0;
        RobotPosition = _gridMap.StartPosition;
        RobotDirection = _gridMap.StartDirection;
        Status = _instructions.Count == 0 ? ExecutionStatus.Completed : ExecutionStatus.Ready;

        _variables.Clear();
        _temporaries.Clear();
        _paintedCells.Clear();
        _trail.Clear();
        _trail.Add(RobotPosition);
        _runtimeDiagnostics.Clear();

        _pendingMoveRemaining = 0;
        _pendingMoveSourceLine = 0;
        _pendingMoveInstructionIndex = -1;
    }

    public bool EvaluateSensor(string sensorName)
    {
        return sensorName switch
        {
            "wall_ahead" => IsBlockedInDirection(RobotDirection),
            "wall_left" => IsBlockedInDirection(RobotDirection.TurnLeft()),
            "wall_right" => IsBlockedInDirection(RobotDirection.TurnRight()),
            "on_goal" => RobotPosition == _gridMap.GoalPosition,
            "at_boundary" => RobotPosition.X == 0 || RobotPosition.X == GridMap.GridSize - 1 ||
                             RobotPosition.Y == 0 || RobotPosition.Y == GridMap.GridSize - 1,
            _ => false
        };
    }

    private bool IsBlockedInDirection(Direction dir)
    {
        var (dx, dy) = dir.ToDelta();
        var next = new GridPoint(RobotPosition.X + dx, RobotPosition.Y + dy);
        return _gridMap.IsWallOrBoundary(next);
    }

    /// <summary>
    /// Advances exactly one visual frame: either one single-cell move of an active STEP(n),
    /// or one TAC instruction if no multi-cell STEP is currently mid-flight.
    /// Ideal for smooth step-by-step UI animation.
    /// </summary>
    public ExecutionStepResult StepVisualFrame()
    {
        if (IsFinished)
        {
            return new ExecutionStepResult(Status, Math.Max(0, ProgramCounter - 1), 0, false, null);
        }

        Status = ExecutionStatus.Running;

        if (_pendingMoveRemaining > 0)
        {
            return ExecuteSingleCellMove();
        }

        return ExecuteCurrentTacInstruction(stepCellByCell: true);
    }

    /// <summary>
    /// Executes one full TAC instruction (completing any multi-cell STEP atomically unless a collision occurs).
    /// </summary>
    public ExecutionStepResult StepInstruction()
    {
        if (IsFinished)
        {
            return new ExecutionStepResult(Status, Math.Max(0, ProgramCounter - 1), 0, false, null);
        }

        Status = ExecutionStatus.Running;

        // Finish any in-progress multi-cell step first
        while (_pendingMoveRemaining > 0)
        {
            var moveRes = ExecuteSingleCellMove();
            if (IsFinished) return moveRes;
            if (_pendingMoveRemaining == 0) return moveRes;
        }

        return ExecuteCurrentTacInstruction(stepCellByCell: false);
    }

    /// <summary>
    /// Executes until the next robot visual action (STEP cell, TURN, PAINT) or termination.
    /// </summary>
    public ExecutionStepResult StepUntilRobotAction()
    {
        if (IsFinished)
        {
            return new ExecutionStepResult(Status, Math.Max(0, ProgramCounter - 1), 0, false, null);
        }

        ExecutionStepResult last;
        do
        {
            last = StepVisualFrame();
        }
        while (!IsFinished && !last.RobotMoved &&
               last.ExecutedInstructionIndex < _instructions.Count &&
               _instructions[last.ExecutedInstructionIndex].OpCode is not (TacOpCode.Turn or TacOpCode.Paint));

        return last;
    }

    public ExecutionStatus RunToCompletion()
    {
        while (!IsFinished)
        {
            StepInstruction();
        }
        return Status;
    }

    private ExecutionStepResult ExecuteCurrentTacInstruction(bool stepCellByCell)
    {
        if (ProgramCounter >= _instructions.Count)
        {
            Status = ExecutionStatus.Completed;
            return new ExecutionStepResult(Status, _instructions.Count - 1, 0, false, "Execution completed.");
        }

        if (ExecutionSteps >= MaxExecutionSteps)
        {
            int curLine = _instructions[ProgramCounter].SourceLine;
            return FailWithSafetyLimit(ProgramCounter, curLine);
        }

        int instIdx = ProgramCounter;
        var inst = _instructions[instIdx];
        ExecutionSteps++;

        switch (inst.OpCode)
        {
            case TacOpCode.Label:
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);

            case TacOpCode.Assign:
            {
                int val = ResolveOperand(inst.Arg1!);
                StoreValue(inst.Target!, val);
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
            }

            case TacOpCode.UnaryOp:
            {
                int operand = ResolveOperand(inst.Arg1!);
                int res = inst.Operator == "!" ? (operand == 0 ? 1 : 0) : unchecked(-operand);
                StoreValue(inst.Target!, res);
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
            }

            case TacOpCode.BinaryOp:
            {
                int left = ResolveOperand(inst.Arg1!);
                int right = ResolveOperand(inst.Arg2!);

                if (inst.Operator == "/" && right == 0)
                {
                    return FailWithRuntimeError(instIdx, inst.SourceLine,
                        $"Runtime error at line {inst.SourceLine}: Division by zero.");
                }

                if (inst.Operator == "/" && left == int.MinValue && right == -1)
                {
                    return FailWithRuntimeError(instIdx, inst.SourceLine,
                        $"Runtime error at line {inst.SourceLine}: Integer overflow dividing -2147483648 by -1.");
                }

                int res = inst.Operator switch
                {
                    "+" => unchecked(left + right),
                    "-" => unchecked(left - right),
                    "*" => unchecked(left * right),
                    "/" => left / right,
                    "==" => left == right ? 1 : 0,
                    "!=" => left != right ? 1 : 0,
                    "<" => left < right ? 1 : 0,
                    "<=" => left <= right ? 1 : 0,
                    ">" => left > right ? 1 : 0,
                    ">=" => left >= right ? 1 : 0,
                    "&&" => (left != 0 && right != 0) ? 1 : 0,
                    "||" => (left != 0 || right != 0) ? 1 : 0,
                    _ => 0
                };

                StoreValue(inst.Target!, res);
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
            }

            case TacOpCode.Sensor:
            {
                bool sense = EvaluateSensor(inst.Arg1!);
                StoreValue(inst.Target!, sense ? 1 : 0);
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
            }

            case TacOpCode.Goto:
                if (inst.Target is null || !_labelToIndex.TryGetValue(inst.Target, out int gotoTarget))
                {
                    return FailWithRuntimeError(instIdx, inst.SourceLine,
                        $"Runtime error at line {inst.SourceLine}: Undefined TAC jump target '{inst.Target}'.");
                }
                ProgramCounter = gotoTarget;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);

            case TacOpCode.IfFalse:
            {
                int cond = ResolveOperand(inst.Arg1!);
                if (cond == 0)
                {
                    if (inst.Target is null || !_labelToIndex.TryGetValue(inst.Target, out int branchTarget))
                    {
                        return FailWithRuntimeError(instIdx, inst.SourceLine,
                            $"Runtime error at line {inst.SourceLine}: Undefined TAC branch target '{inst.Target}'.");
                    }
                    ProgramCounter = branchTarget;
                }
                else
                {
                    ProgramCounter++;
                }
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
            }

            case TacOpCode.Step:
            {
                int steps = ResolveOperand(inst.Arg1!);
                if (steps <= 0)
                {
                    return FailWithRuntimeError(instIdx, inst.SourceLine,
                        $"Runtime error at line {inst.SourceLine}: Invalid step count ({steps}). Must be at least 1.");
                }

                _pendingMoveRemaining = steps;
                _pendingMoveSourceLine = inst.SourceLine;
                _pendingMoveInstructionIndex = instIdx;

                if (stepCellByCell)
                {
                    return ExecuteSingleCellMove();
                }

                ExecutionStepResult lastMove = new(Status, instIdx, inst.SourceLine, false, null);
                while (_pendingMoveRemaining > 0 && !IsFinished)
                {
                    lastMove = ExecuteSingleCellMove();
                }
                return lastMove;
            }

            case TacOpCode.Turn:
                RobotDirection = inst.Arg1 == "left"
                    ? RobotDirection.TurnLeft()
                    : RobotDirection.TurnRight();
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false,
                    $"Turned {inst.Arg1}; now facing {RobotDirection.ToDisplayName()}.");

            case TacOpCode.Paint:
                _paintedCells.Add(RobotPosition);
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false,
                    $"Painted cell {RobotPosition}.");

            case TacOpCode.Halt:
                ProgramCounter++;
                Status = ExecutionStatus.Completed;
                _runtimeDiagnostics.Add(new CompilerDiagnostic(
                    DiagnosticPhase.Execution,
                    DiagnosticSeverity.Success,
                    inst.SourceLine,
                    1,
                    RobotPosition == _gridMap.GoalPosition
                        ? $"Program finished in {ExecutionSteps} TAC steps ({RobotMoves} moves) — Goal reached at {RobotPosition}!"
                        : $"Program finished cleanly in {ExecutionSteps} TAC steps ({RobotMoves} moves)."));
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, "Program halted.");

            default:
                ProgramCounter++;
                return new ExecutionStepResult(Status, instIdx, inst.SourceLine, false, null);
        }
    }

    private ExecutionStepResult ExecuteSingleCellMove()
    {
        var (dx, dy) = RobotDirection.ToDelta();
        var next = new GridPoint(RobotPosition.X + dx, RobotPosition.Y + dy);

        if (!_gridMap.IsInside(next))
        {
            _pendingMoveRemaining = 0;
            return FailWithRuntimeError(_pendingMoveInstructionIndex, _pendingMoveSourceLine,
                $"Runtime error at line {_pendingMoveSourceLine}: Robot hit the outer grid boundary moving from {RobotPosition} toward {next}.");
        }

        if (_gridMap.Walls.Contains(next))
        {
            _pendingMoveRemaining = 0;
            return FailWithRuntimeError(_pendingMoveInstructionIndex, _pendingMoveSourceLine,
                $"Runtime error at line {_pendingMoveSourceLine}: Robot hit a wall at {next}.");
        }

        RobotPosition = next;
        RobotMoves++;
        _trail.Add(next);
        _pendingMoveRemaining--;

        if (_pendingMoveRemaining == 0)
        {
            ProgramCounter++;
        }

        return new ExecutionStepResult(
            Status,
            _pendingMoveInstructionIndex,
            _pendingMoveSourceLine,
            true,
            $"Moved to {RobotPosition}.");
    }

    private int ResolveOperand(string operand)
    {
        if (int.TryParse(operand, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int literal))
        {
            return literal;
        }
        if (_compilerTempNames.Contains(operand) && _temporaries.TryGetValue(operand, out int tempVal))
        {
            return tempVal;
        }
        return _variables.GetValueOrDefault(operand, 0);
    }

    private void StoreValue(string name, int value)
    {
        if (_compilerTempNames.Contains(name))
        {
            _temporaries[name] = value;
        }
        else
        {
            _variables[name] = value;
        }
    }

    private ExecutionStepResult FailWithRuntimeError(int instIdx, int line, string message)
    {
        Status = ExecutionStatus.RuntimeError;
        _runtimeDiagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Execution,
            DiagnosticSeverity.Error,
            line,
            1,
            message));
        return new ExecutionStepResult(Status, instIdx, line, false, message);
    }

    private ExecutionStepResult FailWithSafetyLimit(int instIdx, int line)
    {
        Status = ExecutionStatus.SafetyLimitReached;
        string msg = $"Safety limit reached at line {line}: execution stopped after {MaxExecutionSteps:N0} TAC steps to prevent an infinite loop.";
        _runtimeDiagnostics.Add(new CompilerDiagnostic(
            DiagnosticPhase.Execution,
            DiagnosticSeverity.Error,
            line,
            1,
            msg));
        return new ExecutionStepResult(Status, instIdx, line, false, msg);
    }
}
