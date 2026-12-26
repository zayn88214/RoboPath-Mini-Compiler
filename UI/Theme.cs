using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace RoboPath.UI;

internal static class Theme
{
    // Core Surfaces
    public static readonly Color BgCanvas = Color.FromArgb(11, 15, 25);        // #0B0F19
    public static readonly Color BgSurface = Color.FromArgb(17, 24, 39);       // #111827
    public static readonly Color BgElevated = Color.FromArgb(22, 30, 46);      // #161E2E
    public static readonly Color BgEditor = Color.FromArgb(13, 18, 30);        // #0D121E
    public static readonly Color BgGutter = Color.FromArgb(16, 22, 36);        // #101624
    public static readonly Color BgHover = Color.FromArgb(30, 41, 59);         // #1E293B
    public static readonly Color BgSelectedRow = Color.FromArgb(30, 58, 138);  // #1E3A8A

    // Borders
    public static readonly Color BorderSubtle = Color.FromArgb(31, 41, 55);    // #1F2937
    public static readonly Color BorderStrong = Color.FromArgb(51, 65, 85);    // #334155

    // Text
    public static readonly Color TextPrimary = Color.FromArgb(243, 244, 246);  // #F3F4F6
    public static readonly Color TextSecondary = Color.FromArgb(156, 163, 175);// #9CA3AF
    public static readonly Color TextMuted = Color.FromArgb(107, 114, 128);    // #6B7280

    // Accents & Status
    public static readonly Color AccentCyan = Color.FromArgb(56, 189, 248);    // #38BDF8
    public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);     // #2563EB
    public static readonly Color AccentBlueHover = Color.FromArgb(59, 130, 246);
    public static readonly Color AccentPurple = Color.FromArgb(192, 132, 252); // #C084FC
    public static readonly Color SuccessEmerald = Color.FromArgb(16, 185, 129);// #10B981
    public static readonly Color WarningAmber = Color.FromArgb(245, 158, 11);  // #F59E0B
    public static readonly Color ErrorCoral = Color.FromArgb(239, 68, 68);     // #EF4444

    // Syntax Highlighting
    public static readonly Color SyntaxKeyword = Color.FromArgb(192, 132, 252);
    public static readonly Color SyntaxCommand = Color.FromArgb(56, 189, 248);
    public static readonly Color SyntaxSensor = Color.FromArgb(52, 211, 153);
    public static readonly Color SyntaxNumber = Color.FromArgb(251, 191, 36);
    public static readonly Color SyntaxOperator = Color.FromArgb(148, 163, 184);
    public static readonly Color SyntaxComment = Color.FromArgb(107, 114, 128);

    // Fonts
    public static readonly Font FontUiRegular = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontUiSmall = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font FontUiSemiBold = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font FontTitle = new("Segoe UI", 13.5f, FontStyle.Bold);
    public static readonly Font FontCode = CreateMonoFont(10.5f, FontStyle.Regular);
    public static readonly Font FontCodeSmall = CreateMonoFont(9.25f, FontStyle.Regular);
    public static readonly Font FontCodeBold = CreateMonoFont(9.5f, FontStyle.Bold);

    private static Font CreateMonoFont(float size, FontStyle style)
    {
        foreach (var family in new[] { "Cascadia Code", "Cascadia Mono", "Consolas" })
        {
            using var test = new Font(family, size, style);
            if (string.Equals(test.Name, family, StringComparison.OrdinalIgnoreCase))
            {
                return new Font(family, size, style);
            }
        }
        return new Font("Consolas", size, style);
    }

    public static GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        if (d <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

    public static void EnableDarkTitleBar(Form form)
    {
        try
        {
            int useDark = 1;
            const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
            _ = DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
        }
        catch
        {
            // Ignore on older Windows versions that do not support DWMWA_USE_IMMERSIVE_DARK_MODE
        }
    }

    public static void EnableDarkScrollbars(Control control)
    {
        try
        {
            if (control.IsHandleCreated)
            {
                _ = SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            }
        }
        catch
        {
            // Safe fallback on unsupported OS versions
        }
    }

    /// <summary>
    /// Renders the RoboPath cyan-to-blue robot emblem into a crisp in-memory Icon for title bar and taskbar.
    /// </summary>
    public static Icon CreateAppIcon(int size = 64)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            float pad = Math.Max(2f, size * 0.05f);
            var rect = new RectangleF(pad, pad, size - pad * 2, size - pad * 2);
            using var bgPath = CreateRoundedRect(Rectangle.Round(rect), (int)(size * 0.24f));
            using var bgBrush = new LinearGradientBrush(rect, AccentCyan, AccentBlue, LinearGradientMode.ForwardDiagonal);
            g.FillPath(bgBrush, bgPath);

            using var rimPen = new Pen(Color.FromArgb(140, 224, 242, 254), Math.Max(1f, size * 0.025f));
            g.DrawPath(rimPen, bgPath);

            float stroke = Math.Max(2f, size * 0.06f);
            using var botPen = new Pen(Color.White, stroke) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            float headX = size * 0.24f;
            float headY = size * 0.34f;
            float headW = size * 0.52f;
            float headH = size * 0.42f;
            using var headPath = CreateRoundedRect(Rectangle.Round(new RectangleF(headX, headY, headW, headH)), (int)(size * 0.08f));
            g.DrawPath(botPen, headPath);

            // Antenna mast + tip
            float cx = size * 0.5f;
            g.DrawLine(botPen, cx, size * 0.21f, cx, headY);
            float antR = size * 0.048f;
            using var whiteBrush = new SolidBrush(Color.White);
            g.FillEllipse(whiteBrush, cx - antR, size * 0.16f - antR, antR * 2, antR * 2);

            // Glowing eyes
            float eyeR = Math.Max(2f, size * 0.055f);
            float eyeY = headY + headH * 0.48f;
            g.FillEllipse(whiteBrush, cx - headW * 0.20f - eyeR, eyeY - eyeR, eyeR * 2, eyeR * 2);
            g.FillEllipse(whiteBrush, cx + headW * 0.20f - eyeR, eyeY - eyeR, eyeR * 2, eyeR * 2);
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public static void ApplyDarkMenuTheme(ContextMenuStrip menu)
    {
        menu.BackColor = BgElevated;
        menu.ForeColor = TextPrimary;
        menu.ShowImageMargin = false;
        menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable())
        {
            RoundedEdges = false
        };
        foreach (ToolStripItem item in menu.Items)
        {
            item.BackColor = BgElevated;
            item.ForeColor = TextPrimary;
            if (item is ToolStripSeparator sep)
            {
                sep.ForeColor = BorderSubtle;
            }
        }
    }

    private sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => BgElevated;
        public override Color MenuBorder => BorderStrong;
        public override Color MenuItemBorder => AccentCyan;
        public override Color MenuItemSelected => BgHover;
        public override Color MenuItemSelectedGradientBegin => BgHover;
        public override Color MenuItemSelectedGradientEnd => BgHover;
        public override Color MenuItemPressedGradientBegin => BgSelectedRow;
        public override Color MenuItemPressedGradientEnd => BgSelectedRow;
        public override Color SeparatorDark => BorderSubtle;
        public override Color SeparatorLight => BorderSubtle;
        public override Color ImageMarginGradientBegin => BgElevated;
        public override Color ImageMarginGradientMiddle => BgElevated;
        public override Color ImageMarginGradientEnd => BgElevated;
    }
}

/// <summary>
/// Owner-drawn dark-theme styler attached to standard WinForms ComboBoxes so VS Form Designer
/// stays untouched while eliminating bright white native dropdown chrome.
/// </summary>
internal sealed class DarkComboBoxStyler : NativeWindow
{
    private const int WM_PAINT = 0x000F;
    private const int WM_PRINT = 0x0317;
    private const int WM_PRINTCLIENT = 0x0318;
    private readonly ComboBox _combo;
    private bool _hovered;

    public static DarkComboBoxStyler Attach(ComboBox combo) => new(combo);

    private DarkComboBoxStyler(ComboBox combo)
    {
        _combo = combo;
        _combo.DrawMode = DrawMode.OwnerDrawFixed;
        _combo.FlatStyle = FlatStyle.Flat;
        _combo.DropDownStyle = ComboBoxStyle.DropDownList;
        _combo.BackColor = Theme.BgElevated;
        _combo.ForeColor = Theme.TextPrimary;
        _combo.ItemHeight = Math.Max(18, TextRenderer.MeasureText("Ag", _combo.Font).Height + 4);

        _combo.DrawItem += OnDrawItem;
        _combo.MouseEnter += (_, _) => { _hovered = true; _combo.Invalidate(); };
        _combo.MouseLeave += (_, _) => { _hovered = false; _combo.Invalidate(); };
        _combo.GotFocus += (_, _) => _combo.Invalidate();
        _combo.LostFocus += (_, _) => _combo.Invalidate();
        _combo.HandleCreated += (_, _) =>
        {
            AssignHandle(_combo.Handle);
            Theme.EnableDarkScrollbars(_combo);
        };
        _combo.HandleDestroyed += (_, _) => ReleaseHandle();
        _combo.Disposed += (_, _) => ReleaseHandle();

        if (_combo.IsHandleCreated)
        {
            AssignHandle(_combo.Handle);
            Theme.EnableDarkScrollbars(_combo);
        }
    }

    private void OnDrawItem(object? sender, DrawItemEventArgs e)
    {
        var g = e.Graphics;
        bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
        bool isSelected = (e.State & DrawItemState.Selected) != 0 && !isEditBox;

        Color bg = isEditBox
            ? Theme.BgElevated
            : isSelected
                ? Theme.BgSelectedRow
                : Theme.BgSurface;
        Color fg = !_combo.Enabled
            ? Theme.TextMuted
            : isSelected
                ? Color.White
                : Theme.TextPrimary;

        using (var brush = new SolidBrush(bg))
        {
            g.FillRectangle(brush, e.Bounds);
        }

        if (e.Index >= 0 && e.Index < _combo.Items.Count)
        {
            string text = _combo.GetItemText(_combo.Items[e.Index]) ?? string.Empty;
            var textRect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 10), e.Bounds.Height);
            TextRenderer.DrawText(
                g,
                text,
                _combo.Font,
                textRect,
                fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (!_combo.IsHandleCreated) return;

        if (m.Msg == WM_PAINT)
        {
            IntPtr hdc = GetDC(_combo.Handle);
            if (hdc != IntPtr.Zero)
            {
                try
                {
                    using var g = Graphics.FromHdc(hdc);
                    PaintChrome(g);
                }
                finally
                {
                    ReleaseDC(_combo.Handle, hdc);
                }
            }
        }
        else if ((m.Msg == WM_PRINT || m.Msg == WM_PRINTCLIENT) && m.WParam != IntPtr.Zero)
        {
            using var g = Graphics.FromHdc(m.WParam);
            PaintChrome(g);
        }
    }

    private void PaintChrome(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int w = _combo.Width;
        int h = _combo.Height;
        if (w <= 4 || h <= 4) return;

        int btnW = Math.Max(20, SystemInformation.VerticalScrollBarWidth + 4);
        var btnRect = new Rectangle(w - btnW - 1, 1, btnW, h - 2);

        // Cover native bright arrow area with sleek dark button surface
        using (var btnBg = new SolidBrush(_hovered || _combo.DroppedDown ? Theme.BgHover : Theme.BgElevated))
        {
            g.FillRectangle(btnBg, btnRect);
        }

        // Subtle divider beside chevron
        using (var divPen = new Pen(Theme.BorderSubtle, 1f))
        {
            g.DrawLine(divPen, btnRect.Left, btnRect.Top + 3, btnRect.Left, btnRect.Bottom - 3);
        }

        // Crisp chevron arrow
        float cx = btnRect.Left + btnRect.Width / 2f;
        float cy = h / 2f + 0.5f;
        using var chevPen = new Pen(_combo.Focused || _hovered || _combo.DroppedDown ? Theme.AccentCyan : Theme.TextSecondary, 1.5f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        g.DrawLines(chevPen, new[]
        {
            new PointF(cx - 4f, cy - 2f),
            new PointF(cx, cy + 2f),
            new PointF(cx + 4f, cy - 2f)
        });

        // Re-stroke inner edge + outer border to wipe native white frame completely
        Color borderColor = (_combo.Focused || _hovered || _combo.DroppedDown)
            ? Theme.AccentCyan
            : Theme.BorderStrong;
        using var innerPen = new Pen(Theme.BgElevated, 1f);
        g.DrawRectangle(innerPen, 1, 1, Math.Max(0, w - btnW - 3), Math.Max(0, h - 3));
        using var outerPen = new Pen(borderColor, 1f);
        g.DrawRectangle(outerPen, 0, 0, w - 1, h - 1);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
}

/// <summary>
/// Clean rounded flat button with hover, press, and active-accent support.
/// </summary>
internal sealed class ModernButton : Control
{
    private bool _hovered;
    private bool _pressed;
    private Color _fillColor = Theme.BgElevated;
    private Color _borderColor = Theme.BorderStrong;
    private bool _isPrimary;
    private bool _isActivePill;

    public ModernButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint |
            ControlStyles.SupportsTransparentBackColor,
            true);
        Font = Theme.FontUiSemiBold;
        ForeColor = Theme.TextPrimary;
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Size = new Size(92, 30);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 7;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor
    {
        get => _fillColor;
        set { _fillColor = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor
    {
        get => _borderColor;
        set { _borderColor = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsPrimary
    {
        get => _isPrimary;
        set { _isPrimary = value; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActivePill
    {
        get => _isActivePill;
        set { _isActivePill = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        Color bg;
        Color border;
        Color textColor = Enabled ? ForeColor : Theme.TextMuted;

        if (!Enabled)
        {
            bg = Color.FromArgb(20, 26, 38);
            border = Theme.BorderSubtle;
        }
        else if (_isPrimary)
        {
            bg = _pressed ? Color.FromArgb(29, 78, 216) : _hovered ? Theme.AccentBlueHover : Theme.AccentBlue;
            border = Color.FromArgb(96, 165, 250);
            textColor = Color.White;
        }
        else if (_isActivePill)
        {
            bg = Color.FromArgb(22, 48, 75);
            border = Theme.AccentCyan;
            textColor = Theme.AccentCyan;
        }
        else
        {
            bg = _pressed ? Theme.BorderSubtle : _hovered ? Theme.BgHover : _fillColor;
            border = _hovered ? Theme.AccentCyan : _borderColor;
        }

        using var path = Theme.CreateRoundedRect(rect, CornerRadius);
        using var bgBrush = new SolidBrush(bg);
        using var borderPen = new Pen(border, 1f);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            rect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
