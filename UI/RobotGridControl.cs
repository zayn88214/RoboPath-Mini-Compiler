using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using RoboPath.Compiler;

namespace RoboPath.UI;

internal enum GridEditMode
{
    Inspect,
    ToggleWall,
    SetGoal,
    SetStart
}

/// <summary>
/// Pseudo-3D anti-aliased 10x10 robot arena with extruded beveled walls, floating board slab,
/// holographic goal beacon, depth-sorted hovering robot chassis, ease-out-cubic motion,
/// glowing breadcrumb trail, and particle effects for paint, crash, and goal events.
/// </summary>
internal sealed class RobotGridControl : Control
{
    private const double MoveAnimMs = 165.0;
    private const double TurnAnimMs = 150.0;
    private const double PaintRippleMs = 420.0;
    private const double CrashPulseMs = 680.0;
    private const double GoalPulseMs = 1050.0;

    private readonly struct SparkParticle
    {
        public readonly float OriginX;
        public readonly float OriginY;
        public readonly float Vx;
        public readonly float Vy;
        public readonly float Vz;
        public readonly float Size;
        public readonly double StartMs;
        public readonly double DurationMs;
        public readonly Color Color;

        public SparkParticle(float ox, float oy, float vx, float vy, float vz, float size, double startMs, double durationMs, Color color)
        {
            OriginX = ox;
            OriginY = oy;
            Vx = vx;
            Vy = vy;
            Vz = vz;
            Size = size;
            StartMs = startMs;
            DurationMs = durationMs;
            Color = color;
        }
    }

    private readonly System.Windows.Forms.Timer _animTimer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private Form? _hostForm;

    private GridMap _gridMap = GridMap.CreateDefault();
    private GridPoint _robotPos = new(0, 0);
    private Direction _robotDir = Direction.East;
    private IReadOnlySet<GridPoint> _paintedCells = new HashSet<GridPoint>();
    private readonly HashSet<GridPoint> _knownPaintedCells = new();
    private readonly Dictionary<GridPoint, double> _paintAnimStartMs = new();
    private readonly List<SparkParticle> _particles = new();
    private IReadOnlyList<GridPoint> _trail = new List<GridPoint> { new(0, 0) };
    private bool _hasCrashError;
    private GridPoint? _hoverCell;
    private Point _hoverCursorPt;

    // Time-based smooth interpolation state (EaseOutCubic)
    private float _startX;
    private float _startY;
    private float _startAngle;
    private float _visualX;
    private float _visualY;
    private float _visualAngle;
    private float _targetX;
    private float _targetY;
    private float _targetAngle;
    private double _moveAnimStartMs;
    private double _moveAnimDurationMs = MoveAnimMs;
    private bool _isTranslating;
    private bool _isTurning;
    private bool _moveActive;

    // Transient visual effect timers (zero CPU when idle)
    private double _crashAnimStartMs = -1;
    private double _goalAnimStartMs = -1;
    private double _lastUpdateMs = -1;

    public RobotGridControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        BackColor = Theme.BgSurface;

        _visualX = 0;
        _visualY = 0;
        _visualAngle = DirectionToDegrees(Direction.East);
        _startX = _visualX;
        _startY = _visualY;
        _startAngle = _visualAngle;
        _targetX = 0;
        _targetY = 0;
        _targetAngle = _visualAngle;

        _animTimer = new System.Windows.Forms.Timer { Interval = 45 };
        _animTimer.Tick += AnimTimer_Tick;
    }

    private bool CanAnimateAmbient()
    {
        if (IsDisposed || DesignMode || !Visible || !IsHandleCreated) return false;
        var host = _hostForm ?? FindForm();
        if (host is not null && (host.WindowState == FormWindowState.Minimized || !host.Visible))
            return false;
        return true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AttachHostForm();
        EnsureAnimating();
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        AttachHostForm();
        EnsureAnimating();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible) EnsureAnimating();
        else _animTimer.Stop();
    }

    private void AttachHostForm()
    {
        var found = FindForm();
        if (ReferenceEquals(found, _hostForm)) return;
        if (_hostForm is not null) _hostForm.Resize -= HostForm_Resize;
        _hostForm = found;
        if (_hostForm is not null) _hostForm.Resize += HostForm_Resize;
    }

    private void HostForm_Resize(object? sender, EventArgs e)
    {
        if (CanAnimateAmbient()) EnsureAnimating();
        else _animTimer.Stop();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GridEditMode EditMode { get; set; } = GridEditMode.Inspect;

    public event EventHandler<GridMap>? GridMapEdited;

    public void UpdateState(
        GridMap map,
        GridPoint robotPos,
        Direction robotDir,
        IReadOnlySet<GridPoint> paintedCells,
        IReadOnlyList<GridPoint> trail,
        bool hasCrashError,
        bool animate)
    {
        double now = _clock.Elapsed.TotalMilliseconds;
        var prevPos = _robotPos;
        bool prevCrash = _hasCrashError;

        _gridMap = map;
        _robotPos = robotPos;
        _robotDir = robotDir;
        _paintedCells = paintedCells;
        _trail = trail;
        _hasCrashError = hasCrashError;

        float newTargetX = robotPos.X;
        float newTargetY = robotPos.Y;
        float newTargetAngle = DirectionToDegrees(robotDir);

        if (!animate)
        {
            _knownPaintedCells.Clear();
            foreach (var p in paintedCells) _knownPaintedCells.Add(p);
            _paintAnimStartMs.Clear();
            _particles.Clear();
            _crashAnimStartMs = -1;
            _goalAnimStartMs = -1;

            _startX = _visualX = _targetX = newTargetX;
            _startY = _visualY = _targetY = newTargetY;
            _startAngle = _visualAngle = _targetAngle = newTargetAngle;
            _moveActive = false;
            _isTranslating = false;
            _isTurning = false;
            _lastUpdateMs = now;
            if (CanAnimateAmbient())
            {
                _animTimer.Interval = 45;
                EnsureAnimating();
            }
            else
            {
                _animTimer.Stop();
            }
            Invalidate();
            return;
        }

        // Detect newly painted cells -> 3D amber pop-in ripple + rising spark burst
        bool paintedNew = false;
        foreach (var cell in paintedCells)
        {
            if (_knownPaintedCells.Add(cell))
            {
                _paintAnimStartMs[cell] = now;
                SpawnPaintSparks(cell, now);
                paintedNew = true;
            }
        }
        _knownPaintedCells.IntersectWith(paintedCells);
        if (paintedNew) SoundCues.PlayPaint();

        // Detect crash shockwave + sparks
        if (!prevCrash && hasCrashError)
        {
            _crashAnimStartMs = now;
            SpawnCrashSparks(robotPos, robotDir, now);
            SoundCues.PlayCrash();
        }

        // Detect goal arrival celebration burst
        if (prevPos != map.GoalPosition && robotPos == map.GoalPosition && !hasCrashError)
        {
            _goalAnimStartMs = now;
            SpawnGoalSparks(map.GoalPosition, now);
            SoundCues.PlayGoal();
        }

        float dx = newTargetX - _visualX;
        float dy = newTargetY - _visualY;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        float angleDelta = NormalizeAngleDelta(newTargetAngle - _visualAngle);

        if (dist > 0.01f || Math.Abs(angleDelta) > 0.5f)
        {
            double cadence = _lastUpdateMs >= 0 ? Math.Max(40.0, now - _lastUpdateMs) : MoveAnimMs;
            double baseDur = dist > 0.01f ? MoveAnimMs : TurnAnimMs;
            _moveAnimDurationMs = Math.Clamp(Math.Min(baseDur, cadence * 0.92), 55.0, 185.0);

            if (dist > 2.5f)
            {
                _startX = _visualX = newTargetX;
                _startY = _visualY = newTargetY;
                _isTranslating = false;
            }
            else
            {
                _startX = _visualX;
                _startY = _visualY;
                _isTranslating = dist > 0.01f;
            }

            _isTurning = Math.Abs(angleDelta) > 0.5f;
            _startAngle = _visualAngle;
            _targetX = newTargetX;
            _targetY = newTargetY;
            _targetAngle = _visualAngle + angleDelta;
            _moveAnimStartMs = now;
            _moveActive = true;
        }

        _lastUpdateMs = now;
        EnsureAnimating();
        Invalidate();
    }

    private void SpawnPaintSparks(GridPoint cell, double now)
    {
        for (int i = 0; i < 6; i++)
        {
            double ang = (Math.PI * 2.0 * i / 6.0) + 0.35;
            float spd = 0.55f + (i % 2) * 0.22f;
            _particles.Add(new SparkParticle(
                cell.X,
                cell.Y,
                MathF.Cos((float)ang) * spd,
                MathF.Sin((float)ang) * spd,
                0.75f + (i % 3) * 0.16f,
                2.8f,
                now,
                420.0,
                i % 2 == 0 ? Theme.WarningAmber : Color.FromArgb(254, 240, 138)));
        }
    }

    private void SpawnCrashSparks(GridPoint pos, Direction dir, double now)
    {
        var (dx, dy) = dir.ToDelta();
        float ox = pos.X + dx * 0.42f;
        float oy = pos.Y + dy * 0.42f;
        for (int i = 0; i < 10; i++)
        {
            double ang = (Math.PI * 2.0 * i / 10.0) + 0.2;
            float spd = 0.70f + (i % 3) * 0.32f;
            Color col = i % 3 == 0 ? Color.FromArgb(254, 202, 202) : (i % 2 == 0 ? Theme.ErrorCoral : Theme.WarningAmber);
            _particles.Add(new SparkParticle(
                ox,
                oy,
                MathF.Cos((float)ang) * spd,
                MathF.Sin((float)ang) * spd,
                0.95f + (i % 3) * 0.22f,
                3.2f,
                now,
                560.0 + (i % 2) * 90.0,
                col));
        }
    }

    private void SpawnGoalSparks(GridPoint goal, double now)
    {
        for (int i = 0; i < 14; i++)
        {
            double ang = Math.PI * 2.0 * i / 14.0;
            float spd = 0.45f + (i % 3) * 0.25f;
            Color col = i % 3 == 0 ? Color.FromArgb(167, 243, 208) : (i % 2 == 0 ? Theme.SuccessEmerald : Theme.AccentCyan);
            _particles.Add(new SparkParticle(
                goal.X,
                goal.Y,
                MathF.Cos((float)ang) * spd,
                MathF.Sin((float)ang) * spd,
                1.25f + (i % 4) * 0.22f,
                3.3f,
                now + (i % 3) * 40.0,
                880.0,
                col));
        }
    }

    private void EnsureAnimating()
    {
        if (!CanAnimateAmbient()) return;
        if (!_animTimer.Enabled && !IsDisposed)
        {
            _animTimer.Start();
        }
    }

    private void AnimTimer_Tick(object? sender, EventArgs e)
    {
        if (!CanAnimateAmbient())
        {
            _animTimer.Stop();
            return;
        }

        double now = _clock.Elapsed.TotalMilliseconds;
        bool anyActive = false;

        if (_moveActive)
        {
            double t = Math.Clamp((now - _moveAnimStartMs) / _moveAnimDurationMs, 0.0, 1.0);
            float eased = EaseOutCubic((float)t);

            _visualX = _startX + (_targetX - _startX) * eased;
            _visualY = _startY + (_targetY - _startY) * eased;
            _visualAngle = _startAngle + (_targetAngle - _startAngle) * eased;

            if (t >= 1.0)
            {
                _visualX = _targetX;
                _visualY = _targetY;
                _visualAngle = NormalizeDegrees(_targetAngle);
                _moveActive = false;
                _isTranslating = false;
                _isTurning = false;
            }
            else
            {
                anyActive = true;
            }
        }

        if (_paintAnimStartMs.Count > 0)
        {
            List<GridPoint>? done = null;
            foreach (var kv in _paintAnimStartMs)
            {
                if (now - kv.Value >= PaintRippleMs)
                {
                    done ??= new List<GridPoint>();
                    done.Add(kv.Key);
                }
                else
                {
                    anyActive = true;
                }
            }
            if (done is not null)
            {
                foreach (var p in done) _paintAnimStartMs.Remove(p);
            }
        }

        if (_particles.Count > 0)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                if (now - _particles[i].StartMs >= _particles[i].DurationMs)
                {
                    _particles.RemoveAt(i);
                }
            }
            if (_particles.Count > 0) anyActive = true;
        }

        if (_crashAnimStartMs >= 0)
        {
            if (now - _crashAnimStartMs >= CrashPulseMs) _crashAnimStartMs = -1;
            else anyActive = true;
        }

        if (_goalAnimStartMs >= 0)
        {
            if (now - _goalAnimStartMs >= GoalPulseMs) _goalAnimStartMs = -1;
            else anyActive = true;
        }

        // Run silky 60 FPS during active motion/FX, gentle ~22 FPS for ambient crystal bob & sensor pulse
        _animTimer.Interval = anyActive ? 16 : 45;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        _hoverCursorPt = e.Location;
        var cell = HitTestCell(e.Location);
        bool changed = cell != _hoverCell;
        _hoverCell = cell;

        Cursor = EditMode != GridEditMode.Inspect && cell.HasValue ? Cursors.Hand : Cursors.Default;
        if (changed || (EditMode == GridEditMode.Inspect && cell.HasValue))
        {
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hoverCell = null;
        Cursor = Cursors.Default;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && EditMode != GridEditMode.Inspect)
        {
            var cellOpt = HitTestCell(e.Location);
            if (cellOpt.HasValue)
            {
                ApplyCellEdit(cellOpt.Value);
            }
        }
        base.OnMouseClick(e);
    }

    private void ApplyCellEdit(GridPoint cell)
    {
        switch (EditMode)
        {
            case GridEditMode.ToggleWall:
                if (cell == _gridMap.StartPosition || cell == _gridMap.GoalPosition) return;
                if (!_gridMap.Walls.Remove(cell))
                {
                    _gridMap.Walls.Add(cell);
                }
                break;

            case GridEditMode.SetGoal:
                if (cell == _gridMap.StartPosition) return;
                _gridMap.Walls.Remove(cell);
                _gridMap.GoalPosition = cell;
                break;

            case GridEditMode.SetStart:
                if (cell == _gridMap.GoalPosition) return;
                _gridMap.Walls.Remove(cell);
                _gridMap.StartPosition = cell;
                break;
        }

        GridMapEdited?.Invoke(this, _gridMap);
        Invalidate();
    }

    private (RectangleF BoardRect, float CellSize) ComputeBoardMetrics()
    {
        const float leftAxisPad = 26f;
        const float bottomAxisPad = 30f; // Extra space for 3D extruded slab front edge
        const float topExtrudePad = 14f; // Room for extruded walls & antenna on row 9
        const float outerPad = 10f;

        float availW = Math.Max(100, Width - leftAxisPad - outerPad * 2);
        float availH = Math.Max(100, Height - bottomAxisPad - topExtrudePad - outerPad);
        float side = Math.Min(availW, availH);
        float cellSize = side / GridMap.GridSize;
        float boardX = outerPad + leftAxisPad + (availW - side) / 2f;
        float boardY = outerPad + topExtrudePad + (availH - side) / 2f;

        return (new RectangleF(boardX, boardY, side, side), cellSize);
    }

    private GridPoint? HitTestCell(Point pt)
    {
        var (board, cellSize) = ComputeBoardMetrics();
        if (!board.Contains(pt)) return null;

        int x = Math.Clamp((int)((pt.X - board.X) / cellSize), 0, GridMap.GridSize - 1);
        int screenRow = Math.Clamp((int)((pt.Y - board.Y) / cellSize), 0, GridMap.GridSize - 1);
        int y = (GridMap.GridSize - 1) - screenRow;
        return new GridPoint(x, y);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Theme.BgSurface);

        double now = _clock.Elapsed.TotalMilliseconds;
        var (board, cellSize) = ComputeBoardMetrics();
        float slabDepth = Math.Clamp(cellSize * 0.24f, 6f, 12f);
        float wallHeight = Math.Clamp(cellSize * 0.28f, 6f, 14f);

        // 1. 3D floating board slab (drop shadow + extruded navy front lip + recessed border)
        DrawArenaSlab3D(g, board, slabDepth);

        // 2. Floor layer: checkerboard tiles, subtle depth bevels, start marker, hover highlight
        for (int gy = GridMap.GridSize - 1; gy >= 0; gy--)
        {
            for (int gx = 0; gx < GridMap.GridSize; gx++)
            {
                var pt = new GridPoint(gx, gy);
                var cellRect = GetCellRect(board, cellSize, gx, gy);

                bool checker = (gx + gy) % 2 == 0;
                Color baseCell = checker
                    ? Color.FromArgb(14, 22, 40)
                    : Color.FromArgb(19, 29, 50);

                using (var cellBrush = new SolidBrush(baseCell))
                {
                    g.FillRectangle(cellBrush, cellRect);
                }

                // Subtle top-left inner tile bevel for tactile 3D floor grid
                using (var gridPen = new Pen(Color.FromArgb(28, 41, 61), 1f))
                {
                    g.DrawRectangle(gridPen, cellRect.X, cellRect.Y, cellRect.Width, cellRect.Height);
                }
                using (var hiPen = new Pen(Color.FromArgb(24, 148, 163, 184), 1f))
                {
                    g.DrawLine(hiPen, cellRect.X + 1, cellRect.Y + 1, cellRect.Right - 1, cellRect.Y + 1);
                    g.DrawLine(hiPen, cellRect.X + 1, cellRect.Y + 1, cellRect.X + 1, cellRect.Bottom - 1);
                }

                // Painted raised 3D amber pad + elliptical ripple
                if (_paintedCells.Contains(pt))
                {
                    DrawPaintedTile3D(g, cellRect, cellSize, pt, now);
                }

                // Wall diagonal contact shadow cast on adjacent floor (from upper-left light)
                if (!_gridMap.Walls.Contains(pt))
                {
                    if (_gridMap.Walls.Contains(new GridPoint(gx, gy + 1)))
                    {
                        using var topShadow = new SolidBrush(Color.FromArgb(85, 0, 0, 0));
                        g.FillRectangle(topShadow, cellRect.X, cellRect.Y, cellRect.Width, Math.Min(cellRect.Height * 0.28f, wallHeight * 0.9f));
                    }
                    if (_gridMap.Walls.Contains(new GridPoint(gx - 1, gy)))
                    {
                        using var leftShadow = new SolidBrush(Color.FromArgb(55, 0, 0, 0));
                        g.FillRectangle(leftShadow, cellRect.X, cellRect.Y, Math.Min(cellRect.Width * 0.20f, 7f), cellRect.Height);
                    }
                }

                // Start tile marker
                if (pt == _gridMap.StartPosition)
                {
                    var badgeRect = new RectangleF(cellRect.X + 3, cellRect.Y + 2, 16, 14);
                    TextRenderer.DrawText(
                        g,
                        "S",
                        Theme.FontCodeBold,
                        Rectangle.Round(badgeRect),
                        Color.FromArgb(185, Theme.AccentCyan),
                        TextFormatFlags.Left | TextFormatFlags.Top);
                }

                // Hover preview when editing
                if (_hoverCell == pt && EditMode != GridEditMode.Inspect)
                {
                    using var hoverBrush = new SolidBrush(Color.FromArgb(35, Theme.AccentCyan));
                    using var hoverPen = new Pen(Theme.AccentCyan, 2f);
                    g.FillRectangle(hoverBrush, cellRect);
                    g.DrawRectangle(hoverPen, cellRect.X + 1, cellRect.Y + 1, cellRect.Width - 2, cellRect.Height - 2);
                }
            }
        }

        // 3. Breadcrumb trail on the floor (tip tracks live interpolated robot position)
        DrawBreadcrumbTrail3D(g, board, cellSize);

        // 4. Goal floor base pad (holographic beam + floating diamond drawn during depth pass)
        var goalRect = GetCellRect(board, cellSize, _gridMap.GoalPosition.X, _gridMap.GoalPosition.Y);
        DrawGoalBase3D(g, goalRect, now);

        // 5. Painter's order depth pass (back row y=9 -> front row y=0) so walls, goal, and robot occlude naturally
        int robotDepthRow = Math.Clamp((int)MathF.Round(_visualY), 0, GridMap.GridSize - 1);
        for (int gy = GridMap.GridSize - 1; gy >= 0; gy--)
        {
            for (int gx = 0; gx < GridMap.GridSize; gx++)
            {
                var pt = new GridPoint(gx, gy);
                if (_gridMap.Walls.Contains(pt))
                {
                    var cellRect = GetCellRect(board, cellSize, gx, gy);
                    DrawWallTile3D(g, cellRect, wallHeight);
                }
            }

            if (gy == _gridMap.GoalPosition.Y)
            {
                DrawGoalBeacon3D(g, goalRect, cellSize, now);
            }

            if (gy == robotDepthRow)
            {
                DrawRobot3D(g, board, cellSize, now);
            }
        }

        // 6. 3D floating sparks / confetti / crash particles above the scene
        DrawParticles3D(g, board, cellSize, now);

        // 7. Axis coordinate labels (X: 0..9 bottom below slab lip, Y: 0..9 left)
        for (int i = 0; i < GridMap.GridSize; i++)
        {
            var xRect = new Rectangle(
                (int)(board.X + i * cellSize),
                (int)(board.Bottom + slabDepth + 4),
                (int)cellSize,
                16);
            TextRenderer.DrawText(g, i.ToString(), Theme.FontCodeSmall, xRect, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int screenRow = (GridMap.GridSize - 1) - i;
            var yRect = new Rectangle(
                (int)(board.X - 24),
                (int)(board.Y + screenRow * cellSize),
                18,
                (int)cellSize);
            TextRenderer.DrawText(g, i.ToString(), Theme.FontCodeSmall, yRect, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // 8. Sleek Inspect-mode hover tooltip pill showing (x, y) and cell state
        if (EditMode == GridEditMode.Inspect && _hoverCell.HasValue)
        {
            DrawInspectTooltip(g, _hoverCell.Value, _hoverCursorPt);
        }
    }

    private void DrawInspectTooltip(Graphics g, GridPoint cell, Point cursorPt)
    {
        var tags = new List<string>();
        if (cell == _gridMap.StartPosition) tags.Add("Start");
        if (cell == _gridMap.GoalPosition) tags.Add("Goal");
        if (_gridMap.Walls.Contains(cell)) tags.Add("Wall");
        if (_paintedCells.Contains(cell)) tags.Add("Painted");
        if (tags.Count == 0) tags.Add("Empty");

        string label = $"({cell.X}, {cell.Y})  •  {string.Join(", ", tags)}";
        var sz = TextRenderer.MeasureText(label, Theme.FontCodeSmall);
        int w = sz.Width + 14;
        int h = sz.Height + 8;
        int x = cursorPt.X + 14;
        int y = cursorPt.Y - h - 8;
        if (x + w > Width - 6) x = cursorPt.X - w - 10;
        if (y < 6) y = cursorPt.Y + 18;
        x = Math.Clamp(x, 6, Math.Max(6, Width - w - 6));
        y = Math.Clamp(y, 6, Math.Max(6, Height - h - 6));

        var rect = new Rectangle(x, y, w, h);
        using var path = Theme.CreateRoundedRect(rect, 6);
        using var bgBrush = new SolidBrush(Color.FromArgb(232, 15, 23, 42));
        using var borderPen = new Pen(Color.FromArgb(180, Theme.AccentCyan), 1f);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        TextRenderer.DrawText(
            g,
            label,
            Theme.FontCodeSmall,
            rect,
            Theme.TextPrimary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static void DrawArenaSlab3D(Graphics g, RectangleF board, float slabDepth)
    {
        // Soft ground drop shadow beneath the floating board slab
        var shadowRect = Rectangle.Round(new RectangleF(board.X - 2, board.Y + slabDepth + 4, board.Width + 10, board.Height + 6));
        using (var shadowPath = Theme.CreateRoundedRect(shadowRect, 10))
        using (var shadowBrush = new SolidBrush(Color.FromArgb(105, 0, 0, 0)))
        {
            g.FillPath(shadowBrush, shadowPath);
        }

        // Extruded front thickness of the board
        var lipRect = new RectangleF(board.X - 4, board.Bottom - 2, board.Width + 8, slabDepth + 6);
        if (lipRect.Width >= 1 && lipRect.Height >= 1)
        {
            using var lipPath = Theme.CreateRoundedRect(Rectangle.Round(lipRect), 6);
            using var lipBrush = new LinearGradientBrush(
                lipRect,
                Color.FromArgb(20, 29, 48),
                Color.FromArgb(7, 11, 20),
                LinearGradientMode.Vertical);
            using var lipPen = new Pen(Theme.BorderStrong, 1.2f);
            g.FillPath(lipBrush, lipPath);
            g.DrawPath(lipPen, lipPath);

            // Subtle cyan hardware accent strip along front edge
            using var accentPen = new Pen(Color.FromArgb(90, Theme.AccentCyan), 1.4f);
            g.DrawLine(accentPen, lipRect.X + 10, lipRect.Bottom - 2.5f, lipRect.Right - 10, lipRect.Bottom - 2.5f);
        }

        // Main outer deck bezel
        var frameRect = Rectangle.Round(new RectangleF(board.X - 4, board.Y - 4, board.Width + 8, board.Height + 8));
        using (var framePath = Theme.CreateRoundedRect(frameRect, 8))
        using (var frameBrush = new SolidBrush(Theme.BgCanvas))
        using (var framePen = new Pen(Theme.BorderStrong, 1.5f))
        {
            g.FillPath(frameBrush, framePath);
            g.DrawPath(framePen, framePath);
        }
    }

    private void DrawPaintedTile3D(Graphics g, RectangleF cellRect, float cellSize, GridPoint pt, double now)
    {
        double paintProgress = 1.0;
        if (_paintAnimStartMs.TryGetValue(pt, out double pStart))
        {
            paintProgress = Math.Clamp((now - pStart) / PaintRippleMs, 0.0, 1.0);
        }

        float eased = EaseOutCubic((float)paintProgress);
        float popLift = paintProgress < 1.0 ? 2.5f + MathF.Sin((float)(paintProgress * Math.PI)) * 3.5f : 2.5f;
        float pad = 3f + (1f - eased) * (cellSize * 0.2f);
        var baseRect = RectangleF.Inflate(cellRect, -pad, -pad);
        var topRect = new RectangleF(baseRect.X, baseRect.Y - popLift, baseRect.Width, baseRect.Height);

        if (baseRect.Width < 2 || baseRect.Height < 2) return;

        // Raised amber side lip
        var sideRect = new RectangleF(topRect.X, topRect.Bottom - 1f, topRect.Width, popLift + 1f);
        using (var sideBrush = new SolidBrush(Color.FromArgb(170, 161, 98, 7)))
        {
            g.FillRectangle(sideBrush, sideRect);
        }

        // Glossy raised top face
        using (var topBrush = new LinearGradientBrush(
                   topRect,
                   Color.FromArgb((int)(110 + (1.0 - paintProgress) * 90), 251, 191, 36),
                   Color.FromArgb((int)(65 + (1.0 - paintProgress) * 50), 217, 119, 6),
                   LinearGradientMode.ForwardDiagonal))
        using (var topPen = new Pen(Color.FromArgb(220, Theme.WarningAmber), 1.3f))
        {
            g.FillRectangle(topBrush, topRect);
            g.DrawRectangle(topPen, topRect.X, topRect.Y, topRect.Width, topRect.Height);
        }

        // Expanding 3D elliptical ripple ring on paint
        if (paintProgress < 1.0)
        {
            float cx = cellRect.X + cellRect.Width / 2f;
            float cy = cellRect.Y + cellRect.Height / 2f - popLift * 0.5f;
            float rx = cellSize * (0.20f + 0.44f * eased);
            float ry = rx * 0.66f;
            int ringAlpha = (int)((1.0 - paintProgress) * 215);
            using var ripplePen = new Pen(Color.FromArgb(ringAlpha, 253, 224, 71), 2.2f);
            g.DrawEllipse(ripplePen, cx - rx, cy - ry, rx * 2, ry * 2);
        }
    }

    private static void DrawWallTile3D(Graphics g, RectangleF cellRect, float wallHeight)
    {
        var baseRect = RectangleF.Inflate(cellRect, -1.5f, -1.5f);
        if (baseRect.Width < 4 || baseRect.Height < 4) return;

        // Top cap shifted upward for 3D extrusion
        var topRect = new RectangleF(baseRect.X, baseRect.Y - wallHeight, baseRect.Width, baseRect.Height - wallHeight * 0.15f);
        var frontRect = new RectangleF(baseRect.X, topRect.Bottom, baseRect.Width, baseRect.Bottom - topRect.Bottom);

        if (frontRect.Height >= 1f)
        {
            // Dark shaded south-facing extruded wall face
            using var frontBrush = new LinearGradientBrush(
                frontRect,
                Color.FromArgb(42, 54, 73),
                Color.FromArgb(18, 25, 38),
                LinearGradientMode.Vertical);
            g.FillRectangle(frontBrush, frontRect);

            // Subtle vertical armor panel seams
            using var seamPen = new Pen(Color.FromArgb(40, 148, 163, 184), 1f);
            float midX = frontRect.X + frontRect.Width * 0.5f;
            g.DrawLine(seamPen, midX, frontRect.Y + 1, midX, frontRect.Bottom - 1);
            using var frontBorder = new Pen(Color.FromArgb(15, 23, 42), 1f);
            g.DrawRectangle(frontBorder, frontRect.X, frontRect.Y, frontRect.Width, frontRect.Height);
        }

        if (topRect.Width >= 2f && topRect.Height >= 2f)
        {
            // Metallic top cap with diagonal hatch + specular upper-left bevel
            using var topBrush = new LinearGradientBrush(
                topRect,
                Color.FromArgb(88, 104, 128),
                Color.FromArgb(48, 61, 80),
                LinearGradientMode.ForwardDiagonal);
            using var hatch = new HatchBrush(HatchStyle.ForwardDiagonal, Color.FromArgb(45, 226, 232, 240), Color.Transparent);
            g.FillRectangle(topBrush, topRect);
            g.FillRectangle(hatch, topRect);

            // Upper-left bright bevel highlight + lower-right crisp rim
            using var hiPen = new Pen(Color.FromArgb(165, 196, 212, 230), 1.4f);
            using var edgePen = new Pen(Color.FromArgb(30, 41, 59), 1f);
            g.DrawRectangle(edgePen, topRect.X, topRect.Y, topRect.Width, topRect.Height);
            g.DrawLine(hiPen, topRect.X + 1, topRect.Y + 1, topRect.Right - 1, topRect.Y + 1);
            g.DrawLine(hiPen, topRect.X + 1, topRect.Y + 1, topRect.X + 1, topRect.Bottom - 1);
        }
    }

    private void DrawGoalBase3D(Graphics g, RectangleF cellRect, double now)
    {
        float cx = cellRect.X + cellRect.Width / 2f;
        float cy = cellRect.Y + cellRect.Height / 2f;
        float rx = cellRect.Width * 0.40f;
        float ry = rx * 0.68f;

        using var glowBrush = new SolidBrush(Color.FromArgb(48, Theme.SuccessEmerald));
        using var ringPen = new Pen(Theme.SuccessEmerald, 2f);
        using var innerBrush = new SolidBrush(Color.FromArgb(160, Theme.SuccessEmerald));

        g.FillEllipse(glowBrush, cx - rx * 1.15f, cy - ry * 1.15f, rx * 2.3f, ry * 2.3f);
        g.DrawEllipse(ringPen, cx - rx, cy - ry, rx * 2f, ry * 2f);
        g.FillEllipse(innerBrush, cx - rx * 0.45f, cy - ry * 0.45f, rx * 0.90f, ry * 0.90f);

        // Expanding 3D elliptical goal-reached celebration ripples
        if (_goalAnimStartMs >= 0)
        {
            double gp = Math.Clamp((now - _goalAnimStartMs) / GoalPulseMs, 0.0, 1.0);
            for (int ring = 0; ring < 2; ring++)
            {
                double rp = Math.Clamp((gp - ring * 0.18) / 0.82, 0.0, 1.0);
                if (rp <= 0.0 || rp >= 1.0) continue;
                float erx = cellRect.Width * (0.34f + 0.98f * EaseOutCubic((float)rp));
                float ery = erx * 0.68f;
                int alpha = (int)((1.0 - rp) * 225);
                using var gpPen = new Pen(Color.FromArgb(alpha, Theme.SuccessEmerald), 2.8f - (float)rp * 1.4f);
                g.DrawEllipse(gpPen, cx - erx, cy - ery, erx * 2, ery * 2);
            }
        }
    }

    private void DrawGoalBeacon3D(Graphics g, RectangleF cellRect, float cellSize, double now)
    {
        float cx = cellRect.X + cellRect.Width / 2f;
        float baseCy = cellRect.Y + cellRect.Height / 2f;
        float pillarH = cellSize * 0.56f;

        // Translucent rising holographic light beam
        var beamRect = new RectangleF(cx - cellSize * 0.24f, baseCy - pillarH, cellSize * 0.48f, pillarH);
        if (beamRect.Width >= 1 && beamRect.Height >= 1)
        {
            var beamPts = new[]
            {
                new PointF(cx - cellSize * 0.20f, baseCy),
                new PointF(cx + cellSize * 0.20f, baseCy),
                new PointF(cx + cellSize * 0.12f, baseCy - pillarH),
                new PointF(cx - cellSize * 0.12f, baseCy - pillarH)
            };
            using var beamBrush = new LinearGradientBrush(
                beamRect,
                Color.FromArgb(12, Theme.SuccessEmerald),
                Color.FromArgb(105, Theme.SuccessEmerald),
                LinearGradientMode.Vertical);
            g.FillPolygon(beamBrush, beamPts);
        }

        // Hovering 3D emerald diamond crystal (gentle idle bob + extra lift on goal arrival!)
        float idleBob = MathF.Sin((float)(now * 0.0032)) * cellSize * 0.065f;
        float extraLift = 0f;
        if (_goalAnimStartMs >= 0)
        {
            double gp = Math.Clamp((now - _goalAnimStartMs) / GoalPulseMs, 0.0, 1.0);
            extraLift = MathF.Sin((float)(gp * Math.PI)) * cellSize * 0.24f;
        }
        float dCy = baseCy - cellSize * 0.36f - extraLift + idleBob;
        float dW = cellSize * 0.16f;
        float dH = cellSize * 0.24f;

        var topPt = new PointF(cx, dCy - dH);
        var rightPt = new PointF(cx + dW, dCy);
        var botPt = new PointF(cx, dCy + dH);
        var leftPt = new PointF(cx - dW, dCy);

        using var leftFacet = new SolidBrush(Color.FromArgb(235, 52, 211, 153));
        using var rightFacet = new SolidBrush(Color.FromArgb(235, 5, 150, 105));
        using var rimPen = new Pen(Color.FromArgb(209, 250, 229), 1.1f);
        g.FillPolygon(leftFacet, new[] { topPt, leftPt, botPt });
        g.FillPolygon(rightFacet, new[] { topPt, rightPt, botPt });
        g.DrawPolygon(rimPen, new[] { topPt, rightPt, botPt, leftPt });
    }

    private void DrawBreadcrumbTrail3D(Graphics g, RectangleF board, float cellSize)
    {
        if (_trail.Count <= 1) return;

        int count = _trail.Count;
        var points = new PointF[count];
        for (int i = 0; i < count; i++)
        {
            points[i] = (i == count - 1 && _moveActive)
                ? GetCellCenter(board, cellSize, _visualX, _visualY)
                : GetCellCenter(board, cellSize, _trail[i].X, _trail[i].Y);
        }

        // Soft glowing trail ribbon on the floor
        using var glowPen = new Pen(Color.FromArgb(46, Theme.AccentCyan), Math.Max(5f, cellSize * 0.18f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(glowPen, points);

        using var trailPen = new Pen(Color.FromArgb(165, Theme.AccentCyan), Math.Max(2.2f, cellSize * 0.085f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(trailPen, points);

        using var dotBrush = new SolidBrush(Color.FromArgb(200, 186, 230, 253));
        float dotR = Math.Max(2.0f, cellSize * 0.068f);
        for (int i = 0; i < count - 1; i++)
        {
            var c = points[i];
            g.FillEllipse(dotBrush, c.X - dotR, c.Y - dotR, dotR * 2, dotR * 2);
        }
    }

    private void DrawRobot3D(Graphics g, RectangleF board, float cellSize, double now)
    {
        var floorCenter = GetCellCenter(board, cellSize, _visualX, _visualY);

        // Subtle damped micro-shake when hitting a wall or boundary
        float shakeX = 0f;
        float shakeY = 0f;
        if (_crashAnimStartMs >= 0)
        {
            double cp = Math.Clamp((now - _crashAnimStartMs) / CrashPulseMs, 0.0, 1.0);
            float amp = (float)(Math.Pow(1.0 - cp, 2.0) * 4.5);
            shakeX = (float)Math.Sin(cp * Math.PI * 10.0) * amp;
            shakeY = (float)Math.Cos(cp * Math.PI * 8.0) * amp * 0.6f;
        }

        // Compute normalized movement phase for hover lift, tilt, thrusters, and antenna lag
        float movePhase = 0f;
        float turnBounce = 0f;
        if (_moveActive)
        {
            double t = Math.Clamp((now - _moveAnimStartMs) / _moveAnimDurationMs, 0.0, 1.0);
            if (_isTranslating) movePhase = MathF.Sin((float)(t * Math.PI));
            if (_isTurning) turnBounce = MathF.Sin((float)(t * Math.PI));
        }

        float hoverBase = Math.Clamp(cellSize * 0.14f, 4f, 8f);
        float extrudeDepth = Math.Clamp(cellSize * 0.22f, 5f, 11f);
        float liftOffset = hoverBase + movePhase * cellSize * 0.12f + turnBounce * cellSize * 0.05f;

        var (dx, dy) = _robotDir.ToDelta();
        var ahead = new GridPoint(_robotPos.X + dx, _robotPos.Y + dy);
        bool blocked = _gridMap.IsWallOrBoundary(ahead);
        Color beamColor = blocked ? Theme.ErrorCoral : Theme.SuccessEmerald;

        float bodySize = Math.Max(10f, cellSize * 0.62f);
        int cornerR = Math.Max(4, (int)(bodySize * 0.26f));
        float angleRad = _visualAngle * (MathF.PI / 180f);
        float fwdX = MathF.Cos(angleRad);
        float fwdY = MathF.Sin(angleRad);

        // 1. Ground contact shadow (shrinks & softens as the robot lifts!)
        float shadowScale = 1.0f - movePhase * 0.18f;
        float shRx = bodySize * 0.56f * shadowScale;
        float shRy = bodySize * 0.36f * shadowScale;
        int shAlpha = (int)(120 - movePhase * 32);
        using (var shBrush = new SolidBrush(Color.FromArgb(shAlpha, 0, 0, 0)))
        {
            g.FillEllipse(shBrush,
                floorCenter.X + shakeX - shRx + 2f,
                floorCenter.Y + shakeY - shRy + cellSize * 0.14f,
                shRx * 2f,
                shRy * 2f);
        }

        // 2. Floor sensor cone (soft breathing pulse when idle) + crash shockwave ring
        float breath = (MathF.Sin((float)(now * 0.0036)) + 1f) * 0.5f;
        var floorState = g.Save();
        g.TranslateTransform(floorCenter.X + shakeX, floorCenter.Y + shakeY);
        g.RotateTransform(_visualAngle);
        float beamLen = cellSize * (0.62f + 0.055f * breath + 0.07f * movePhase);
        var conePts = new[]
        {
            new PointF(cellSize * 0.22f, 0),
            new PointF(beamLen, -cellSize * 0.21f),
            new PointF(beamLen, cellSize * 0.21f)
        };
        int coneAlpha = (blocked ? 78 : 54) + (int)(breath * 28f);
        using (var coneBrush = new SolidBrush(Color.FromArgb(coneAlpha, beamColor)))
        {
            g.FillPolygon(coneBrush, conePts);
        }
        g.Restore(floorState);

        if (_hasCrashError)
        {
            float erx = cellSize * 0.44f;
            float ery = erx * 0.68f;
            using var crashPen = new Pen(Theme.ErrorCoral, 2.4f);
            g.DrawEllipse(crashPen, floorCenter.X + shakeX - erx, floorCenter.Y + shakeY - ery, erx * 2, ery * 2);

            if (_crashAnimStartMs >= 0)
            {
                double cp = Math.Clamp((now - _crashAnimStartMs) / CrashPulseMs, 0.0, 1.0);
                float srx = cellSize * (0.34f + 0.80f * EaseOutCubic((float)cp));
                float sry = srx * 0.68f;
                int sa = (int)((1.0 - cp) * 230);
                using var shockPen = new Pen(Color.FromArgb(sa, Theme.ErrorCoral), 3.2f - (float)cp * 1.6f);
                g.DrawEllipse(shockPen, floorCenter.X + shakeX - srx, floorCenter.Y + shakeY - sry, srx * 2, sry * 2);
            }
        }

        // 3. Hovering 3D extruded robot body (screen-vertical extrusion keeps depth true at ALL angles!)
        float cx = floorCenter.X + shakeX;
        float cy = floorCenter.Y + shakeY - liftOffset;
        float halfW = bodySize * (0.5f + 0.03f * movePhase);
        float halfH = bodySize * (0.43f - 0.015f * movePhase); // slight 3/4 foreshortening!

        // Twin glowing rear thruster cones when gliding forward
        if (movePhase > 0.05f)
        {
            var thrState = g.Save();
            g.TranslateTransform(cx, cy + extrudeDepth * 0.35f);
            g.RotateTransform(_visualAngle);
            float thrLen = cellSize * (0.20f + 0.30f * movePhase);
            for (int side = -1; side <= 1; side += 2)
            {
                float ty = side * bodySize * 0.16f;
                var thrPts = new[]
                {
                    new PointF(-bodySize * 0.32f, ty - bodySize * 0.08f),
                    new PointF(-bodySize * 0.32f - thrLen, ty),
                    new PointF(-bodySize * 0.32f, ty + bodySize * 0.08f)
                };
                using var thrBrush = new SolidBrush(Color.FromArgb((int)(165 * movePhase), Theme.AccentCyan));
                g.FillPolygon(thrBrush, thrPts);
            }
            g.Restore(thrState);
        }

        // Extruded dark-blue side/front skirt layers (stacked bottom -> top for smooth 3D rounded walls)
        int layers = Math.Max(4, (int)extrudeDepth);
        for (int layer = layers; layer >= 1; layer--)
        {
            float ly = cy + layer;
            float shade = 1.0f - (layer / (float)layers) * 0.55f;
            var layerRect = Rectangle.Round(new RectangleF(cx - halfW, ly - halfH, halfW * 2, halfH * 2));
            Color sideColor = Color.FromArgb(
                Math.Clamp((int)(24 * shade), 0, 255),
                Math.Clamp((int)(78 * shade), 0, 255),
                Math.Clamp((int)(178 * shade), 0, 255));
            using var lPath = Theme.CreateRoundedRect(layerRect, cornerR);
            using var lBrush = new SolidBrush(sideColor);
            g.FillPath(lBrush, lPath);
        }

        // Top glowing chassis deck
        var deckRectF = new RectangleF(cx - halfW, cy - halfH, halfW * 2, halfH * 2);
        var deckRect = Rectangle.Round(deckRectF);
        using (var deckPath = Theme.CreateRoundedRect(deckRect, cornerR))
        using (var deckBrush = new LinearGradientBrush(
                   deckRect,
                   Color.FromArgb(96, 210, 252),
                   Color.FromArgb(29, 78, 216),
                   LinearGradientMode.ForwardDiagonal))
        using (var rimPen = new Pen(Color.FromArgb(224, 242, 254), 1.5f))
        {
            g.FillPath(deckBrush, deckPath);

            // Glossy curved specular sheen across upper-left face
            var sheenRect = new RectangleF(deckRectF.X + 3, deckRectF.Y + 2, deckRectF.Width * 0.72f, deckRectF.Height * 0.36f);
            if (sheenRect.Width >= 2 && sheenRect.Height >= 2)
            {
                using var sheenBrush = new SolidBrush(Color.FromArgb(72, 255, 255, 255));
                using var sheenPath = Theme.CreateRoundedRect(Rectangle.Round(sheenRect), Math.Max(2, cornerR - 2));
                g.FillPath(sheenBrush, sheenPath);
            }

            g.DrawPath(rimPen, deckPath);
        }

        // Directional 3D visor turret facing _visualAngle
        float visorCx = cx + fwdX * (halfW * 0.44f);
        float visorCy = cy + fwdY * (halfH * 0.38f);
        var visorState = g.Save();
        g.TranslateTransform(visorCx, visorCy);
        g.RotateTransform(_visualAngle);
        float visorW = bodySize * 0.30f;
        float visorH = bodySize * 0.46f;
        var visorRect = Rectangle.Round(new RectangleF(-visorW * 0.45f, -visorH / 2f, visorW, visorH));
        using (var visorPath = Theme.CreateRoundedRect(visorRect, 3))
        using (var visorBrush = new SolidBrush(Color.FromArgb(11, 15, 25)))
        using (var visorRim = new Pen(Color.FromArgb(130, 186, 230, 253), 1f))
        {
            g.FillPath(visorBrush, visorPath);
            g.DrawPath(visorRim, visorPath);
        }

        float eyeR = Math.Max(1.8f, bodySize * 0.08f);
        Color eyeColor = blocked ? Theme.ErrorCoral : Color.FromArgb(103, 232, 249);
        using (var eyeGlow = new SolidBrush(Color.FromArgb(90, eyeColor)))
        using (var eyeBrush = new SolidBrush(eyeColor))
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float ey = side * visorH * 0.24f;
                float ex = visorW * 0.08f;
                g.FillEllipse(eyeGlow, ex - eyeR * 1.55f, ey - eyeR * 1.55f, eyeR * 3.1f, eyeR * 3.1f);
                g.FillEllipse(eyeBrush, ex - eyeR, ey - eyeR, eyeR * 2, eyeR * 2);
            }
        }
        g.Restore(visorState);

        // 3D antenna mast + glowing tip orb (tilts gently backward with forward motion!)
        float antBaseX = cx - fwdX * (halfW * 0.14f);
        float antBaseY = cy - halfH * 0.12f;
        float antHeight = Math.Clamp(cellSize * 0.26f, 6f, 13f);
        float tiltLag = movePhase * 4.5f;
        float antTipX = antBaseX - fwdX * tiltLag;
        float antTipY = antBaseY - antHeight - fwdY * (tiltLag * 0.5f);

        using (var mastPen = new Pen(Color.FromArgb(226, 232, 240), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(mastPen, antBaseX, antBaseY, antTipX, antTipY);
        }
        Color orbColor = _hasCrashError ? Theme.ErrorCoral : (blocked ? Theme.WarningAmber : Color.FromArgb(103, 232, 249));
        float orbR = Math.Max(2.2f, cellSize * 0.068f);
        using (var orbGlow = new SolidBrush(Color.FromArgb(95, orbColor)))
        using (var orbBrush = new SolidBrush(orbColor))
        {
            g.FillEllipse(orbGlow, antTipX - orbR * 1.9f, antTipY - orbR * 1.9f, orbR * 3.8f, orbR * 3.8f);
            g.FillEllipse(orbBrush, antTipX - orbR, antTipY - orbR, orbR * 2f, orbR * 2f);
        }
    }

    private void DrawParticles3D(Graphics g, RectangleF board, float cellSize, double now)
    {
        if (_particles.Count == 0) return;

        foreach (var p in _particles)
        {
            double age = now - p.StartMs;
            if (age < 0 || age >= p.DurationMs) continue;

            float t = (float)(age / p.DurationMs);
            float gx = p.OriginX + p.Vx * t;
            float gy = p.OriginY + p.Vy * t;
            // Simple parabolic arc along vertical Z axis
            float gz = Math.Max(0f, p.Vz * t - 1.15f * t * t);

            var pt = GetCellCenter(board, cellSize, gx, gy);
            float sx = pt.X;
            float sy = pt.Y - gz * cellSize * 0.85f;
            float size = p.Size * (1.0f - t * 0.45f);
            int alpha = (int)((1.0f - t) * 235f);

            using var glowBrush = new SolidBrush(Color.FromArgb(alpha / 3, p.Color));
            using var brush = new SolidBrush(Color.FromArgb(alpha, p.Color));
            g.FillEllipse(glowBrush, sx - size * 1.8f, sy - size * 1.8f, size * 3.6f, size * 3.6f);
            g.FillEllipse(brush, sx - size, sy - size, size * 2f, size * 2f);
        }
    }

    private static RectangleF GetCellRect(RectangleF board, float cellSize, int gx, int gy)
    {
        int screenRow = (GridMap.GridSize - 1) - gy;
        return new RectangleF(
            board.X + gx * cellSize,
            board.Y + screenRow * cellSize,
            cellSize,
            cellSize);
    }

    private static PointF GetCellCenter(RectangleF board, float cellSize, float gx, float gy)
    {
        float screenRow = (GridMap.GridSize - 1) - gy;
        return new PointF(
            board.X + (gx + 0.5f) * cellSize,
            board.Y + (screenRow + 0.5f) * cellSize);
    }

    private static float DirectionToDegrees(Direction dir) => dir switch
    {
        Direction.East => 0f,
        Direction.South => 90f,
        Direction.West => 180f,
        Direction.North => -90f,
        _ => 0f
    };

    private static float NormalizeAngleDelta(float delta)
    {
        while (delta > 180f) delta -= 360f;
        while (delta < -180f) delta += 360f;
        return delta;
    }

    private static float NormalizeDegrees(float deg)
    {
        deg %= 360f;
        if (deg > 180f) deg -= 360f;
        if (deg <= -180f) deg += 360f;
        return deg;
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_hostForm is not null)
            {
                _hostForm.Resize -= HostForm_Resize;
                _hostForm = null;
            }
            _animTimer.Stop();
            _animTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
