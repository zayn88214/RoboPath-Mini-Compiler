using System.Drawing.Drawing2D;
using RoboPath.Compiler;

namespace RoboPath.UI;

internal sealed partial class MainForm : Form
{
    // Compiler & Execution state
    private GridMap _activeMap = GridMap.CreateDefault();
    private CompilationResult? _compilation;
    private TacOptimizationResult? _optimizedTac;
    private bool _optimizeTacEnabled;
    private TacInterpreter? _interpreter;
    private bool _isDirty = true;
    private bool _hasUnsavedChanges;
    private int _currentSampleIndex;
    private bool _suppressSampleLoad;
    private bool _suppressMapLoad;

    // Runtime-constructed visual polish controls (kept out of MainForm.Designer.cs so VS Designer saves stay safe)
    private Icon? _appIcon;
    private readonly List<DarkComboBoxStyler> _comboStylers = new();
    private readonly ToolTip _toolTip = new();
    private ModernButton _btnSound = null!;
    private ModernButton _btnMaze = null!;
    private ModernButton _btnExport = null!;
    private ContextMenuStrip _mazeMenu = null!;
    private ContextMenuStrip _exportMenu = null!;
    private Panel _tokensContainer = null!;
    private Panel _tokensBanner = null!;
    private Panel _tacContainer = null!;
    private Panel _tacOptBar = null!;
    private ModernButton _btnToggleOptTac = null!;
    private Label _lblTacStats = null!;
    private Label _lblWatchEmpty = null!;

    // Proportional splitter persistence across window resizes
    private bool _splittersInitialized;
    private bool _applyingSplitRatios;
    private double _outerSplitRatio = 0.31;
    private double _centerSplitRatio = 0.47;
    private double _inspectorSplitRatio = 0.62;

    public MainForm()
    {
        InitializeComponent();
        Theme.EnableDarkTitleBar(this);
        InitializeRuntimeVisuals();

        SelectInspectorTab(0);
        UpdateSpeedInterval();

        // Populate dynamic items & select defaults
        _cmbSpeed.SelectedIndex = 1;
        _suppressMapLoad = true;
        _cmbMapPreset.SelectedIndex = 0;
        _suppressMapLoad = false;

        _suppressSampleLoad = true;
        foreach (var sample in SamplePrograms.All)
        {
            _cmbSamples.Items.Add(sample.Title);
        }
        _cmbSamples.SelectedIndex = 0;
        _suppressSampleLoad = false;
        LoadSampleProgram(0, autoCompile: true);
    }

    private void InitializeRuntimeVisuals()
    {
        // Attach custom GDI+ border and emblem painters
        _headerPanel.Paint += HeaderPanel_Paint;
        _toolbarPanel.Paint += PaintBottomBorder;
        _statusBar.Paint += PaintTopBorder;
        _editorCard.Paint += PaintCardBorder;
        _editorHeader.Paint += PaintBottomBorder;
        _snippetBar.Paint += PaintTopBorder;
        _arenaCard.Paint += PaintCardBorder;
        _arenaEditRow.Paint += PaintBottomBorder;
        _telemetryPanel.Paint += PaintTopBorder;
        _inspectorCard.Paint += PaintCardBorder;
        _inspectorTabBar.Paint += PaintBottomBorder;
        _diagnosticsCard.Paint += PaintCardBorder;
        _diagnosticsHeader.Paint += PaintBottomBorder;

        // Restore dark DataGridView styling here so Visual Studio Form Designer re-saves cannot reset it
        ApplyDarkGridTheme(_gridTokens);
        _colTokIdx.Width = 42;
        _colTokLoc.Width = 64;
        _colTokCategory.Width = 110;
        _colTokType.Width = 128;
        ApplyDarkGridTheme(_gridSymbols);
        ApplyDarkGridTheme(_gridWatch);
        ApplyDarkGridTheme(_gridTac);
        ApplyDarkGridTheme(_gridDiagnostics, wrapCells: true);
        _colDiagMessage.DefaultCellStyle = new DataGridViewCellStyle { WrapMode = DataGridViewTriState.True };

        // Restore custom ModernButton properties hidden from Designer serialization
        _btnCompile.IsPrimary = true;
        _btnModeInspect.IsActivePill = true;
        _btnModeInspect.CornerRadius = 5;
        _btnModeWall.CornerRadius = 5;
        _btnModeGoal.CornerRadius = 5;
        _btnModeStart.CornerRadius = 5;
        _btnClearWalls.CornerRadius = 5;
        _tabTokens.CornerRadius = 6;
        _tabAst.CornerRadius = 6;
        _tabSymbols.CornerRadius = 6;
        _tabTac.CornerRadius = 6;
        _btnSnippetStep.CornerRadius = 5;
        _btnSnippetTurnL.CornerRadius = 5;
        _btnSnippetTurnR.CornerRadius = 5;
        _btnSnippetPaint.CornerRadius = 5;
        _btnSnippetIfElse.CornerRadius = 5;
        _btnSnippetWhile.CornerRadius = 5;

        // Match DPI-accurate measured widths for buttons, pills, cursor indicator, and snippet chips
        SetMeasuredButtonWidth(_btnDocs, minWidth: 128, pad: 24);
        SetMeasuredButtonWidth(_btnCompile, minWidth: 84, pad: 20);
        SetMeasuredButtonWidth(_btnRun, minWidth: 68, pad: 20);
        SetMeasuredButtonWidth(_btnPause, minWidth: 68, pad: 20);
        SetMeasuredButtonWidth(_btnStepTac, minWidth: 82, pad: 20);
        SetMeasuredButtonWidth(_btnStepAction, minWidth: 96, pad: 22);
        SetMeasuredButtonWidth(_btnReset, minWidth: 68, pad: 20);
        SetMeasuredButtonWidth(_btnOpen, minWidth: 64, pad: 18);
        SetMeasuredButtonWidth(_btnSave, minWidth: 64, pad: 18);
        _toolbarRightFlow.Width = Math.Max(148, _btnOpen.Width + _btnSave.Width + 20);

        SetMeasuredButtonWidth(_btnModeInspect, minWidth: 56, pad: 16);
        SetMeasuredButtonWidth(_btnModeWall, minWidth: 48, pad: 14);
        SetMeasuredButtonWidth(_btnModeGoal, minWidth: 48, pad: 14);
        SetMeasuredButtonWidth(_btnModeStart, minWidth: 50, pad: 14);
        SetMeasuredButtonWidth(_btnClearWalls, minWidth: 50, pad: 14);

        _lblCursorPos.Width = Math.Max(104, TextRenderer.MeasureText("Ln 99, Col 99", _lblCursorPos.Font).Width + 14);
        _lblEditorHeader.Text = "SOURCE EDITOR";
        _lblSymbolsHeader.UseMnemonic = false;
        _lblSymbolsHeader.Text = "SYMBOL TABLE (Compile-Time Declarations)";
        _lblWatchHeader.UseMnemonic = false;
        _lblWatchHeader.Text = "LIVE WATCH (Vars & Temps)";
        _lblDiagnosticsHeader.UseMnemonic = false;
        _lblDiagnosticsHeader.Text = "DIAGNOSTICS";
        _colTacSrcLine.HeaderText = "Line";
        _colTacSrcLine.Width = 50;

        SetSnippetChipWidth(_btnSnippetStep);
        SetSnippetChipWidth(_btnSnippetTurnL);
        SetSnippetChipWidth(_btnSnippetTurnR);
        SetSnippetChipWidth(_btnSnippetPaint);
        SetSnippetChipWidth(_btnSnippetIfElse);
        SetSnippetChipWidth(_btnSnippetWhile);

        // Custom RoboPath title-bar & taskbar icon
        _appIcon = Theme.CreateAppIcon(64);
        Icon = _appIcon;
        ShowIcon = true;

        // Owner-drawn dark dropdowns (preserves native ComboBox types in MainForm.Designer.cs)
        _comboStylers.Add(DarkComboBoxStyler.Attach(_cmbSpeed));
        _comboStylers.Add(DarkComboBoxStyler.Attach(_cmbSamples));
        _comboStylers.Add(DarkComboBoxStyler.Attach(_cmbMapPreset));
        _treeAst.HandleCreated += (_, _) => Theme.EnableDarkScrollbars(_treeAst);

        // Balance telemetry columns & padding so "POS: (0, 0)", "ahead: clear", and "TAC: 0/1000" fit cleanly
        _telemetryPanel.Padding = new Padding(6, 5, 6, 5);
        if (_telemetryPanel.ColumnStyles.Count == 4)
        {
            _telemetryPanel.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 27F);
            _telemetryPanel.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 22F);
            _telemetryPanel.ColumnStyles[2] = new ColumnStyle(SizeType.Percent, 28F);
            _telemetryPanel.ColumnStyles[3] = new ColumnStyle(SizeType.Percent, 23F);
        }

        // Updated keyboard shortcut legend in status bar
        _lblShortcuts.Text = "F5 Compile  |  F6 Run  |  F10 Step  |  F11 Action  |  Ctrl+F Find  |  Ctrl+S Save";
        _lblShortcuts.Width = Math.Max(480, TextRenderer.MeasureText(_lblShortcuts.Text, _lblShortcuts.Font).Width + 24);

        // Header utility controls (Sound toggle muted by default, Maze JSON menu, Artifact Export menu)
        _mazeMenu = BuildMazeMenu();
        _exportMenu = BuildExportMenu();

        _btnSound = new ModernButton
        {
            Text = "Sound: Off",
            Size = new Size(88, 30),
            Margin = new Padding(8, 0, 0, 0),
            CornerRadius = 7,
            Font = Theme.FontUiSmall
        };
        SetMeasuredButtonWidth(_btnSound, minWidth: 84, pad: 20);
        _btnSound.Click += (_, _) => ToggleSound();

        _btnMaze = new ModernButton
        {
            Text = "Maze ▾",
            Size = new Size(74, 30),
            Margin = new Padding(8, 0, 0, 0),
            CornerRadius = 7,
            Font = Theme.FontUiSmall
        };
        SetMeasuredButtonWidth(_btnMaze, minWidth: 72, pad: 20);
        _btnMaze.Click += (_, _) => _mazeMenu.Show(_btnMaze, new Point(0, _btnMaze.Height + 2));

        _btnExport = new ModernButton
        {
            Text = "Export ▾",
            Size = new Size(82, 30),
            Margin = new Padding(8, 0, 0, 0),
            CornerRadius = 7,
            Font = Theme.FontUiSmall
        };
        SetMeasuredButtonWidth(_btnExport, minWidth: 78, pad: 20);
        _btnExport.Click += (_, _) => _exportMenu.Show(_btnExport, new Point(0, _btnExport.Height + 2));

        // RightToLeft flow: _btnDocs stays rightmost, followed leftward by Export, Maze, Sound
        _headerRightPanel.Controls.Add(_btnExport);
        _headerRightPanel.Controls.Add(_btnMaze);
        _headerRightPanel.Controls.Add(_btnSound);

        // Wrap Tokens grid so a Phase 1 partial-tokens amber banner can appear cleanly above it
        _tokensContainer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgSurface };
        _tokensBanner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 28,
            BackColor = Color.FromArgb(52, 36, 12),
            Visible = false
        };
        _tokensBanner.Paint += (_, e) =>
        {
            using var accent = new SolidBrush(Theme.WarningAmber);
            e.Graphics.FillRectangle(accent, 0, 0, 3, _tokensBanner.Height);
            using var border = new Pen(Color.FromArgb(120, Theme.WarningAmber));
            e.Graphics.DrawLine(border, 0, _tokensBanner.Height - 1, _tokensBanner.Width, _tokensBanner.Height - 1);
        };
        var lblPartialTokens = new Label
        {
            Dock = DockStyle.Fill,
            Text = "  Partial tokens — fix Phase 1 lexical error(s) before parsing.",
            Font = Theme.FontUiSmall,
            ForeColor = Color.FromArgb(253, 224, 71),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _tokensBanner.Controls.Add(lblPartialTokens);

        _inspectorBody.Controls.Remove(_gridTokens);
        _gridTokens.Dock = DockStyle.Fill;
        _gridTokens.Visible = true;
        _tokensContainer.Controls.Add(_gridTokens);
        _tokensContainer.Controls.Add(_tokensBanner);
        _inspectorBody.Controls.Add(_tokensContainer);

        // Wrap TAC grid with an optional TAC Optimizer toggle bar (unoptimized remains default)
        _tacContainer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgSurface };
        _tacOptBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Theme.BgElevated,
            Padding = new Padding(8, 4, 8, 4)
        };
        _tacOptBar.Paint += PaintBottomBorder;

        _btnToggleOptTac = new ModernButton
        {
            Text = "Optimize TAC: Off",
            Size = new Size(124, 24),
            Location = new Point(8, 4),
            CornerRadius = 5,
            Font = Theme.FontUiSmall
        };
        SetMeasuredButtonWidth(_btnToggleOptTac, minWidth: 120, pad: 18);
        _btnToggleOptTac.Click += (_, _) => ToggleTacOptimization();

        _lblTacStats = new Label
        {
            AutoEllipsis = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            Location = new Point(_btnToggleOptTac.Right + 10, 5),
            Size = new Size(220, 22),
            Font = Theme.FontCodeSmall,
            ForeColor = Theme.TextSecondary,
            Text = "Unoptimized (default)",
            TextAlign = ContentAlignment.MiddleLeft
        };
        _tacOptBar.Resize += (_, _) =>
        {
            _lblTacStats.Left = _btnToggleOptTac.Right + 10;
            _lblTacStats.Width = Math.Max(40, _tacOptBar.Width - _lblTacStats.Left - 8);
        };
        _tacOptBar.Controls.Add(_btnToggleOptTac);
        _tacOptBar.Controls.Add(_lblTacStats);

        _inspectorBody.Controls.Remove(_gridTac);
        _gridTac.Dock = DockStyle.Fill;
        _gridTac.Visible = true;
        _tacContainer.Controls.Add(_gridTac);
        _tacContainer.Controls.Add(_tacOptBar);
        _inspectorBody.Controls.Add(_tacContainer);

        // Empty-state overlay inside Live Watch (below column headers so headers stay visible)
        _lblWatchEmpty = new Label
        {
            Text = "Run or Step to inspect live variables",
            Font = Theme.FontUiSmall,
            ForeColor = Theme.TextMuted,
            BackColor = Theme.BgSurface,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = true
        };
        _gridWatch.Controls.Add(_lblWatchEmpty);
        _gridWatch.Resize += (_, _) => PositionWatchEmptyLabel();
        PositionWatchEmptyLabel();
        _lblWatchEmpty.BringToFront();

        // Keep splitters proportional when the user drags or resizes the window
        _outerSplit.SplitterMoved += (_, _) => CaptureSplitterRatios();
        _centerRightSplit.SplitterMoved += (_, _) => CaptureSplitterRatios();
        _inspectorSplit.SplitterMoved += (_, _) => CaptureSplitterRatios();
    }

    private ContextMenuStrip BuildMazeMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Save Custom Maze (.json)...", null, (_, _) => SaveMazeJson());
        menu.Items.Add("Load Custom Maze (.json)...", null, (_, _) => LoadMazeJson());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Clear All Walls", null, (_, _) => ClearMapWalls());
        Theme.ApplyDarkMenuTheme(menu);
        return menu;
    }

    private ContextMenuStrip BuildExportMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Export Tokens (.csv)...", null, (_, _) => ExportArtifact("tokens_csv"));
        menu.Items.Add("Export Tokens (.txt)...", null, (_, _) => ExportArtifact("tokens_txt"));
        menu.Items.Add("Export AST (.txt)...", null, (_, _) => ExportArtifact("ast_txt"));
        menu.Items.Add("Export Symbol Table (.csv)...", null, (_, _) => ExportArtifact("symbols_csv"));
        menu.Items.Add("Export Symbol Table (.txt)...", null, (_, _) => ExportArtifact("symbols_txt"));
        menu.Items.Add("Export TAC (.csv)...", null, (_, _) => ExportArtifact("tac_csv"));
        menu.Items.Add("Export TAC (.txt)...", null, (_, _) => ExportArtifact("tac_txt"));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Export Full Pipeline Report (.txt)...", null, (_, _) => ExportArtifact("full_txt"));
        Theme.ApplyDarkMenuTheme(menu);
        return menu;
    }

    private void PositionWatchEmptyLabel()
    {
        int top = Math.Max(24, _gridWatch.ColumnHeadersHeight + 2);
        _lblWatchEmpty.Bounds = new Rectangle(
            2,
            top,
            Math.Max(10, _gridWatch.ClientSize.Width - 4),
            Math.Max(20, _gridWatch.ClientSize.Height - top - 2));
    }

    private void ToggleSound()
    {
        SoundCues.Enabled = !SoundCues.Enabled;
        _btnSound.Text = SoundCues.Enabled ? "Sound: On" : "Sound: Off";
        _btnSound.IsActivePill = SoundCues.Enabled;
        if (SoundCues.Enabled) SoundCues.PlayPaint();
        SetStatus(SoundCues.Enabled ? "Audio cues enabled." : "Audio cues muted.", Theme.AccentCyan);
    }

    private static void SetMeasuredButtonWidth(ModernButton btn, int minWidth, int pad)
    {
        int measuredW = TextRenderer.MeasureText(btn.Text, btn.Font).Width + pad;
        btn.Width = Math.Max(minWidth, measuredW);
    }

    private static void ApplyDarkGridTheme(DarkGridView grid, bool wrapCells = false)
    {
        var wrap = wrapCells ? DataGridViewTriState.True : DataGridViewTriState.NotSet;
        grid.BackgroundColor = Theme.BgSurface;
        grid.GridColor = Theme.BorderSubtle;
        grid.EnableHeadersVisualStyles = false;
        grid.RowTemplate.Height = 24;
        foreach (DataGridViewColumn col in grid.Columns)
        {
            // Keep token, symbol, watch, TAC, and diagnostic rows in exact pipeline order
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.BgElevated,
            ForeColor = Theme.TextSecondary,
            Font = Theme.FontUiSmall,
            SelectionBackColor = Theme.BgElevated,
            SelectionForeColor = Theme.TextSecondary,
            Padding = new Padding(4, 0, 4, 0)
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.BgSurface,
            ForeColor = Theme.TextPrimary,
            Font = Theme.FontCodeSmall,
            SelectionBackColor = Theme.BgSelectedRow,
            SelectionForeColor = Color.White,
            Padding = new Padding(4, 0, 4, 0),
            WrapMode = wrap
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(20, 27, 44),
            ForeColor = Theme.TextPrimary,
            Font = Theme.FontCodeSmall,
            SelectionBackColor = Theme.BgSelectedRow,
            SelectionForeColor = Color.White,
            Padding = new Padding(4, 0, 4, 0),
            WrapMode = wrap
        };
    }

    private static void SetSnippetChipWidth(ModernButton btn)
    {
        int measuredW = TextRenderer.MeasureText(btn.Text, Theme.FontCodeSmall).Width + 12;
        btn.Width = Math.Max(42, measuredW);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        ApplySplitterRatios();
        _splittersInitialized = true;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_splittersInitialized && WindowState != FormWindowState.Minimized)
        {
            ApplySplitterRatios();
        }
        if (_cmbSamples is not null && _cmbSamples.IsHandleCreated)
        {
            _cmbSamples.Width = Math.Clamp(Width - 880, 150, 265);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5 || (e.Control && e.KeyCode == Keys.B))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            CompileOnly();
        }
        else if (e.KeyCode == Keys.F6)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            StartRun();
        }
        else if (e.KeyCode == Keys.F10)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            StepSingleTac();
        }
        else if (e.KeyCode == Keys.F11)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            StepRobotAction();
        }
        else if (e.Control && !e.Alt && e.KeyCode == Keys.S)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            SaveSourceFile();
        }
        else if (e.Control && !e.Alt && e.KeyCode == Keys.O)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            OpenSourceFile();
        }
        else if (e.Control && !e.Alt && e.KeyCode == Keys.F)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            _codeEditor.ShowFindBar();
        }
        base.OnKeyDown(e);
    }

    private void CaptureSplitterRatios()
    {
        if (!_splittersInitialized || _applyingSplitRatios || WindowState == FormWindowState.Minimized) return;
        if (_outerSplit.Width > 0)
            _outerSplitRatio = Math.Clamp((double)_outerSplit.SplitterDistance / _outerSplit.Width, 0.18, 0.55);
        if (_centerRightSplit.Width > 0)
            _centerSplitRatio = Math.Clamp((double)_centerRightSplit.SplitterDistance / _centerRightSplit.Width, 0.28, 0.72);
        if (_inspectorSplit.Height > 0)
            _inspectorSplitRatio = Math.Clamp((double)_inspectorSplit.SplitterDistance / _inspectorSplit.Height, 0.35, 0.80);
    }

    private void ApplySplitterRatios()
    {
        if (_applyingSplitRatios) return;
        _applyingSplitRatios = true;
        try
        {
            if (_outerSplit.Width > 900)
            {
                _outerSplit.Panel1MinSize = 260;
                _outerSplit.Panel2MinSize = 620;
                int dist = (int)(_outerSplit.Width * _outerSplitRatio);
                _outerSplit.SplitterDistance = Math.Clamp(dist, _outerSplit.Panel1MinSize, _outerSplit.Width - _outerSplit.Panel2MinSize - _outerSplit.SplitterWidth);
            }
            if (_centerRightSplit.Width > 620)
            {
                _centerRightSplit.Panel1MinSize = 350;
                _centerRightSplit.Panel2MinSize = 300;
                int dist = (int)(_centerRightSplit.Width * _centerSplitRatio);
                _centerRightSplit.SplitterDistance = Math.Clamp(dist, _centerRightSplit.Panel1MinSize, _centerRightSplit.Width - _centerRightSplit.Panel2MinSize - _centerRightSplit.SplitterWidth);
            }
            if (_inspectorSplit.Height > 320)
            {
                _inspectorSplit.Panel1MinSize = 160;
                _inspectorSplit.Panel2MinSize = 110;
                int dist = (int)(_inspectorSplit.Height * _inspectorSplitRatio);
                _inspectorSplit.SplitterDistance = Math.Clamp(dist, _inspectorSplit.Panel1MinSize, _inspectorSplit.Height - _inspectorSplit.Panel2MinSize - _inspectorSplit.SplitterWidth);
            }
        }
        catch
        {
            // Safe guard against extreme transient window sizes
        }
        finally
        {
            _applyingSplitRatios = false;
        }
    }

    // =========================================================================
    // Designer Event Handlers & Custom GDI+ Painting
    // =========================================================================

    private void HeaderPanel_Paint(object? sender, PaintEventArgs e)
    {
        if (sender is not Panel panel) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var linePen = new Pen(Theme.BorderSubtle, 1f);
        g.DrawLine(linePen, 0, panel.Height - 1, panel.Width, panel.Height - 1);

        // Draw sleek RoboPath Emblem
        var iconRect = new Rectangle(14, 11, 36, 36);
        using var iconPath = Theme.CreateRoundedRect(iconRect, 9);
        using var iconBrush = new LinearGradientBrush(iconRect, Theme.AccentCyan, Theme.AccentBlue, LinearGradientMode.ForwardDiagonal);
        g.FillPath(iconBrush, iconPath);

        using var botPen = new Pen(Color.White, 2f);
        g.DrawRectangle(botPen, 23, 21, 18, 15);
        g.DrawLine(botPen, 32, 16, 32, 21);
        using var eyeBrush = new SolidBrush(Color.White);
        g.FillEllipse(eyeBrush, 27, 26, 3, 3);
        g.FillEllipse(eyeBrush, 34, 26, 3, 3);
    }

    private static void PaintBottomBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control ctrl) return;
        using var pen = new Pen(Theme.BorderSubtle);
        e.Graphics.DrawLine(pen, 0, ctrl.Height - 1, ctrl.Width, ctrl.Height - 1);
    }

    private static void PaintTopBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control ctrl) return;
        using var pen = new Pen(Theme.BorderSubtle);
        e.Graphics.DrawLine(pen, 0, 0, ctrl.Width, 0);
    }

    private static void PaintCardBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control card) return;
        using var pen = new Pen(Theme.BorderSubtle, 1f);
        e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
    }

    private void BtnDocs_Click(object? sender, EventArgs e)
    {
        using var dlg = new GrammarReferenceForm();
        dlg.ShowDialog(this);
    }

    private void BtnCompile_Click(object? sender, EventArgs e) => CompileOnly();
    private void BtnRun_Click(object? sender, EventArgs e) => StartRun();
    private void BtnPause_Click(object? sender, EventArgs e) => PauseRun();
    private void BtnStepTac_Click(object? sender, EventArgs e) => StepSingleTac();
    private void BtnStepAction_Click(object? sender, EventArgs e) => StepRobotAction();
    private void BtnReset_Click(object? sender, EventArgs e) => ResetExecution();
    private void CmbSpeed_SelectedIndexChanged(object? sender, EventArgs e) => UpdateSpeedInterval();
    private void BtnSave_Click(object? sender, EventArgs e) => SaveSourceFile();
    private void BtnOpen_Click(object? sender, EventArgs e) => OpenSourceFile();

    private void PipelineStrip_PhaseClicked(object? sender, int phaseIndex)
    {
        switch (phaseIndex)
        {
            case 0: SelectInspectorTab(0); break;
            case 1: SelectInspectorTab(1); break;
            case 2: SelectInspectorTab(2); break;
            case 3: SelectInspectorTab(3); break;
        }
    }

    private void CodeEditor_CodeChanged(object? sender, EventArgs e)
    {
        _hasUnsavedChanges = true;
        MarkCompilationStale();
    }

    private void CodeEditor_CursorPositionChanged(object? sender, EventArgs e)
    {
        _lblCursorPos.Text = $"Ln {_codeEditor.CurrentLine}, Col {_codeEditor.CurrentColumn}";
    }

    private void BtnSnippetStep_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("step(1);\n");
    private void BtnSnippetTurnL_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("turn left;\n");
    private void BtnSnippetTurnR_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("turn right;\n");
    private void BtnSnippetPaint_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("paint;\n");
    private void BtnSnippetIfElse_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("if (wall_ahead) {\n    turn left;\n} else {\n    step(1);\n}\n");
    private void BtnSnippetWhile_Click(object? sender, EventArgs e) => _codeEditor.InsertSnippet("while (!on_goal) {\n    step(1);\n}\n");

    private void RobotGrid_GridMapEdited(object? sender, GridMap updatedMap)
    {
        PauseRun();
        _activeMap = updatedMap;
        MarkCompilationStale();
        ResetExecution();
        SetStatus($"Updated grid layout ({updatedMap.Walls.Count} walls). Recompile to validate static bounds.", Theme.AccentCyan);
    }

    private void BtnModeInspect_Click(object? sender, EventArgs e) => SetGridEditMode(GridEditMode.Inspect);
    private void BtnModeWall_Click(object? sender, EventArgs e) => SetGridEditMode(GridEditMode.ToggleWall);
    private void BtnModeGoal_Click(object? sender, EventArgs e) => SetGridEditMode(GridEditMode.SetGoal);
    private void BtnModeStart_Click(object? sender, EventArgs e) => SetGridEditMode(GridEditMode.SetStart);
    private void BtnClearWalls_Click(object? sender, EventArgs e) => ClearMapWalls();

    private void TabTokens_Click(object? sender, EventArgs e) => SelectInspectorTab(0);
    private void TabAst_Click(object? sender, EventArgs e) => SelectInspectorTab(1);
    private void TabSymbols_Click(object? sender, EventArgs e) => SelectInspectorTab(2);
    private void TabTac_Click(object? sender, EventArgs e) => SelectInspectorTab(3);

    // =========================================================================
    // Compilation & Execution Flow
    // =========================================================================

    private void MarkCompilationStale()
    {
        PauseRun();
        _isDirty = true;
        _compilation = null;
        _optimizedTac = null;
        _interpreter = null;

        _codeEditor.SetErrorLines(Array.Empty<int>());
        _codeEditor.SetActiveExecutionLine(-1);

        _gridTac.Rows.Clear();
        _tabTac.Text = "TAC (0)";
        UpdateTacOptBar(null);
        _gridTokens.Rows.Clear();
        _tokensBanner.Visible = false;
        _tabTokens.Text = "Tokens (0)";
        PopulateAstTree(null);
        _gridSymbols.Rows.Clear();
        PopulateLiveWatch(null);
        _tabSymbols.Text = "Symbols";
        _gridDiagnostics.Rows.Clear();
        _lblDiagSummary.Text = "Modified (not compiled)";
        _lblDiagSummary.ForeColor = Theme.WarningAmber;

        _pipelineStrip.SetStates(
            PhaseState.Pending, "edited",
            PhaseState.Pending, "pending",
            PhaseState.Pending, "pending",
            PhaseState.Pending, "pending",
            PhaseState.Pending, "pending");

        SetStatus("Source modified — click Compile (F5) or Run (F6) to recompile.", Theme.WarningAmber);
        UpdateActionButtons();
    }

    private (IReadOnlyList<TacInstruction> Instructions, IReadOnlySet<string>? TempNames) GetActiveTac()
    {
        if (_compilation is null || !_compilation.IsSuccess)
            return (Array.Empty<TacInstruction>(), null);

        if (_optimizeTacEnabled)
        {
            _optimizedTac ??= TacOptimizer.Optimize(_compilation.TacInstructions);
            return (_optimizedTac.Instructions, _optimizedTac.TempNames);
        }

        return (_compilation.TacInstructions, null);
    }

    private void ToggleTacOptimization()
    {
        PauseRun();
        _optimizeTacEnabled = !_optimizeTacEnabled;
        _btnToggleOptTac.Text = _optimizeTacEnabled ? "Optimize TAC: On" : "Optimize TAC: Off";
        _btnToggleOptTac.IsActivePill = _optimizeTacEnabled;

        if (_compilation is not null && _compilation.IsSuccess)
        {
            var (activeTac, tempNames) = GetActiveTac();
            _interpreter = new TacInterpreter(activeTac, _activeMap, tempNames);
            PopulateTacGrid(activeTac);
            UpdateTacOptBar(_compilation);
            UpdatePipelineStrip(ExecutionStatus.Ready);
            SyncArenaAndWatch(animate: false);
            _codeEditor.SetActiveExecutionLine(-1);

            if (_optimizeTacEnabled && _optimizedTac is not null)
            {
                string passInfo = _optimizedTac.AppliedPasses.Count > 0
                    ? string.Join(", ", _optimizedTac.AppliedPasses)
                    : "no further reductions";
                SetStatus(
                    $"TAC optimization ON: {_optimizedTac.OriginalCount} → {_optimizedTac.OptimizedCount} instructions ({passInfo}).",
                    Theme.AccentCyan);
            }
            else
            {
                SetStatus($"TAC optimization OFF: showing {_compilation.TacInstructions.Count} unoptimized instructions (default).", Theme.TextSecondary);
            }
        }
        else
        {
            UpdateTacOptBar(_compilation);
        }
        UpdateActionButtons();
    }

    private void UpdateTacOptBar(CompilationResult? result)
    {
        if (result is null || !result.IsSuccess)
        {
            _lblTacStats.Text = _optimizeTacEnabled ? "OPT ON — compile to compare" : "Unoptimized (default)";
            _lblTacStats.ForeColor = Theme.TextMuted;
            _toolTip.SetToolTip(_lblTacStats, null);
            return;
        }

        if (_optimizeTacEnabled)
        {
            _optimizedTac ??= TacOptimizer.Optimize(result.TacInstructions);
            int orig = _optimizedTac.OriginalCount;
            int opt = _optimizedTac.OptimizedCount;
            string pct = _optimizedTac.RemovedCount > 0 ? $" (-{_optimizedTac.ReductionPercent:0.#}%)" : " (no change)";
            _lblTacStats.Text = $"{orig} → {opt} instr{pct}";
            _lblTacStats.ForeColor = _optimizedTac.RemovedCount > 0 ? Theme.SuccessEmerald : Theme.TextSecondary;
            string passes = _optimizedTac.AppliedPasses.Count > 0
                ? "Passes applied: " + string.Join(", ", _optimizedTac.AppliedPasses)
                : "No further reductions found.";
            _toolTip.SetToolTip(_lblTacStats, passes);
        }
        else
        {
            _lblTacStats.Text = $"Unoptimized: {result.TacInstructions.Count} instr (default)";
            _lblTacStats.ForeColor = Theme.TextSecondary;
            _toolTip.SetToolTip(_lblTacStats, "Toggle on to apply constant folding, algebraic simplification, and dead-branch removal.");
        }
    }

    private void CompileOnly()
    {
        PauseRun();
        RunCompilationPipeline();
    }

    private bool RunCompilationPipeline()
    {
        _compilation = RoboPathCompiler.Compile(_codeEditor.Code, _activeMap);
        _optimizedTac = _compilation.IsSuccess && _optimizeTacEnabled
            ? TacOptimizer.Optimize(_compilation.TacInstructions)
            : null;
        _isDirty = false;

        var (activeTac, activeTemps) = GetActiveTac();

        _tokensBanner.Visible = _compilation.LexerState == PhaseState.Failed;
        PopulateTokensGrid(_compilation.Tokens);
        PopulateAstTree(_compilation.Ast);
        PopulateSymbolTable(_compilation.SymbolTable);
        PopulateTacGrid(activeTac);
        UpdateTacOptBar(_compilation);
        PopulateDiagnostics(_compilation.Diagnostics, runtimeDiags: null);

        var errorLines = _compilation.Diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error && d.Line > 0)
            .Select(d => d.Line);
        _codeEditor.SetErrorLines(errorLines);
        _codeEditor.SetActiveExecutionLine(-1);

        if (_compilation.IsSuccess)
        {
            _interpreter = new TacInterpreter(activeTac, _activeMap, activeTemps);
            UpdatePipelineStrip(ExecutionStatus.Ready);
            SyncArenaAndWatch(animate: false);
            string tacLabel = _optimizeTacEnabled && _optimizedTac is not null
                ? $"{_optimizedTac.OptimizedCount} opt TAC (from {_optimizedTac.OriginalCount})"
                : $"{activeTac.Count} TAC instructions";
            SetStatus(
                $"Compiled cleanly: {_compilation.Tokens.Count - 1} tokens, {tacLabel}.",
                Theme.SuccessEmerald);
            UpdateActionButtons();
            return true;
        }

        _interpreter = null;
        UpdatePipelineStrip(ExecutionStatus.Ready);
        _robotGrid.UpdateState(_activeMap, _activeMap.StartPosition, _activeMap.StartDirection,
            new HashSet<GridPoint>(), new List<GridPoint> { _activeMap.StartPosition }, false, false);
        UpdateTelemetryOnly(_activeMap.StartPosition, _activeMap.StartDirection, 0, 0);
        PopulateLiveWatch(null);

        // Automatically switch to the most informative tab for the failing phase
        if (_compilation.LexerState == PhaseState.Failed)
        {
            SelectInspectorTab(0);
            SetStatus("Compilation stopped in Phase 1 (Lexical Analysis).", Theme.ErrorCoral);
        }
        else if (_compilation.ParserState == PhaseState.Failed)
        {
            SelectInspectorTab(1);
            SetStatus("Compilation stopped in Phase 2 (Syntax Analysis).", Theme.ErrorCoral);
        }
        else if (_compilation.SemanticState == PhaseState.Failed)
        {
            SelectInspectorTab(2);
            SetStatus("Compilation stopped in Phase 3 (Semantic Analysis).", Theme.ErrorCoral);
        }

        UpdateActionButtons();
        return false;
    }

    private void StartRun()
    {
        if (_isDirty || _compilation is null || !_compilation.IsSuccess || _interpreter is null)
        {
            if (!RunCompilationPipeline()) return;
        }

        if (_interpreter!.IsFinished)
        {
            _interpreter.Reset();
            SyncArenaAndWatch(animate: false);
        }

        if (string.Equals(_cmbSpeed.SelectedItem?.ToString(), "Instant", StringComparison.Ordinal))
        {
            _runTimer.Stop();
            _interpreter.RunToCompletion();
            OnExecutionProgressed(animate: false);
            return;
        }

        SelectInspectorTab(3); // Show TAC trace live while running
        _runTimer.Start();
        SetStatus("Running TAC interpreter step-by-step...", Theme.AccentCyan);
        UpdateActionButtons();
    }

    private void PauseRun()
    {
        if (_runTimer.Enabled)
        {
            _runTimer.Stop();
            SetStatus("Execution paused.", Theme.WarningAmber);
            UpdateActionButtons();
        }
    }

    private void StepSingleTac()
    {
        PauseRun();
        if (_isDirty || _compilation is null || !_compilation.IsSuccess || _interpreter is null)
        {
            if (!RunCompilationPipeline()) return;
        }

        if (_interpreter!.IsFinished)
        {
            _interpreter.Reset();
        }

        SelectInspectorTab(3);
        _interpreter.StepInstruction();
        OnExecutionProgressed(animate: true);
    }

    private void StepRobotAction()
    {
        PauseRun();
        if (_isDirty || _compilation is null || !_compilation.IsSuccess || _interpreter is null)
        {
            if (!RunCompilationPipeline()) return;
        }

        if (_interpreter!.IsFinished)
        {
            _interpreter.Reset();
        }

        SelectInspectorTab(3);
        _interpreter.StepUntilRobotAction();
        OnExecutionProgressed(animate: true);
    }

    private void ResetExecution()
    {
        PauseRun();
        if (_interpreter is not null && !_isDirty)
        {
            _interpreter.Reset();
            _codeEditor.SetActiveExecutionLine(-1);
            PopulateDiagnostics(_compilation?.Diagnostics, null);
            UpdatePipelineStrip(_interpreter.Status);
            SyncArenaAndWatch(animate: false);
            SetStatus("Execution state reset to start position.", Theme.TextSecondary);
        }
        else
        {
            _codeEditor.SetActiveExecutionLine(-1);
            _robotGrid.UpdateState(_activeMap, _activeMap.StartPosition, _activeMap.StartDirection,
                new HashSet<GridPoint>(), new List<GridPoint> { _activeMap.StartPosition }, false, false);
            UpdateTelemetryOnly(_activeMap.StartPosition, _activeMap.StartDirection, 0, 0);
        }
        UpdateActionButtons();
    }

    private void RunTimer_Tick(object? sender, EventArgs e)
    {
        if (_interpreter is null || _interpreter.IsFinished)
        {
            _runTimer.Stop();
            UpdateActionButtons();
            return;
        }

        _interpreter.StepVisualFrame();
        OnExecutionProgressed(animate: true);

        if (_interpreter.IsFinished)
        {
            _runTimer.Stop();
            UpdateActionButtons();
        }
    }

    private void OnExecutionProgressed(bool animate)
    {
        if (_interpreter is null || _compilation is null) return;

        SyncArenaAndWatch(animate);
        UpdatePipelineStrip(_interpreter.Status);

        var (activeTac, _) = GetActiveTac();
        int pc = _interpreter.ProgramCounter;
        if (pc >= 0 && pc < activeTac.Count && !_interpreter.IsFinished)
        {
            int srcLine = activeTac[pc].SourceLine;
            _codeEditor.SetActiveExecutionLine(srcLine);
            HighlightActiveTacRow(pc);
        }
        else
        {
            _codeEditor.SetActiveExecutionLine(-1);
            HighlightActiveTacRow(Math.Min(pc, activeTac.Count - 1));
        }

        if (_interpreter.Diagnostics.Count > 0)
        {
            PopulateDiagnostics(_compilation.Diagnostics, _interpreter.Diagnostics);
            var lastDiag = _interpreter.Diagnostics[^1];
            Color color = lastDiag.Severity == DiagnosticSeverity.Error
                ? Theme.ErrorCoral
                : Theme.SuccessEmerald;
            SetStatus(lastDiag.Message, color);
        }

        UpdateActionButtons();
    }

    private void SyncArenaAndWatch(bool animate)
    {
        if (_interpreter is null) return;

        bool crashed = _interpreter.Status == ExecutionStatus.RuntimeError;
        _robotGrid.UpdateState(
            _interpreter.Grid,
            _interpreter.RobotPosition,
            _interpreter.RobotDirection,
            _interpreter.PaintedCells,
            _interpreter.Trail,
            crashed,
            animate);

        UpdateTelemetryOnly(
            _interpreter.RobotPosition,
            _interpreter.RobotDirection,
            _interpreter.ExecutionSteps,
            _interpreter.PaintedCells.Count);

        PopulateLiveWatch(_interpreter);

        if (_compilation is not null)
        {
            HighlightActiveTacRow(_interpreter.ProgramCounter);
        }
    }

    private void UpdateTelemetryOnly(GridPoint pos, Direction dir, int steps, int painted)
    {
        _lblTelemetryPos.Text = $"POS: {pos}";
        _lblTelemetryDir.Text = $"DIR: {dir}";
        _lblTelemetrySteps.Text = $"TAC: {steps}/{TacInterpreter.MaxExecutionSteps}";
        _lblTelemetrySteps.ForeColor = steps >= 900 ? Theme.WarningAmber : Theme.TextPrimary;
        _lblTelemetryPainted.Text = $"PAINT: {painted}";

        bool ahead = EvalSensorPreview(pos, dir);
        bool left = EvalSensorPreview(pos, dir.TurnLeft());
        bool right = EvalSensorPreview(pos, dir.TurnRight());
        bool goal = pos == _activeMap.GoalPosition;

        _lblSensorAhead.Text = $"ahead: {(ahead ? "WALL" : "clear")}";
        _lblSensorAhead.ForeColor = ahead ? Theme.ErrorCoral : Theme.SuccessEmerald;

        _lblSensorGoal.Text = $"goal: {(goal ? "YES" : "no")}";
        _lblSensorGoal.ForeColor = goal ? Theme.SuccessEmerald : Theme.TextSecondary;

        _lblSensorLeft.Text = $"left: {(left ? "WALL" : "open")}";
        _lblSensorLeft.ForeColor = left ? Theme.WarningAmber : Theme.TextSecondary;

        _lblSensorRight.Text = $"right: {(right ? "WALL" : "open")}";
        _lblSensorRight.ForeColor = right ? Theme.WarningAmber : Theme.TextSecondary;
    }

    private bool EvalSensorPreview(GridPoint pos, Direction dir)
    {
        var (dx, dy) = dir.ToDelta();
        return _activeMap.IsWallOrBoundary(new GridPoint(pos.X + dx, pos.Y + dy));
    }

    // =========================================================================
    // Panel Population Helpers
    // =========================================================================

    private void PopulateTokensGrid(IReadOnlyList<Token> tokens)
    {
        _gridTokens.Rows.Clear();
        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            int rowIdx = _gridTokens.Rows.Add(i + 1, $"{t.Line}:{t.Column}", t.Category.ToString(), t.Type.ToString(), t.Lexeme);
            var row = _gridTokens.Rows[rowIdx];

            row.Cells[2].Style.ForeColor = t.Category switch
            {
                TokenCategory.Keyword => Theme.SyntaxKeyword,
                TokenCategory.Sensor => Theme.SyntaxSensor,
                TokenCategory.Literal => Theme.SyntaxNumber,
                TokenCategory.Operator => Theme.AccentCyan,
                TokenCategory.Identifier => Theme.TextPrimary,
                _ => Theme.TextMuted
            };
        }
        _tabTokens.Text = $"Tokens ({Math.Max(0, tokens.Count - 1)})";
    }

    private void PopulateAstTree(ProgramNode? program)
    {
        _treeAst.BeginUpdate();
        _treeAst.Nodes.Clear();

        if (program is not null)
        {
            var root = BuildAstTreeNode(program);
            _treeAst.Nodes.Add(root);
            root.ExpandAll();
        }
        else if (_compilation?.ParserState == PhaseState.Failed)
        {
            _treeAst.Nodes.Add(new TreeNode("AST not generated — fix Phase 2 syntax error(s).")
            {
                ForeColor = Theme.ErrorCoral
            });
        }
        else
        {
            _treeAst.Nodes.Add(new TreeNode("Compile (F5) to build syntax tree.")
            {
                ForeColor = Theme.TextMuted
            });
        }

        _treeAst.EndUpdate();
    }

    private TreeNode BuildAstTreeNode(AstNode node)
    {
        var tn = new TreeNode($"{node.NodeLabel}  [Ln {node.Line}]")
        {
            ForeColor = node switch
            {
                ProgramNode => Theme.AccentCyan,
                IfNode or WhileNode => Theme.SyntaxKeyword,
                StepNode or TurnNode or PaintNode => Theme.AccentCyan,
                VarDeclNode or AssignmentNode => Theme.SyntaxNumber,
                SensorExprNode => Theme.SyntaxSensor,
                _ => Theme.TextPrimary
            }
        };

        switch (node)
        {
            case ProgramNode p:
                foreach (var s in p.Statements) tn.Nodes.Add(BuildAstTreeNode(s));
                break;
            case BlockNode b:
                foreach (var s in b.Statements) tn.Nodes.Add(BuildAstTreeNode(s));
                break;
            case VarDeclNode v when v.Initializer is not null:
                tn.Nodes.Add(BuildAstTreeNode(v.Initializer));
                break;
            case AssignmentNode a:
                tn.Nodes.Add(BuildAstTreeNode(a.Value));
                break;
            case StepNode st:
                foreach (var arg in st.Arguments) tn.Nodes.Add(BuildAstTreeNode(arg));
                break;
            case TurnNode tu when tu.InvalidArgument is not null:
                tn.Nodes.Add(BuildAstTreeNode(tu.InvalidArgument));
                break;
            case PaintNode pa:
                foreach (var arg in pa.Arguments) tn.Nodes.Add(BuildAstTreeNode(arg));
                break;
            case IfNode iff:
                var condTn = new TreeNode("Condition") { ForeColor = Theme.TextSecondary };
                condTn.Nodes.Add(BuildAstTreeNode(iff.Condition));
                tn.Nodes.Add(condTn);

                var thenTn = new TreeNode("Then") { ForeColor = Theme.TextSecondary };
                thenTn.Nodes.Add(BuildAstTreeNode(iff.ThenBranch));
                tn.Nodes.Add(thenTn);

                if (iff.ElseBranch is not null)
                {
                    var elseTn = new TreeNode("Else") { ForeColor = Theme.TextSecondary };
                    elseTn.Nodes.Add(BuildAstTreeNode(iff.ElseBranch));
                    tn.Nodes.Add(elseTn);
                }
                break;
            case WhileNode wh:
                var wCond = new TreeNode("Condition") { ForeColor = Theme.TextSecondary };
                wCond.Nodes.Add(BuildAstTreeNode(wh.Condition));
                tn.Nodes.Add(wCond);

                var wBody = new TreeNode("Body") { ForeColor = Theme.TextSecondary };
                wBody.Nodes.Add(BuildAstTreeNode(wh.Body));
                tn.Nodes.Add(wBody);
                break;
            case BinaryExprNode bin:
                tn.Nodes.Add(BuildAstTreeNode(bin.Left));
                tn.Nodes.Add(BuildAstTreeNode(bin.Right));
                break;
            case UnaryExprNode un:
                tn.Nodes.Add(BuildAstTreeNode(un.Operand));
                break;
        }

        return tn;
    }

    private void PopulateSymbolTable(SymbolTable? table)
    {
        _gridSymbols.Rows.Clear();
        if (table is null)
        {
            _tabSymbols.Text = "Symbols";
            return;
        }

        foreach (var sym in table.AllSymbols)
        {
            _gridSymbols.Rows.Add(
                sym.Name,
                sym.Type.ToString().ToLowerInvariant(),
                sym.ScopeName,
                sym.DeclaredLine,
                sym.IsInitialized ? "Yes" : "No",
                sym.ConstantValue?.ToString() ?? "dynamic");
        }
        _tabSymbols.Text = $"Symbols ({table.AllSymbols.Count})";
    }

    private void PopulateLiveWatch(TacInterpreter? vm)
    {
        _gridWatch.Rows.Clear();
        if (vm is null || (vm.Variables.Count == 0 && vm.Temporaries.Count == 0))
        {
            _lblWatchEmpty.Visible = true;
            return;
        }

        _lblWatchEmpty.Visible = false;

        foreach (var kv in vm.Variables.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            int idx = _gridWatch.Rows.Add(kv.Key, "int var", kv.Value);
            _gridWatch.Rows[idx].Cells[0].Style.ForeColor = Theme.AccentCyan;
        }

        foreach (var kv in vm.Temporaries.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            int idx = _gridWatch.Rows.Add(kv.Key, "temp", kv.Value);
            _gridWatch.Rows[idx].Cells[0].Style.ForeColor = Theme.SyntaxNumber;
        }
    }

    private void PopulateTacGrid(IReadOnlyList<TacInstruction> instructions)
    {
        _gridTac.Rows.Clear();
        foreach (var inst in instructions)
        {
            int idx = _gridTac.Rows.Add(
                $"{inst.Index:D2}",
                inst.FormatText(),
                inst.SourceLine > 0 ? inst.SourceLine.ToString() : "-");

            var cell = _gridTac.Rows[idx].Cells[1];
            cell.Style.ForeColor = inst.OpCode switch
            {
                TacOpCode.Label => Theme.SyntaxKeyword,
                TacOpCode.Goto or TacOpCode.IfFalse => Theme.WarningAmber,
                TacOpCode.Step or TacOpCode.Turn or TacOpCode.Paint => Theme.AccentCyan,
                TacOpCode.Sensor => Theme.SyntaxSensor,
                TacOpCode.Halt => Theme.SuccessEmerald,
                _ => Theme.TextPrimary
            };
        }
        _tabTac.Text = $"TAC ({instructions.Count})";
    }

    private void HighlightActiveTacRow(int pc)
    {
        _gridTac.ClearSelection();
        if (pc >= 0 && pc < _gridTac.Rows.Count)
        {
            _gridTac.Rows[pc].Selected = true;
            if (_gridTac.IsHandleCreated && _gridTac.Visible &&
                _gridTac.DisplayedRowCount(false) > 0 && !_gridTac.Rows[pc].Displayed)
            {
                _gridTac.FirstDisplayedScrollingRowIndex = Math.Clamp(pc - 3, 0, _gridTac.Rows.Count - 1);
            }
        }
    }

    private void PopulateDiagnostics(
        IReadOnlyList<CompilerDiagnostic>? compileDiags,
        IReadOnlyList<CompilerDiagnostic>? runtimeDiags)
    {
        _gridDiagnostics.Rows.Clear();

        var combined = new List<CompilerDiagnostic>();
        if (compileDiags is not null) combined.AddRange(compileDiags);
        if (runtimeDiags is not null) combined.AddRange(runtimeDiags);

        int errorCount = 0;
        int warnCount = 0;

        foreach (var d in combined)
        {
            if (d.Severity == DiagnosticSeverity.Error) errorCount++;
            else if (d.Severity == DiagnosticSeverity.Warning) warnCount++;

            string phaseLabel = d.Phase switch
            {
                DiagnosticPhase.IntermediateCode => "TAC Gen",
                _ => d.Phase.ToString()
            };

            int idx = _gridDiagnostics.Rows.Add(
                d.Severity.ToString().ToUpperInvariant(),
                phaseLabel,
                d.Location,
                d.Message);

            var row = _gridDiagnostics.Rows[idx];
            row.Tag = d;
            row.Cells[0].Style.ForeColor = d.Severity switch
            {
                DiagnosticSeverity.Error => Theme.ErrorCoral,
                DiagnosticSeverity.Warning => Theme.WarningAmber,
                DiagnosticSeverity.Success => Theme.SuccessEmerald,
                _ => Theme.AccentCyan
            };
        }

        _lblDiagSummary.Text = $"{errorCount} error(s), {warnCount} warning(s)";
        _lblDiagSummary.ForeColor = errorCount > 0
            ? Theme.ErrorCoral
            : warnCount > 0
                ? Theme.WarningAmber
                : Theme.SuccessEmerald;
    }

    private void UpdatePipelineStrip(ExecutionStatus execStatus)
    {
        if (_compilation is null)
        {
            _pipelineStrip.SetStates(
                PhaseState.Pending, "idle",
                PhaseState.Pending, "idle",
                PhaseState.Pending, "idle",
                PhaseState.Pending, "idle",
                PhaseState.Pending, "idle");
            return;
        }

        string lexBadge = _compilation.LexerState == PhaseState.Passed
            ? $"{Math.Max(0, _compilation.Tokens.Count - 1)} tok"
            : $"{_compilation.Diagnostics.Count(d => d.Phase == DiagnosticPhase.Lexical && d.Severity == DiagnosticSeverity.Error)} err";

        string parseBadge = _compilation.ParserState switch
        {
            PhaseState.Passed => $"{_compilation.Ast?.Statements.Count ?? 0} stmt",
            PhaseState.Failed => $"{_compilation.Diagnostics.Count(d => d.Phase == DiagnosticPhase.Syntax && d.Severity == DiagnosticSeverity.Error)} err",
            _ => "skip"
        };

        string semBadge = _compilation.SemanticState switch
        {
            PhaseState.Passed => $"{_compilation.SymbolTable?.AllSymbols.Count ?? 0} sym",
            PhaseState.Failed => $"{_compilation.Diagnostics.Count(d => d.Phase == DiagnosticPhase.Semantic && d.Severity == DiagnosticSeverity.Error)} err",
            _ => "skip"
        };

        var (activeTac, _) = GetActiveTac();
        string tacBadge = _compilation.TacState switch
        {
            PhaseState.Passed => _optimizeTacEnabled ? $"{activeTac.Count} opt" : $"{activeTac.Count} tac",
            _ => "skip"
        };

        var (execPhaseState, execBadge) = !_compilation.IsSuccess
            ? (PhaseState.Skipped, "blocked")
            : execStatus switch
            {
                ExecutionStatus.Ready => (PhaseState.Pending, "ready"),
                ExecutionStatus.Running => (PhaseState.Pending, $"{_interpreter?.ExecutionSteps ?? 0} steps"),
                ExecutionStatus.Completed => (PhaseState.Passed, $"{_interpreter?.ExecutionSteps ?? 0} steps"),
                ExecutionStatus.RuntimeError => (PhaseState.Failed, "runtime err"),
                ExecutionStatus.SafetyLimitReached => (PhaseState.Failed, "1000 cap"),
                _ => (PhaseState.Pending, "ready")
            };

        _pipelineStrip.SetStates(
            _compilation.LexerState, lexBadge,
            _compilation.ParserState, parseBadge,
            _compilation.SemanticState, semBadge,
            _compilation.TacState, tacBadge,
            execPhaseState, execBadge,
            isExecuting: execStatus == ExecutionStatus.Running);
    }

    // =========================================================================
    // Event Handlers & Helpers
    // =========================================================================

    private void GridDiagnostics_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _gridDiagnostics.Rows.Count) return;
        if (_gridDiagnostics.Rows[e.RowIndex].Tag is CompilerDiagnostic diag && diag.Line > 0)
        {
            _codeEditor.NavigateToLine(diag.Line, diag.Column);
        }
    }

    private void CmbSamples_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressSampleLoad || _cmbSamples.SelectedIndex < 0) return;
        if (!ConfirmDiscardUnsavedChanges())
        {
            _suppressSampleLoad = true;
            _cmbSamples.SelectedIndex = _currentSampleIndex;
            _suppressSampleLoad = false;
            return;
        }
        LoadSampleProgram(_cmbSamples.SelectedIndex, autoCompile: true);
    }

    private void LoadSampleProgram(int index, bool autoCompile)
    {
        PauseRun();
        _currentSampleIndex = index;
        var sample = SamplePrograms.All[index];
        _activeMap = sample.CreateMap();

        _suppressMapLoad = true;
        _cmbMapPreset.SelectedItem = _activeMap.Name;
        if (_cmbMapPreset.SelectedIndex < 0) _cmbMapPreset.SelectedIndex = 0;
        _suppressMapLoad = false;

        _codeEditor.Code = sample.SourceCode;
        _hasUnsavedChanges = false;
        _isDirty = true;

        if (autoCompile)
        {
            RunCompilationPipeline();
            SetStatus($"Loaded \"{sample.Title}\" — {sample.Description}", Theme.AccentCyan);
        }
    }

    private void CmbMapPreset_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_suppressMapLoad) return;
        PauseRun();

        _activeMap = _cmbMapPreset.SelectedItem?.ToString() switch
        {
            "Corridor Challenge" => GridMap.CreateCorridorMaze(),
            "Obstacle L-Maze" => GridMap.CreateLMaze(),
            "Spiral Target" => GridMap.CreateSpiralArena(),
            _ => GridMap.CreateDefault()
        };

        _isDirty = true;
        RunCompilationPipeline();
        SetStatus($"Loaded arena preset: {_activeMap.Name}.", Theme.AccentCyan);
    }

    private void SetGridEditMode(GridEditMode mode)
    {
        _robotGrid.EditMode = mode;
        _btnModeInspect.IsActivePill = mode == GridEditMode.Inspect;
        _btnModeWall.IsActivePill = mode == GridEditMode.ToggleWall;
        _btnModeGoal.IsActivePill = mode == GridEditMode.SetGoal;
        _btnModeStart.IsActivePill = mode == GridEditMode.SetStart;

        string hint = mode switch
        {
            GridEditMode.ToggleWall => "Click grid cells to place or remove walls.",
            GridEditMode.SetGoal => "Click any free grid cell to relocate the Goal target.",
            GridEditMode.SetStart => "Click any free grid cell to relocate the Robot Start position.",
            _ => "Grid inspect mode active."
        };
        SetStatus(hint, Theme.AccentCyan);
    }

    private void ClearMapWalls()
    {
        PauseRun();
        _activeMap.Walls.Clear();
        MarkCompilationStale();
        ResetExecution();
        SetStatus("Cleared all walls from the 10×10 grid. Recompile (F5) to validate.", Theme.AccentCyan);
    }

    private void UpdateSpeedInterval()
    {
        _runTimer.Interval = _cmbSpeed.SelectedItem?.ToString() switch
        {
            "0.5x" => 380,
            "1x" => 180,
            "2x" => 85,
            "4x" => 32,
            _ => 10
        };
    }

    private void SelectInspectorTab(int index)
    {
        _tabTokens.IsActivePill = index == 0;
        _tabAst.IsActivePill = index == 1;
        _tabSymbols.IsActivePill = index == 2;
        _tabTac.IsActivePill = index == 3;

        _tokensContainer.Visible = index == 0;
        _treeAst.Visible = index == 1;
        _symbolsContainer.Visible = index == 2;
        _tacContainer.Visible = index == 3;
    }

    private void SaveMazeJson()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "RoboPath Maze (*.json)|*.json",
            DefaultExt = "json",
            FileName = "custom_maze.json",
            Title = "Save Custom 10×10 Maze"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(sfd.FileName, _activeMap.ToJson());
            SetStatus($"Saved custom maze to {Path.GetFileName(sfd.FileName)}.", Theme.SuccessEmerald);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(this, $"Could not save maze:\n{ex.Message}", "Maze Save Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Failed to save custom maze.", Theme.ErrorCoral);
        }
    }

    private void LoadMazeJson()
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "RoboPath Maze (*.json)|*.json|All Files (*.*)|*.*",
            Title = "Load Custom 10×10 Maze"
        };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var loaded = GridMap.FromJson(File.ReadAllText(ofd.FileName));
            PauseRun();
            _activeMap = loaded;
            _suppressMapLoad = true;
            _cmbMapPreset.SelectedItem = loaded.Name;
            _suppressMapLoad = false;
            _isDirty = true;
            RunCompilationPipeline();
            SetStatus($"Loaded maze \"{loaded.Name}\" ({loaded.Walls.Count} walls).", Theme.SuccessEmerald);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(this, $"Could not load maze:\n{ex.Message}", "Maze Load Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Failed to load custom maze.", Theme.ErrorCoral);
        }
    }

    private void ExportArtifact(string kind)
    {
        if (_compilation is null)
        {
            SetStatus("Compile the program first (F5) before exporting pipeline artifacts.", Theme.WarningAmber);
            return;
        }

        var (activeTac, _) = GetActiveTac();
        string tacLabel = _optimizeTacEnabled ? "Optimized Three-Address Code (TAC)" : "Three-Address Code (TAC)";

        var (defaultName, filter, content) = kind switch
        {
            "tokens_csv" => ("robopath_tokens.csv", "CSV File (*.csv)|*.csv", ArtifactExporter.ExportTokensCsv(_compilation.Tokens)),
            "tokens_txt" => ("robopath_tokens.txt", "Text File (*.txt)|*.txt", ArtifactExporter.ExportTokensText(_compilation.Tokens)),
            "ast_txt" => ("robopath_ast.txt", "Text File (*.txt)|*.txt", ArtifactExporter.ExportAstText(_compilation.Ast)),
            "symbols_csv" => ("robopath_symbols.csv", "CSV File (*.csv)|*.csv", ArtifactExporter.ExportSymbolsCsv(_compilation.SymbolTable)),
            "symbols_txt" => ("robopath_symbols.txt", "Text File (*.txt)|*.txt", ArtifactExporter.ExportSymbolsText(_compilation.SymbolTable)),
            "tac_csv" => ("robopath_tac.csv", "CSV File (*.csv)|*.csv", ArtifactExporter.ExportTacCsv(activeTac)),
            "tac_txt" => ("robopath_tac.txt", "Text File (*.txt)|*.txt", ArtifactExporter.ExportTacText(activeTac, tacLabel)),
            _ => ("robopath_pipeline_report.txt", "Text File (*.txt)|*.txt", ArtifactExporter.ExportFullReportText(_compilation, activeTac, tacLabel))
        };

        using var sfd = new SaveFileDialog
        {
            Filter = filter,
            FileName = defaultName,
            Title = "Export Compiler Artifact"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(sfd.FileName, content);
            SetStatus($"Exported {Path.GetFileName(sfd.FileName)}.", Theme.SuccessEmerald);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(this, $"Could not export artifact:\n{ex.Message}", "Export Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetStatus("Failed to export artifact.", Theme.ErrorCoral);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _mazeMenu.Dispose();
        _exportMenu.Dispose();
        _toolTip.Dispose();
        _appIcon?.Dispose();
        _appIcon = null;
        base.OnFormClosed(e);
    }

    private void UpdateActionButtons()
    {
        bool running = _runTimer.Enabled;
        _btnPause.Enabled = running;
        _btnRun.Enabled = !running;
        _btnStepTac.Enabled = !running;
        _btnStepAction.Enabled = !running;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!ConfirmDiscardUnsavedChanges())
        {
            e.Cancel = true;
            return;
        }
        base.OnFormClosing(e);
    }

    private bool ConfirmDiscardUnsavedChanges()
    {
        if (!_hasUnsavedChanges) return true;
        var res = MessageBox.Show(
            this,
            "You have unsaved changes in the editor. Discard them and continue?",
            "Unsaved Changes",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        return res == DialogResult.Yes;
    }

    private void OpenSourceFile()
    {
        if (!ConfirmDiscardUnsavedChanges()) return;
        using var ofd = new OpenFileDialog
        {
            Filter = "RoboPath Programs (*.robo;*.txt)|*.robo;*.txt|All Files (*.*)|*.*",
            Title = "Open RoboPath Program"
        };
        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                string content = File.ReadAllText(ofd.FileName);
                PauseRun();
                _codeEditor.Code = content;
                _hasUnsavedChanges = false;
                _isDirty = true;
                RunCompilationPipeline();
                SetStatus($"Opened {Path.GetFileName(ofd.FileName)}.", Theme.AccentCyan);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                MessageBox.Show(this, $"Could not open file:\n{ex.Message}", "Open Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus($"Failed to open {Path.GetFileName(ofd.FileName)}.", Theme.ErrorCoral);
            }
        }
    }

    private void SaveSourceFile()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "RoboPath Program (*.robo)|*.robo|Text File (*.txt)|*.txt",
            DefaultExt = "robo",
            FileName = "program.robo",
            Title = "Save RoboPath Program"
        };
        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                File.WriteAllText(sfd.FileName, _codeEditor.Code);
                _hasUnsavedChanges = false;
                SetStatus($"Saved {Path.GetFileName(sfd.FileName)}.", Theme.SuccessEmerald);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                MessageBox.Show(this, $"Could not save file:\n{ex.Message}", "Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus($"Failed to save {Path.GetFileName(sfd.FileName)}.", Theme.ErrorCoral);
            }
        }
    }

    private void SetStatus(string text, Color color)
    {
        _lblStatusText.UseMnemonic = false;
        _lblStatusText.Text = text;
        _lblStatusText.ForeColor = color;
    }

    private sealed class DarkGridView : DataGridView
    {
        public DarkGridView()
        {
            DoubleBuffered = true;
        }
    }

    /// <summary>
    /// Interactive 5-phase compiler pipeline strip showing live state and counts for each stage.
    /// </summary>
    private sealed class PipelineStripControl : Control
    {
        private readonly (string Title, string Module)[] _stages =
        {
            ("1. Lexical", "Lexer.cs"),
            ("2. Syntax", "Parser.cs"),
            ("3. Semantic", "SemanticAnalyzer.cs"),
            ("4. TAC Gen", "TacGenerator.cs"),
            ("5. Execution", "TacInterpreter.cs")
        };

        private readonly PhaseState[] _states = new PhaseState[5];
        private readonly string[] _badges = { "idle", "idle", "idle", "idle", "idle" };
        private readonly Rectangle[] _pillRects = new Rectangle[5];
        private bool _isExecuting;
        private int _hoveredIdx = -1;

        public PipelineStripControl()
        {
            Dock = DockStyle.Top;
            Height = 46;
            BackColor = Theme.BgCanvas;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
        }

        public event EventHandler<int>? PhaseClicked;

        public void SetStates(
            PhaseState s0, string b0,
            PhaseState s1, string b1,
            PhaseState s2, string b2,
            PhaseState s3, string b3,
            PhaseState s4, string b4,
            bool isExecuting = false)
        {
            _states[0] = s0; _badges[0] = b0;
            _states[1] = s1; _badges[1] = b1;
            _states[2] = s2; _badges[2] = b2;
            _states[3] = s3; _badges[3] = b3;
            _states[4] = s4; _badges[4] = b4;
            _isExecuting = isExecuting;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hit = -1;
            for (int i = 0; i < 4; i++)
            {
                if (_pillRects[i].Contains(e.Location)) { hit = i; break; }
            }
            if (hit != _hoveredIdx)
            {
                _hoveredIdx = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoveredIdx = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            for (int i = 0; i < 4; i++)
            {
                if (_pillRects[i].Contains(e.Location))
                {
                    PhaseClicked?.Invoke(this, i);
                    break;
                }
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.BgCanvas);

            const int gap = 24;
            const int padX = 10;
            int totalW = Math.Max(400, Width - padX * 2);
            int pillW = (totalW - gap * 4) / 5;
            int pillH = 34;
            int y = (Height - pillH) / 2;

            for (int i = 0; i < 5; i++)
            {
                int x = padX + i * (pillW + gap);
                var rect = new Rectangle(x, y, pillW, pillH);
                _pillRects[i] = rect;

                bool runningExec = i == 4 && _isExecuting;
                Color accent = runningExec
                    ? Theme.AccentCyan
                    : _states[i] switch
                    {
                        PhaseState.Passed => Theme.SuccessEmerald,
                        PhaseState.Failed => Theme.ErrorCoral,
                        PhaseState.Skipped => Theme.TextMuted,
                        _ => Theme.BorderStrong
                    };

                Color bg = runningExec
                    ? Color.FromArgb(18, 42, 64)
                    : _states[i] switch
                    {
                        PhaseState.Passed => Color.FromArgb(14, 38, 34),
                        PhaseState.Failed => Color.FromArgb(46, 20, 24),
                        _ => Theme.BgSurface
                    };

                Color border = _hoveredIdx == i ? Theme.AccentCyan : accent;

                using (var path = Theme.CreateRoundedRect(rect, 7))
                using (var bgBrush = new SolidBrush(bg))
                using (var pen = new Pen(border, _hoveredIdx == i ? 1.5f : 1f))
                {
                    g.FillPath(bgBrush, path);
                    g.DrawPath(pen, path);
                }

                // Status dot
                using (var dotBrush = new SolidBrush(accent))
                {
                    g.FillEllipse(dotBrush, x + 10, y + 13, 8, 8);
                }

                int badgeW = Math.Clamp(
                    TextRenderer.MeasureText(_badges[i], Theme.FontCodeSmall).Width + 8,
                    44,
                    Math.Max(44, pillW / 2 - 4));
                var titleRect = new Rectangle(x + 22, y + 2, Math.Max(20, pillW - badgeW - 28), pillH - 4);
                TextRenderer.DrawText(
                    g,
                    _stages[i].Title,
                    Theme.FontUiSmall,
                    titleRect,
                    Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                var badgeRect = new Rectangle(rect.Right - badgeW - 8, y + 2, badgeW, pillH - 4);
                TextRenderer.DrawText(
                    g,
                    _badges[i],
                    Theme.FontCodeSmall,
                    badgeRect,
                    accent,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                // Arrow connector to next pill
                if (i < 4)
                {
                    int ax1 = rect.Right + 4;
                    int ax2 = rect.Right + gap - 4;
                    int ay = Height / 2;
                    using var arrowPen = new Pen(Theme.BorderStrong, 1.5f)
                    {
                        EndCap = LineCap.ArrowAnchor
                    };
                    g.DrawLine(arrowPen, ax1, ay, ax2, ay);
                }
            }
        }
    }
}
