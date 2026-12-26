#nullable enable

namespace RoboPath.UI;

internal sealed partial class MainForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer? components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    /// <summary>
    /// Required method for Designer support - do not modify
    /// the contents of this method with the code editor.
    /// </summary>
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        _runTimer = new System.Windows.Forms.Timer(components);
        _headerPanel = new Panel();
        _headerRightPanel = new FlowLayoutPanel();
        _btnDocs = new ModernButton();
        _lblTitle = new Label();
        _lblSub = new Label();
        _toolbarPanel = new Panel();
        _toolbarLeftFlow = new FlowLayoutPanel();
        _btnCompile = new ModernButton();
        _btnRun = new ModernButton();
        _btnPause = new ModernButton();
        _btnStepTac = new ModernButton();
        _btnStepAction = new ModernButton();
        _btnReset = new ModernButton();
        _toolbarSpacer1 = new Panel();
        _lblSpeed = new Label();
        _cmbSpeed = new ComboBox();
        _toolbarSpacer2 = new Panel();
        _lblExample = new Label();
        _cmbSamples = new ComboBox();
        _toolbarRightFlow = new FlowLayoutPanel();
        _btnSave = new ModernButton();
        _btnOpen = new ModernButton();
        _pipelineStrip = new PipelineStripControl();
        _statusBar = new Panel();
        _lblStatusText = new Label();
        _lblShortcuts = new Label();
        _editorCard = new Panel();
        _codeEditor = new CodeEditorControl();
        _snippetBar = new FlowLayoutPanel();
        _lblInsert = new Label();
        _btnSnippetStep = new ModernButton();
        _btnSnippetTurnL = new ModernButton();
        _btnSnippetTurnR = new ModernButton();
        _btnSnippetPaint = new ModernButton();
        _btnSnippetIfElse = new ModernButton();
        _btnSnippetWhile = new ModernButton();
        _editorHeader = new Panel();
        _lblCursorPos = new Label();
        _lblEditorHeader = new Label();
        _arenaCard = new Panel();
        _robotGrid = new RobotGridControl();
        _telemetryPanel = new TableLayoutPanel();
        _lblTelemetryPos = new Label();
        _lblTelemetryDir = new Label();
        _lblTelemetrySteps = new Label();
        _lblTelemetryPainted = new Label();
        _lblSensorAhead = new Label();
        _lblSensorGoal = new Label();
        _lblSensorLeft = new Label();
        _lblSensorRight = new Label();
        _arenaEditRow = new FlowLayoutPanel();
        _lblGridTool = new Label();
        _btnModeInspect = new ModernButton();
        _btnModeWall = new ModernButton();
        _btnModeGoal = new ModernButton();
        _btnModeStart = new ModernButton();
        _btnClearWalls = new ModernButton();
        _arenaTopRow = new Panel();
        _mapPickerHost = new FlowLayoutPanel();
        _cmbMapPreset = new ComboBox();
        _lblArenaPicker = new Label();
        _lblArena = new Label();
        _inspectorCard = new Panel();
        _inspectorBody = new Panel();
        _gridTac = new DarkGridView();
        _colTacPc = new DataGridViewTextBoxColumn();
        _colTacInstr = new DataGridViewTextBoxColumn();
        _colTacSrcLine = new DataGridViewTextBoxColumn();
        _symbolsContainer = new Panel();
        _symbolsSplit = new SplitContainer();
        _gridSymbols = new DarkGridView();
        _colSymName = new DataGridViewTextBoxColumn();
        _colSymType = new DataGridViewTextBoxColumn();
        _colSymScope = new DataGridViewTextBoxColumn();
        _colSymLine = new DataGridViewTextBoxColumn();
        _colSymInit = new DataGridViewTextBoxColumn();
        _colSymConst = new DataGridViewTextBoxColumn();
        _lblSymbolsHeader = new Label();
        _gridWatch = new DarkGridView();
        _colWatchName = new DataGridViewTextBoxColumn();
        _colWatchKind = new DataGridViewTextBoxColumn();
        _colWatchValue = new DataGridViewTextBoxColumn();
        _lblWatchHeader = new Label();
        _treeAst = new TreeView();
        _gridTokens = new DarkGridView();
        _colTokIdx = new DataGridViewTextBoxColumn();
        _colTokLoc = new DataGridViewTextBoxColumn();
        _colTokCategory = new DataGridViewTextBoxColumn();
        _colTokType = new DataGridViewTextBoxColumn();
        _colTokLexeme = new DataGridViewTextBoxColumn();
        _inspectorTabBar = new Panel();
        _inspectorTabTable = new TableLayoutPanel();
        _tabTokens = new ModernButton();
        _tabAst = new ModernButton();
        _tabSymbols = new ModernButton();
        _tabTac = new ModernButton();
        _diagnosticsCard = new Panel();
        _gridDiagnostics = new DarkGridView();
        _colDiagSeverity = new DataGridViewTextBoxColumn();
        _colDiagPhase = new DataGridViewTextBoxColumn();
        _colDiagLocation = new DataGridViewTextBoxColumn();
        _colDiagMessage = new DataGridViewTextBoxColumn();
        _diagnosticsHeader = new Panel();
        _lblDiagSummary = new Label();
        _lblDiagnosticsHeader = new Label();
        _inspectorSplit = new SplitContainer();
        _centerRightSplit = new SplitContainer();
        _outerSplit = new SplitContainer();
        _headerPanel.SuspendLayout();
        _headerRightPanel.SuspendLayout();
        _toolbarPanel.SuspendLayout();
        _toolbarLeftFlow.SuspendLayout();
        _toolbarRightFlow.SuspendLayout();
        _statusBar.SuspendLayout();
        _editorCard.SuspendLayout();
        _snippetBar.SuspendLayout();
        _editorHeader.SuspendLayout();
        _arenaCard.SuspendLayout();
        _telemetryPanel.SuspendLayout();
        _arenaEditRow.SuspendLayout();
        _arenaTopRow.SuspendLayout();
        _mapPickerHost.SuspendLayout();
        _inspectorCard.SuspendLayout();
        _inspectorBody.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_gridTac).BeginInit();
        _symbolsContainer.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_symbolsSplit).BeginInit();
        _symbolsSplit.Panel1.SuspendLayout();
        _symbolsSplit.Panel2.SuspendLayout();
        _symbolsSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_gridSymbols).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridWatch).BeginInit();
        ((System.ComponentModel.ISupportInitialize)_gridTokens).BeginInit();
        _inspectorTabBar.SuspendLayout();
        _inspectorTabTable.SuspendLayout();
        _diagnosticsCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_gridDiagnostics).BeginInit();
        _diagnosticsHeader.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_inspectorSplit).BeginInit();
        _inspectorSplit.Panel1.SuspendLayout();
        _inspectorSplit.Panel2.SuspendLayout();
        _inspectorSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_centerRightSplit).BeginInit();
        _centerRightSplit.Panel1.SuspendLayout();
        _centerRightSplit.Panel2.SuspendLayout();
        _centerRightSplit.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)_outerSplit).BeginInit();
        _outerSplit.Panel1.SuspendLayout();
        _outerSplit.Panel2.SuspendLayout();
        _outerSplit.SuspendLayout();
        SuspendLayout();
        // 
        // _runTimer
        // 
        _runTimer.Interval = 180;
        _runTimer.Tick += RunTimer_Tick;
        // 
        // _headerPanel
        // 
        _headerPanel.BackColor = Color.FromArgb(22, 30, 46);
        _headerPanel.Controls.Add(_headerRightPanel);
        _headerPanel.Controls.Add(_lblTitle);
        _headerPanel.Controls.Add(_lblSub);
        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Location = new Point(0, 0);
        _headerPanel.Name = "_headerPanel";
        _headerPanel.Size = new Size(1422, 58);
        _headerPanel.TabIndex = 4;
        // 
        // _headerRightPanel
        // 
        _headerRightPanel.AutoSize = true;
        _headerRightPanel.BackColor = Color.Transparent;
        _headerRightPanel.Controls.Add(_btnDocs);
        _headerRightPanel.Dock = DockStyle.Right;
        _headerRightPanel.FlowDirection = FlowDirection.RightToLeft;
        _headerRightPanel.Location = new Point(680, 0);
        _headerRightPanel.Name = "_headerRightPanel";
        _headerRightPanel.Padding = new Padding(0, 14, 14, 0);
        _headerRightPanel.Size = new Size(742, 58);
        _headerRightPanel.TabIndex = 0;
        _headerRightPanel.WrapContents = false;
        // 
        // _btnDocs
        // 
        _btnDocs.BackColor = Color.Transparent;
        _btnDocs.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnDocs.ForeColor = Color.FromArgb(243, 244, 246);
        _btnDocs.Location = new Point(600, 14);
        _btnDocs.Margin = new Padding(12, 0, 0, 0);
        _btnDocs.Name = "_btnDocs";
        _btnDocs.Size = new Size(128, 30);
        _btnDocs.TabIndex = 0;
        _btnDocs.Text = "Grammar & Docs";
        _btnDocs.Click += BtnDocs_Click;
        // 
        // _lblTitle
        // 
        _lblTitle.AutoSize = true;
        _lblTitle.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        _lblTitle.ForeColor = Color.FromArgb(243, 244, 246);
        _lblTitle.Location = new Point(60, 8);
        _lblTitle.Name = "_lblTitle";
        _lblTitle.Size = new Size(118, 31);
        _lblTitle.TabIndex = 1;
        _lblTitle.Text = "RoboPath";
        // 
        // _lblSub
        // 
        _lblSub.AutoSize = true;
        _lblSub.Font = new Font("Segoe UI", 8.5F);
        _lblSub.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSub.Location = new Point(61, 33);
        _lblSub.Name = "_lblSub";
        _lblSub.Size = new Size(391, 20);
        _lblSub.TabIndex = 2;
        _lblSub.Text = "Mini Compiler for Robot Movement Language (.NET / C#)";
        // 
        // _toolbarPanel
        // 
        _toolbarPanel.BackColor = Color.FromArgb(17, 24, 39);
        _toolbarPanel.Controls.Add(_toolbarLeftFlow);
        _toolbarPanel.Controls.Add(_toolbarRightFlow);
        _toolbarPanel.Dock = DockStyle.Top;
        _toolbarPanel.Location = new Point(0, 58);
        _toolbarPanel.Name = "_toolbarPanel";
        _toolbarPanel.Padding = new Padding(10, 6, 10, 6);
        _toolbarPanel.Size = new Size(1422, 46);
        _toolbarPanel.TabIndex = 3;
        // 
        // _toolbarLeftFlow
        // 
        _toolbarLeftFlow.BackColor = Color.Transparent;
        _toolbarLeftFlow.Controls.Add(_btnCompile);
        _toolbarLeftFlow.Controls.Add(_btnRun);
        _toolbarLeftFlow.Controls.Add(_btnPause);
        _toolbarLeftFlow.Controls.Add(_btnStepTac);
        _toolbarLeftFlow.Controls.Add(_btnStepAction);
        _toolbarLeftFlow.Controls.Add(_btnReset);
        _toolbarLeftFlow.Controls.Add(_toolbarSpacer1);
        _toolbarLeftFlow.Controls.Add(_lblSpeed);
        _toolbarLeftFlow.Controls.Add(_cmbSpeed);
        _toolbarLeftFlow.Controls.Add(_toolbarSpacer2);
        _toolbarLeftFlow.Controls.Add(_lblExample);
        _toolbarLeftFlow.Controls.Add(_cmbSamples);
        _toolbarLeftFlow.Dock = DockStyle.Fill;
        _toolbarLeftFlow.Location = new Point(10, 6);
        _toolbarLeftFlow.Name = "_toolbarLeftFlow";
        _toolbarLeftFlow.Padding = new Padding(0, 1, 0, 0);
        _toolbarLeftFlow.Size = new Size(1254, 34);
        _toolbarLeftFlow.TabIndex = 0;
        _toolbarLeftFlow.WrapContents = false;
        // 
        // _btnCompile
        // 
        _btnCompile.BackColor = Color.Transparent;
        _btnCompile.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnCompile.ForeColor = Color.FromArgb(243, 244, 246);
        _btnCompile.Location = new Point(0, 1);
        _btnCompile.Margin = new Padding(0, 0, 6, 0);
        _btnCompile.Name = "_btnCompile";
        _btnCompile.Size = new Size(84, 30);
        _btnCompile.TabIndex = 0;
        _btnCompile.Text = "Compile";
        _btnCompile.Click += BtnCompile_Click;
        // 
        // _btnRun
        // 
        _btnRun.BackColor = Color.Transparent;
        _btnRun.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnRun.ForeColor = Color.FromArgb(243, 244, 246);
        _btnRun.Location = new Point(90, 1);
        _btnRun.Margin = new Padding(0, 0, 6, 0);
        _btnRun.Name = "_btnRun";
        _btnRun.Size = new Size(68, 30);
        _btnRun.TabIndex = 1;
        _btnRun.Text = "Run";
        _btnRun.Click += BtnRun_Click;
        // 
        // _btnPause
        // 
        _btnPause.BackColor = Color.Transparent;
        _btnPause.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnPause.ForeColor = Color.FromArgb(243, 244, 246);
        _btnPause.Location = new Point(164, 1);
        _btnPause.Margin = new Padding(0, 0, 6, 0);
        _btnPause.Name = "_btnPause";
        _btnPause.Size = new Size(68, 30);
        _btnPause.TabIndex = 2;
        _btnPause.Text = "Pause";
        _btnPause.Click += BtnPause_Click;
        // 
        // _btnStepTac
        // 
        _btnStepTac.BackColor = Color.Transparent;
        _btnStepTac.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnStepTac.ForeColor = Color.FromArgb(243, 244, 246);
        _btnStepTac.Location = new Point(238, 1);
        _btnStepTac.Margin = new Padding(0, 0, 6, 0);
        _btnStepTac.Name = "_btnStepTac";
        _btnStepTac.Size = new Size(82, 30);
        _btnStepTac.TabIndex = 3;
        _btnStepTac.Text = "Step TAC";
        _btnStepTac.Click += BtnStepTac_Click;
        // 
        // _btnStepAction
        // 
        _btnStepAction.BackColor = Color.Transparent;
        _btnStepAction.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnStepAction.ForeColor = Color.FromArgb(243, 244, 246);
        _btnStepAction.Location = new Point(326, 1);
        _btnStepAction.Margin = new Padding(0, 0, 6, 0);
        _btnStepAction.Name = "_btnStepAction";
        _btnStepAction.Size = new Size(92, 30);
        _btnStepAction.TabIndex = 4;
        _btnStepAction.Text = "Step Action";
        _btnStepAction.Click += BtnStepAction_Click;
        // 
        // _btnReset
        // 
        _btnReset.BackColor = Color.Transparent;
        _btnReset.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnReset.ForeColor = Color.FromArgb(243, 244, 246);
        _btnReset.Location = new Point(424, 1);
        _btnReset.Margin = new Padding(0, 0, 6, 0);
        _btnReset.Name = "_btnReset";
        _btnReset.Size = new Size(68, 30);
        _btnReset.TabIndex = 5;
        _btnReset.Text = "Reset";
        _btnReset.Click += BtnReset_Click;
        // 
        // _toolbarSpacer1
        // 
        _toolbarSpacer1.BackColor = Color.Transparent;
        _toolbarSpacer1.Location = new Point(501, 4);
        _toolbarSpacer1.Name = "_toolbarSpacer1";
        _toolbarSpacer1.Size = new Size(8, 26);
        _toolbarSpacer1.TabIndex = 6;
        // 
        // _lblSpeed
        // 
        _lblSpeed.AutoSize = true;
        _lblSpeed.Font = new Font("Segoe UI", 8.5F);
        _lblSpeed.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSpeed.Location = new Point(516, 8);
        _lblSpeed.Margin = new Padding(4, 7, 2, 0);
        _lblSpeed.Name = "_lblSpeed";
        _lblSpeed.Size = new Size(54, 20);
        _lblSpeed.TabIndex = 7;
        _lblSpeed.Text = "Speed:";
        // 
        // _cmbSpeed
        // 
        _cmbSpeed.BackColor = Color.FromArgb(22, 30, 46);
        _cmbSpeed.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbSpeed.FlatStyle = FlatStyle.Flat;
        _cmbSpeed.Font = new Font("Segoe UI", 8.5F);
        _cmbSpeed.ForeColor = Color.FromArgb(243, 244, 246);
        _cmbSpeed.Items.AddRange(new object[] { "0.5x", "1x", "2x", "4x", "Instant" });
        _cmbSpeed.Location = new Point(574, 4);
        _cmbSpeed.Margin = new Padding(2, 3, 4, 0);
        _cmbSpeed.Name = "_cmbSpeed";
        _cmbSpeed.Size = new Size(92, 27);
        _cmbSpeed.TabIndex = 8;
        _cmbSpeed.SelectedIndexChanged += CmbSpeed_SelectedIndexChanged;
        // 
        // _toolbarSpacer2
        // 
        _toolbarSpacer2.BackColor = Color.Transparent;
        _toolbarSpacer2.Location = new Point(673, 4);
        _toolbarSpacer2.Name = "_toolbarSpacer2";
        _toolbarSpacer2.Size = new Size(8, 26);
        _toolbarSpacer2.TabIndex = 9;
        // 
        // _lblExample
        // 
        _lblExample.AutoSize = true;
        _lblExample.Font = new Font("Segoe UI", 8.5F);
        _lblExample.ForeColor = Color.FromArgb(156, 163, 175);
        _lblExample.Location = new Point(688, 8);
        _lblExample.Margin = new Padding(4, 7, 2, 0);
        _lblExample.Name = "_lblExample";
        _lblExample.Size = new Size(69, 20);
        _lblExample.TabIndex = 10;
        _lblExample.Text = "Example:";
        // 
        // _cmbSamples
        // 
        _cmbSamples.BackColor = Color.FromArgb(22, 30, 46);
        _cmbSamples.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbSamples.FlatStyle = FlatStyle.Flat;
        _cmbSamples.Font = new Font("Segoe UI", 8.5F);
        _cmbSamples.ForeColor = Color.FromArgb(243, 244, 246);
        _cmbSamples.Location = new Point(761, 4);
        _cmbSamples.Margin = new Padding(2, 3, 4, 0);
        _cmbSamples.Name = "_cmbSamples";
        _cmbSamples.Size = new Size(265, 27);
        _cmbSamples.TabIndex = 11;
        _cmbSamples.SelectedIndexChanged += CmbSamples_SelectedIndexChanged;
        // 
        // _toolbarRightFlow
        // 
        _toolbarRightFlow.BackColor = Color.Transparent;
        _toolbarRightFlow.Controls.Add(_btnSave);
        _toolbarRightFlow.Controls.Add(_btnOpen);
        _toolbarRightFlow.Dock = DockStyle.Right;
        _toolbarRightFlow.FlowDirection = FlowDirection.RightToLeft;
        _toolbarRightFlow.Location = new Point(1264, 6);
        _toolbarRightFlow.Name = "_toolbarRightFlow";
        _toolbarRightFlow.Padding = new Padding(0, 1, 0, 0);
        _toolbarRightFlow.Size = new Size(148, 34);
        _toolbarRightFlow.TabIndex = 1;
        _toolbarRightFlow.WrapContents = false;
        // 
        // _btnSave
        // 
        _btnSave.BackColor = Color.Transparent;
        _btnSave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnSave.ForeColor = Color.FromArgb(243, 244, 246);
        _btnSave.Location = new Point(78, 1);
        _btnSave.Margin = new Padding(0, 0, 6, 0);
        _btnSave.Name = "_btnSave";
        _btnSave.Size = new Size(64, 30);
        _btnSave.TabIndex = 0;
        _btnSave.Text = "Save";
        _btnSave.Click += BtnSave_Click;
        // 
        // _btnOpen
        // 
        _btnOpen.BackColor = Color.Transparent;
        _btnOpen.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _btnOpen.ForeColor = Color.FromArgb(243, 244, 246);
        _btnOpen.Location = new Point(8, 1);
        _btnOpen.Margin = new Padding(0, 0, 6, 0);
        _btnOpen.Name = "_btnOpen";
        _btnOpen.Size = new Size(64, 30);
        _btnOpen.TabIndex = 1;
        _btnOpen.Text = "Open";
        _btnOpen.Click += BtnOpen_Click;
        // 
        // _pipelineStrip
        // 
        _pipelineStrip.BackColor = Color.FromArgb(11, 15, 25);
        _pipelineStrip.Dock = DockStyle.Top;
        _pipelineStrip.Location = new Point(0, 104);
        _pipelineStrip.Name = "_pipelineStrip";
        _pipelineStrip.Size = new Size(1422, 46);
        _pipelineStrip.TabIndex = 2;
        _pipelineStrip.PhaseClicked += PipelineStrip_PhaseClicked;
        // 
        // _statusBar
        // 
        _statusBar.BackColor = Color.FromArgb(22, 30, 46);
        _statusBar.Controls.Add(_lblStatusText);
        _statusBar.Controls.Add(_lblShortcuts);
        _statusBar.Dock = DockStyle.Bottom;
        _statusBar.Location = new Point(0, 807);
        _statusBar.Name = "_statusBar";
        _statusBar.Size = new Size(1422, 26);
        _statusBar.TabIndex = 1;
        // 
        // _lblStatusText
        // 
        _lblStatusText.Dock = DockStyle.Left;
        _lblStatusText.Font = new Font("Segoe UI", 8.5F);
        _lblStatusText.ForeColor = Color.FromArgb(156, 163, 175);
        _lblStatusText.Location = new Point(0, 0);
        _lblStatusText.Name = "_lblStatusText";
        _lblStatusText.Padding = new Padding(12, 0, 0, 0);
        _lblStatusText.Size = new Size(680, 26);
        _lblStatusText.TabIndex = 0;
        _lblStatusText.Text = "Ready.";
        _lblStatusText.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblShortcuts
        // 
        _lblShortcuts.Dock = DockStyle.Right;
        _lblShortcuts.Font = new Font("Segoe UI", 8.5F);
        _lblShortcuts.ForeColor = Color.FromArgb(107, 114, 128);
        _lblShortcuts.Location = new Point(1002, 0);
        _lblShortcuts.Name = "_lblShortcuts";
        _lblShortcuts.Padding = new Padding(0, 0, 12, 0);
        _lblShortcuts.Size = new Size(420, 26);
        _lblShortcuts.TabIndex = 1;
        _lblShortcuts.Text = "F5 Compile  |  F6 Run  |  F10 Step TAC  |  F11 Step Action";
        _lblShortcuts.TextAlign = ContentAlignment.MiddleRight;
        // 
        // _editorCard
        // 
        _editorCard.BackColor = Color.FromArgb(17, 24, 39);
        _editorCard.Controls.Add(_codeEditor);
        _editorCard.Controls.Add(_snippetBar);
        _editorCard.Controls.Add(_editorHeader);
        _editorCard.Dock = DockStyle.Fill;
        _editorCard.Location = new Point(0, 0);
        _editorCard.Name = "_editorCard";
        _editorCard.Padding = new Padding(1);
        _editorCard.Size = new Size(474, 657);
        _editorCard.TabIndex = 0;
        // 
        // _codeEditor
        // 
        _codeEditor.BackColor = Color.FromArgb(13, 18, 30);
        _codeEditor.Dock = DockStyle.Fill;
        _codeEditor.Location = new Point(1, 35);
        _codeEditor.Name = "_codeEditor";
        _codeEditor.Size = new Size(472, 587);
        _codeEditor.TabIndex = 0;
        _codeEditor.CodeChanged += CodeEditor_CodeChanged;
        _codeEditor.CursorPositionChanged += CodeEditor_CursorPositionChanged;
        // 
        // _snippetBar
        // 
        _snippetBar.BackColor = Color.FromArgb(22, 30, 46);
        _snippetBar.Controls.Add(_lblInsert);
        _snippetBar.Controls.Add(_btnSnippetStep);
        _snippetBar.Controls.Add(_btnSnippetTurnL);
        _snippetBar.Controls.Add(_btnSnippetTurnR);
        _snippetBar.Controls.Add(_btnSnippetPaint);
        _snippetBar.Controls.Add(_btnSnippetIfElse);
        _snippetBar.Controls.Add(_btnSnippetWhile);
        _snippetBar.Dock = DockStyle.Bottom;
        _snippetBar.Location = new Point(1, 622);
        _snippetBar.Name = "_snippetBar";
        _snippetBar.Padding = new Padding(8, 4, 8, 4);
        _snippetBar.Size = new Size(472, 34);
        _snippetBar.TabIndex = 1;
        _snippetBar.WrapContents = false;
        // 
        // _lblInsert
        // 
        _lblInsert.AutoSize = true;
        _lblInsert.Font = new Font("Segoe UI", 8.5F);
        _lblInsert.ForeColor = Color.FromArgb(107, 114, 128);
        _lblInsert.Location = new Point(8, 9);
        _lblInsert.Margin = new Padding(0, 5, 2, 0);
        _lblInsert.Name = "_lblInsert";
        _lblInsert.Size = new Size(19, 20);
        _lblInsert.TabIndex = 0;
        _lblInsert.Text = "+";
        // 
        // _btnSnippetStep
        // 
        _btnSnippetStep.BackColor = Color.Transparent;
        _btnSnippetStep.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetStep.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetStep.Location = new Point(32, 4);
        _btnSnippetStep.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetStep.Name = "_btnSnippetStep";
        _btnSnippetStep.Size = new Size(44, 24);
        _btnSnippetStep.TabIndex = 1;
        _btnSnippetStep.Text = "step";
        _btnSnippetStep.Click += BtnSnippetStep_Click;
        // 
        // _btnSnippetTurnL
        // 
        _btnSnippetTurnL.BackColor = Color.Transparent;
        _btnSnippetTurnL.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetTurnL.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetTurnL.Location = new Point(79, 4);
        _btnSnippetTurnL.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetTurnL.Name = "_btnSnippetTurnL";
        _btnSnippetTurnL.Size = new Size(56, 24);
        _btnSnippetTurnL.TabIndex = 2;
        _btnSnippetTurnL.Text = "turn L";
        _btnSnippetTurnL.Click += BtnSnippetTurnL_Click;
        // 
        // _btnSnippetTurnR
        // 
        _btnSnippetTurnR.BackColor = Color.Transparent;
        _btnSnippetTurnR.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetTurnR.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetTurnR.Location = new Point(138, 4);
        _btnSnippetTurnR.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetTurnR.Name = "_btnSnippetTurnR";
        _btnSnippetTurnR.Size = new Size(56, 24);
        _btnSnippetTurnR.TabIndex = 3;
        _btnSnippetTurnR.Text = "turn R";
        _btnSnippetTurnR.Click += BtnSnippetTurnR_Click;
        // 
        // _btnSnippetPaint
        // 
        _btnSnippetPaint.BackColor = Color.Transparent;
        _btnSnippetPaint.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetPaint.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetPaint.Location = new Point(197, 4);
        _btnSnippetPaint.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetPaint.Name = "_btnSnippetPaint";
        _btnSnippetPaint.Size = new Size(48, 24);
        _btnSnippetPaint.TabIndex = 4;
        _btnSnippetPaint.Text = "paint";
        _btnSnippetPaint.Click += BtnSnippetPaint_Click;
        // 
        // _btnSnippetIfElse
        // 
        _btnSnippetIfElse.BackColor = Color.Transparent;
        _btnSnippetIfElse.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetIfElse.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetIfElse.Location = new Point(248, 4);
        _btnSnippetIfElse.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetIfElse.Name = "_btnSnippetIfElse";
        _btnSnippetIfElse.Size = new Size(64, 24);
        _btnSnippetIfElse.TabIndex = 5;
        _btnSnippetIfElse.Text = "if/else";
        _btnSnippetIfElse.Click += BtnSnippetIfElse_Click;
        // 
        // _btnSnippetWhile
        // 
        _btnSnippetWhile.BackColor = Color.Transparent;
        _btnSnippetWhile.Font = new Font("Cascadia Code", 9.25F);
        _btnSnippetWhile.ForeColor = Color.FromArgb(56, 189, 248);
        _btnSnippetWhile.Location = new Point(315, 4);
        _btnSnippetWhile.Margin = new Padding(3, 0, 0, 0);
        _btnSnippetWhile.Name = "_btnSnippetWhile";
        _btnSnippetWhile.Size = new Size(48, 24);
        _btnSnippetWhile.TabIndex = 6;
        _btnSnippetWhile.Text = "while";
        _btnSnippetWhile.Click += BtnSnippetWhile_Click;
        // 
        // _editorHeader
        // 
        _editorHeader.BackColor = Color.FromArgb(22, 30, 46);
        _editorHeader.Controls.Add(_lblCursorPos);
        _editorHeader.Controls.Add(_lblEditorHeader);
        _editorHeader.Dock = DockStyle.Top;
        _editorHeader.Location = new Point(1, 1);
        _editorHeader.Name = "_editorHeader";
        _editorHeader.Size = new Size(472, 34);
        _editorHeader.TabIndex = 2;
        // 
        // _lblCursorPos
        // 
        _lblCursorPos.Dock = DockStyle.Right;
        _lblCursorPos.Font = new Font("Cascadia Code", 9.25F);
        _lblCursorPos.ForeColor = Color.FromArgb(156, 163, 175);
        _lblCursorPos.Location = new Point(362, 0);
        _lblCursorPos.Name = "_lblCursorPos";
        _lblCursorPos.Padding = new Padding(0, 0, 10, 0);
        _lblCursorPos.Size = new Size(110, 34);
        _lblCursorPos.TabIndex = 0;
        _lblCursorPos.Text = "Ln 1, Col 1";
        _lblCursorPos.TextAlign = ContentAlignment.MiddleRight;
        // 
        // _lblEditorHeader
        // 
        _lblEditorHeader.AutoSize = true;
        _lblEditorHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblEditorHeader.ForeColor = Color.FromArgb(56, 189, 248);
        _lblEditorHeader.Location = new Point(10, 8);
        _lblEditorHeader.Name = "_lblEditorHeader";
        _lblEditorHeader.Size = new Size(223, 21);
        _lblEditorHeader.TabIndex = 1;
        _lblEditorHeader.Text = "SOURCE EDITOR (RoboPath)";
        _lblEditorHeader.UseMnemonic = false;
        // 
        // _arenaCard
        // 
        _arenaCard.BackColor = Color.FromArgb(17, 24, 39);
        _arenaCard.Controls.Add(_robotGrid);
        _arenaCard.Controls.Add(_telemetryPanel);
        _arenaCard.Controls.Add(_arenaEditRow);
        _arenaCard.Controls.Add(_arenaTopRow);
        _arenaCard.Dock = DockStyle.Fill;
        _arenaCard.Location = new Point(0, 0);
        _arenaCard.Name = "_arenaCard";
        _arenaCard.Padding = new Padding(1);
        _arenaCard.Size = new Size(314, 657);
        _arenaCard.TabIndex = 0;
        // 
        // _robotGrid
        // 
        _robotGrid.BackColor = Color.FromArgb(17, 24, 39);
        _robotGrid.Dock = DockStyle.Fill;
        _robotGrid.Location = new Point(1, 67);
        _robotGrid.Name = "_robotGrid";
        _robotGrid.Size = new Size(312, 531);
        _robotGrid.TabIndex = 0;
        _robotGrid.GridMapEdited += RobotGrid_GridMapEdited;
        // 
        // _telemetryPanel
        // 
        _telemetryPanel.BackColor = Color.FromArgb(22, 30, 46);
        _telemetryPanel.ColumnCount = 4;
        _telemetryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _telemetryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _telemetryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _telemetryPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _telemetryPanel.Controls.Add(_lblTelemetryPos, 0, 0);
        _telemetryPanel.Controls.Add(_lblTelemetryDir, 1, 0);
        _telemetryPanel.Controls.Add(_lblTelemetrySteps, 2, 0);
        _telemetryPanel.Controls.Add(_lblTelemetryPainted, 3, 0);
        _telemetryPanel.Controls.Add(_lblSensorAhead, 0, 1);
        _telemetryPanel.Controls.Add(_lblSensorGoal, 1, 1);
        _telemetryPanel.Controls.Add(_lblSensorLeft, 2, 1);
        _telemetryPanel.Controls.Add(_lblSensorRight, 3, 1);
        _telemetryPanel.Dock = DockStyle.Bottom;
        _telemetryPanel.Location = new Point(1, 598);
        _telemetryPanel.Name = "_telemetryPanel";
        _telemetryPanel.Padding = new Padding(10, 5, 10, 5);
        _telemetryPanel.RowCount = 2;
        _telemetryPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _telemetryPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _telemetryPanel.Size = new Size(312, 58);
        _telemetryPanel.TabIndex = 1;
        // 
        // _lblTelemetryPos
        // 
        _lblTelemetryPos.AutoEllipsis = true;
        _lblTelemetryPos.Dock = DockStyle.Fill;
        _lblTelemetryPos.Font = new Font("Cascadia Code", 9.25F);
        _lblTelemetryPos.ForeColor = Color.FromArgb(56, 189, 248);
        _lblTelemetryPos.Location = new Point(13, 5);
        _lblTelemetryPos.Name = "_lblTelemetryPos";
        _lblTelemetryPos.Size = new Size(67, 24);
        _lblTelemetryPos.TabIndex = 0;
        _lblTelemetryPos.Text = "POS: (0, 0)";
        _lblTelemetryPos.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblTelemetryDir
        // 
        _lblTelemetryDir.AutoEllipsis = true;
        _lblTelemetryDir.Dock = DockStyle.Fill;
        _lblTelemetryDir.Font = new Font("Cascadia Code", 9.25F);
        _lblTelemetryDir.ForeColor = Color.FromArgb(243, 244, 246);
        _lblTelemetryDir.Location = new Point(86, 5);
        _lblTelemetryDir.Name = "_lblTelemetryDir";
        _lblTelemetryDir.Size = new Size(67, 24);
        _lblTelemetryDir.TabIndex = 1;
        _lblTelemetryDir.Text = "DIR: East (Right)";
        _lblTelemetryDir.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblTelemetrySteps
        // 
        _lblTelemetrySteps.AutoEllipsis = true;
        _lblTelemetrySteps.Dock = DockStyle.Fill;
        _lblTelemetrySteps.Font = new Font("Cascadia Code", 9.25F);
        _lblTelemetrySteps.ForeColor = Color.FromArgb(243, 244, 246);
        _lblTelemetrySteps.Location = new Point(159, 5);
        _lblTelemetrySteps.Name = "_lblTelemetrySteps";
        _lblTelemetrySteps.Size = new Size(67, 24);
        _lblTelemetrySteps.TabIndex = 2;
        _lblTelemetrySteps.Text = "TAC STEPS: 0 / 1000";
        _lblTelemetrySteps.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblTelemetryPainted
        // 
        _lblTelemetryPainted.AutoEllipsis = true;
        _lblTelemetryPainted.Dock = DockStyle.Fill;
        _lblTelemetryPainted.Font = new Font("Cascadia Code", 9.25F);
        _lblTelemetryPainted.ForeColor = Color.FromArgb(245, 158, 11);
        _lblTelemetryPainted.Location = new Point(232, 5);
        _lblTelemetryPainted.Name = "_lblTelemetryPainted";
        _lblTelemetryPainted.Size = new Size(67, 24);
        _lblTelemetryPainted.TabIndex = 3;
        _lblTelemetryPainted.Text = "PAINTED: 0";
        _lblTelemetryPainted.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblSensorAhead
        // 
        _lblSensorAhead.AutoEllipsis = true;
        _lblSensorAhead.Dock = DockStyle.Fill;
        _lblSensorAhead.Font = new Font("Cascadia Code", 9.25F);
        _lblSensorAhead.ForeColor = Color.FromArgb(16, 185, 129);
        _lblSensorAhead.Location = new Point(13, 29);
        _lblSensorAhead.Name = "_lblSensorAhead";
        _lblSensorAhead.Size = new Size(67, 24);
        _lblSensorAhead.TabIndex = 4;
        _lblSensorAhead.Text = "wall_ahead: false";
        _lblSensorAhead.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblSensorGoal
        // 
        _lblSensorGoal.AutoEllipsis = true;
        _lblSensorGoal.Dock = DockStyle.Fill;
        _lblSensorGoal.Font = new Font("Cascadia Code", 9.25F);
        _lblSensorGoal.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSensorGoal.Location = new Point(86, 29);
        _lblSensorGoal.Name = "_lblSensorGoal";
        _lblSensorGoal.Size = new Size(67, 24);
        _lblSensorGoal.TabIndex = 5;
        _lblSensorGoal.Text = "on_goal: false";
        _lblSensorGoal.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblSensorLeft
        // 
        _lblSensorLeft.AutoEllipsis = true;
        _lblSensorLeft.Dock = DockStyle.Fill;
        _lblSensorLeft.Font = new Font("Cascadia Code", 9.25F);
        _lblSensorLeft.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSensorLeft.Location = new Point(159, 29);
        _lblSensorLeft.Name = "_lblSensorLeft";
        _lblSensorLeft.Size = new Size(67, 24);
        _lblSensorLeft.TabIndex = 6;
        _lblSensorLeft.Text = "wall_left: false";
        _lblSensorLeft.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _lblSensorRight
        // 
        _lblSensorRight.AutoEllipsis = true;
        _lblSensorRight.Dock = DockStyle.Fill;
        _lblSensorRight.Font = new Font("Cascadia Code", 9.25F);
        _lblSensorRight.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSensorRight.Location = new Point(232, 29);
        _lblSensorRight.Name = "_lblSensorRight";
        _lblSensorRight.Size = new Size(67, 24);
        _lblSensorRight.TabIndex = 7;
        _lblSensorRight.Text = "wall_right: false";
        _lblSensorRight.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _arenaEditRow
        // 
        _arenaEditRow.BackColor = Color.FromArgb(22, 30, 46);
        _arenaEditRow.Controls.Add(_lblGridTool);
        _arenaEditRow.Controls.Add(_btnModeInspect);
        _arenaEditRow.Controls.Add(_btnModeWall);
        _arenaEditRow.Controls.Add(_btnModeGoal);
        _arenaEditRow.Controls.Add(_btnModeStart);
        _arenaEditRow.Controls.Add(_btnClearWalls);
        _arenaEditRow.Dock = DockStyle.Top;
        _arenaEditRow.Location = new Point(1, 35);
        _arenaEditRow.Name = "_arenaEditRow";
        _arenaEditRow.Padding = new Padding(10, 2, 10, 4);
        _arenaEditRow.Size = new Size(312, 32);
        _arenaEditRow.TabIndex = 2;
        _arenaEditRow.WrapContents = false;
        // 
        // _lblGridTool
        // 
        _lblGridTool.AutoSize = true;
        _lblGridTool.Font = new Font("Segoe UI", 8.5F);
        _lblGridTool.ForeColor = Color.FromArgb(107, 114, 128);
        _lblGridTool.Location = new Point(10, 7);
        _lblGridTool.Margin = new Padding(0, 5, 4, 0);
        _lblGridTool.Name = "_lblGridTool";
        _lblGridTool.Size = new Size(73, 20);
        _lblGridTool.TabIndex = 0;
        _lblGridTool.Text = "Grid Tool:";
        // 
        // _btnModeInspect
        // 
        _btnModeInspect.BackColor = Color.Transparent;
        _btnModeInspect.Font = new Font("Segoe UI", 8.5F);
        _btnModeInspect.ForeColor = Color.FromArgb(243, 244, 246);
        _btnModeInspect.Location = new Point(91, 2);
        _btnModeInspect.Margin = new Padding(4, 0, 0, 0);
        _btnModeInspect.Name = "_btnModeInspect";
        _btnModeInspect.Size = new Size(52, 26);
        _btnModeInspect.TabIndex = 1;
        _btnModeInspect.Text = "Inspect";
        _btnModeInspect.Click += BtnModeInspect_Click;
        // 
        // _btnModeWall
        // 
        _btnModeWall.BackColor = Color.Transparent;
        _btnModeWall.Font = new Font("Segoe UI", 8.5F);
        _btnModeWall.ForeColor = Color.FromArgb(243, 244, 246);
        _btnModeWall.Location = new Point(147, 2);
        _btnModeWall.Margin = new Padding(4, 0, 0, 0);
        _btnModeWall.Name = "_btnModeWall";
        _btnModeWall.Size = new Size(52, 26);
        _btnModeWall.TabIndex = 2;
        _btnModeWall.Text = "Wall";
        _btnModeWall.Click += BtnModeWall_Click;
        // 
        // _btnModeGoal
        // 
        _btnModeGoal.BackColor = Color.Transparent;
        _btnModeGoal.Font = new Font("Segoe UI", 8.5F);
        _btnModeGoal.ForeColor = Color.FromArgb(243, 244, 246);
        _btnModeGoal.Location = new Point(203, 2);
        _btnModeGoal.Margin = new Padding(4, 0, 0, 0);
        _btnModeGoal.Name = "_btnModeGoal";
        _btnModeGoal.Size = new Size(52, 26);
        _btnModeGoal.TabIndex = 3;
        _btnModeGoal.Text = "Goal";
        _btnModeGoal.Click += BtnModeGoal_Click;
        // 
        // _btnModeStart
        // 
        _btnModeStart.BackColor = Color.Transparent;
        _btnModeStart.Font = new Font("Segoe UI", 8.5F);
        _btnModeStart.ForeColor = Color.FromArgb(243, 244, 246);
        _btnModeStart.Location = new Point(259, 2);
        _btnModeStart.Margin = new Padding(4, 0, 0, 0);
        _btnModeStart.Name = "_btnModeStart";
        _btnModeStart.Size = new Size(52, 26);
        _btnModeStart.TabIndex = 4;
        _btnModeStart.Text = "Start";
        _btnModeStart.Click += BtnModeStart_Click;
        // 
        // _btnClearWalls
        // 
        _btnClearWalls.BackColor = Color.Transparent;
        _btnClearWalls.Font = new Font("Segoe UI", 8.5F);
        _btnClearWalls.ForeColor = Color.FromArgb(243, 244, 246);
        _btnClearWalls.Location = new Point(315, 2);
        _btnClearWalls.Margin = new Padding(4, 0, 0, 0);
        _btnClearWalls.Name = "_btnClearWalls";
        _btnClearWalls.Size = new Size(52, 26);
        _btnClearWalls.TabIndex = 5;
        _btnClearWalls.Text = "Clear";
        _btnClearWalls.Click += BtnClearWalls_Click;
        // 
        // _arenaTopRow
        // 
        _arenaTopRow.BackColor = Color.FromArgb(22, 30, 46);
        _arenaTopRow.Controls.Add(_mapPickerHost);
        _arenaTopRow.Controls.Add(_lblArena);
        _arenaTopRow.Dock = DockStyle.Top;
        _arenaTopRow.Location = new Point(1, 1);
        _arenaTopRow.Name = "_arenaTopRow";
        _arenaTopRow.Padding = new Padding(10, 4, 10, 0);
        _arenaTopRow.Size = new Size(312, 34);
        _arenaTopRow.TabIndex = 3;
        // 
        // _mapPickerHost
        // 
        _mapPickerHost.AutoSize = true;
        _mapPickerHost.BackColor = Color.Transparent;
        _mapPickerHost.Controls.Add(_cmbMapPreset);
        _mapPickerHost.Controls.Add(_lblArenaPicker);
        _mapPickerHost.Dock = DockStyle.Right;
        _mapPickerHost.FlowDirection = FlowDirection.RightToLeft;
        _mapPickerHost.Location = new Point(86, 4);
        _mapPickerHost.Name = "_mapPickerHost";
        _mapPickerHost.Padding = new Padding(0, 2, 0, 0);
        _mapPickerHost.Size = new Size(216, 30);
        _mapPickerHost.TabIndex = 0;
        _mapPickerHost.WrapContents = false;
        // 
        // _cmbMapPreset
        // 
        _cmbMapPreset.BackColor = Color.FromArgb(22, 30, 46);
        _cmbMapPreset.DropDownStyle = ComboBoxStyle.DropDownList;
        _cmbMapPreset.FlatStyle = FlatStyle.Flat;
        _cmbMapPreset.Font = new Font("Segoe UI", 8.5F);
        _cmbMapPreset.ForeColor = Color.FromArgb(243, 244, 246);
        _cmbMapPreset.Items.AddRange(new object[] { "Open Arena", "Corridor Challenge", "Obstacle L-Maze", "Spiral Target" });
        _cmbMapPreset.Location = new Point(57, 5);
        _cmbMapPreset.Margin = new Padding(2, 3, 4, 0);
        _cmbMapPreset.Name = "_cmbMapPreset";
        _cmbMapPreset.Size = new Size(155, 27);
        _cmbMapPreset.TabIndex = 0;
        _cmbMapPreset.SelectedIndexChanged += CmbMapPreset_SelectedIndexChanged;
        // 
        // _lblArenaPicker
        // 
        _lblArenaPicker.AutoSize = true;
        _lblArenaPicker.Font = new Font("Segoe UI", 8.5F);
        _lblArenaPicker.ForeColor = Color.FromArgb(156, 163, 175);
        _lblArenaPicker.Location = new Point(0, 7);
        _lblArenaPicker.Margin = new Padding(0, 5, 4, 0);
        _lblArenaPicker.Name = "_lblArenaPicker";
        _lblArenaPicker.Size = new Size(51, 20);
        _lblArenaPicker.TabIndex = 1;
        _lblArenaPicker.Text = "Arena:";
        // 
        // _lblArena
        // 
        _lblArena.AutoSize = true;
        _lblArena.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblArena.ForeColor = Color.FromArgb(56, 189, 248);
        _lblArena.Location = new Point(10, 8);
        _lblArena.Name = "_lblArena";
        _lblArena.Size = new Size(171, 21);
        _lblArena.TabIndex = 1;
        _lblArena.Text = "10×10 ROBOT ARENA";
        // 
        // _inspectorCard
        // 
        _inspectorCard.BackColor = Color.FromArgb(17, 24, 39);
        _inspectorCard.Controls.Add(_inspectorBody);
        _inspectorCard.Controls.Add(_inspectorTabBar);
        _inspectorCard.Dock = DockStyle.Fill;
        _inspectorCard.Location = new Point(0, 0);
        _inspectorCard.Name = "_inspectorCard";
        _inspectorCard.Padding = new Padding(1);
        _inspectorCard.Size = new Size(622, 328);
        _inspectorCard.TabIndex = 0;
        // 
        // _inspectorBody
        // 
        _inspectorBody.BackColor = Color.FromArgb(17, 24, 39);
        _inspectorBody.Controls.Add(_gridTac);
        _inspectorBody.Controls.Add(_symbolsContainer);
        _inspectorBody.Controls.Add(_treeAst);
        _inspectorBody.Controls.Add(_gridTokens);
        _inspectorBody.Dock = DockStyle.Fill;
        _inspectorBody.Location = new Point(1, 39);
        _inspectorBody.Name = "_inspectorBody";
        _inspectorBody.Size = new Size(620, 288);
        _inspectorBody.TabIndex = 0;
        // 
        // _gridTac
        // 
        _gridTac.AllowUserToAddRows = false;
        _gridTac.AllowUserToDeleteRows = false;
        _gridTac.AllowUserToResizeRows = false;
        _gridTac.BackgroundColor = Color.FromArgb(17, 24, 39);
        _gridTac.BorderStyle = BorderStyle.None;
        _gridTac.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _gridTac.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _gridTac.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _gridTac.ColumnHeadersHeight = 28;
        _gridTac.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _gridTac.Columns.AddRange(new DataGridViewColumn[] { _colTacPc, _colTacInstr, _colTacSrcLine });
        _gridTac.Dock = DockStyle.Fill;
        _gridTac.EnableHeadersVisualStyles = false;
        _gridTac.GridColor = Color.FromArgb(31, 41, 55);
        _gridTac.Location = new Point(0, 0);
        _gridTac.MultiSelect = false;
        _gridTac.Name = "_gridTac";
        _gridTac.ReadOnly = true;
        _gridTac.RowHeadersVisible = false;
        _gridTac.RowHeadersWidth = 51;
        _gridTac.RowTemplate.Height = 24;
        _gridTac.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridTac.Size = new Size(620, 288);
        _gridTac.TabIndex = 0;
        // 
        // _colTacPc
        // 
        _colTacPc.HeaderText = "PC";
        _colTacPc.MinimumWidth = 6;
        _colTacPc.Name = "_colTacPc";
        _colTacPc.ReadOnly = true;
        _colTacPc.Width = 42;
        // 
        // _colTacInstr
        // 
        _colTacInstr.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colTacInstr.HeaderText = "Three-Address Code Instruction";
        _colTacInstr.MinimumWidth = 6;
        _colTacInstr.Name = "_colTacInstr";
        _colTacInstr.ReadOnly = true;
        // 
        // _colTacSrcLine
        // 
        _colTacSrcLine.HeaderText = "Src Ln";
        _colTacSrcLine.MinimumWidth = 6;
        _colTacSrcLine.Name = "_colTacSrcLine";
        _colTacSrcLine.ReadOnly = true;
        _colTacSrcLine.Width = 58;
        // 
        // _symbolsContainer
        // 
        _symbolsContainer.BackColor = Color.FromArgb(17, 24, 39);
        _symbolsContainer.Controls.Add(_symbolsSplit);
        _symbolsContainer.Dock = DockStyle.Fill;
        _symbolsContainer.Location = new Point(0, 0);
        _symbolsContainer.Name = "_symbolsContainer";
        _symbolsContainer.Size = new Size(620, 288);
        _symbolsContainer.TabIndex = 1;
        // 
        // _symbolsSplit
        // 
        _symbolsSplit.BackColor = Color.FromArgb(11, 15, 25);
        _symbolsSplit.Dock = DockStyle.Fill;
        _symbolsSplit.Location = new Point(0, 0);
        _symbolsSplit.Name = "_symbolsSplit";
        _symbolsSplit.Orientation = Orientation.Horizontal;
        // 
        // _symbolsSplit.Panel1
        // 
        _symbolsSplit.Panel1.Controls.Add(_gridSymbols);
        _symbolsSplit.Panel1.Controls.Add(_lblSymbolsHeader);
        // 
        // _symbolsSplit.Panel2
        // 
        _symbolsSplit.Panel2.Controls.Add(_gridWatch);
        _symbolsSplit.Panel2.Controls.Add(_lblWatchHeader);
        _symbolsSplit.Size = new Size(620, 288);
        _symbolsSplit.SplitterDistance = 144;
        _symbolsSplit.SplitterWidth = 5;
        _symbolsSplit.TabIndex = 0;
        // 
        // _gridSymbols
        // 
        _gridSymbols.AllowUserToAddRows = false;
        _gridSymbols.AllowUserToDeleteRows = false;
        _gridSymbols.AllowUserToResizeRows = false;
        _gridSymbols.BackgroundColor = Color.FromArgb(17, 24, 39);
        _gridSymbols.BorderStyle = BorderStyle.None;
        _gridSymbols.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _gridSymbols.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _gridSymbols.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _gridSymbols.ColumnHeadersHeight = 28;
        _gridSymbols.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _gridSymbols.Columns.AddRange(new DataGridViewColumn[] { _colSymName, _colSymType, _colSymScope, _colSymLine, _colSymInit, _colSymConst });
        _gridSymbols.Dock = DockStyle.Fill;
        _gridSymbols.EnableHeadersVisualStyles = false;
        _gridSymbols.GridColor = Color.FromArgb(31, 41, 55);
        _gridSymbols.Location = new Point(0, 24);
        _gridSymbols.MultiSelect = false;
        _gridSymbols.Name = "_gridSymbols";
        _gridSymbols.ReadOnly = true;
        _gridSymbols.RowHeadersVisible = false;
        _gridSymbols.RowHeadersWidth = 51;
        _gridSymbols.RowTemplate.Height = 24;
        _gridSymbols.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridSymbols.Size = new Size(620, 120);
        _gridSymbols.TabIndex = 0;
        // 
        // _colSymName
        // 
        _colSymName.HeaderText = "Symbol";
        _colSymName.MinimumWidth = 6;
        _colSymName.Name = "_colSymName";
        _colSymName.ReadOnly = true;
        _colSymName.Width = 92;
        // 
        // _colSymType
        // 
        _colSymType.HeaderText = "Type";
        _colSymType.MinimumWidth = 6;
        _colSymType.Name = "_colSymType";
        _colSymType.ReadOnly = true;
        _colSymType.Width = 52;
        // 
        // _colSymScope
        // 
        _colSymScope.HeaderText = "Scope";
        _colSymScope.MinimumWidth = 6;
        _colSymScope.Name = "_colSymScope";
        _colSymScope.ReadOnly = true;
        _colSymScope.Width = 78;
        // 
        // _colSymLine
        // 
        _colSymLine.HeaderText = "Ln";
        _colSymLine.MinimumWidth = 6;
        _colSymLine.Name = "_colSymLine";
        _colSymLine.ReadOnly = true;
        _colSymLine.Width = 38;
        // 
        // _colSymInit
        // 
        _colSymInit.HeaderText = "Init";
        _colSymInit.MinimumWidth = 6;
        _colSymInit.Name = "_colSymInit";
        _colSymInit.ReadOnly = true;
        _colSymInit.Width = 44;
        // 
        // _colSymConst
        // 
        _colSymConst.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colSymConst.HeaderText = "Const";
        _colSymConst.MinimumWidth = 6;
        _colSymConst.Name = "_colSymConst";
        _colSymConst.ReadOnly = true;
        // 
        // _lblSymbolsHeader
        // 
        _lblSymbolsHeader.BackColor = Color.FromArgb(22, 30, 46);
        _lblSymbolsHeader.Dock = DockStyle.Top;
        _lblSymbolsHeader.Font = new Font("Segoe UI", 8.5F);
        _lblSymbolsHeader.ForeColor = Color.FromArgb(156, 163, 175);
        _lblSymbolsHeader.Location = new Point(0, 0);
        _lblSymbolsHeader.Name = "_lblSymbolsHeader";
        _lblSymbolsHeader.Padding = new Padding(8, 0, 0, 0);
        _lblSymbolsHeader.Size = new Size(620, 24);
        _lblSymbolsHeader.TabIndex = 1;
        _lblSymbolsHeader.Text = "SYMBOL TABLE (Compile-Time Declarations)";
        _lblSymbolsHeader.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _gridWatch
        // 
        _gridWatch.AllowUserToAddRows = false;
        _gridWatch.AllowUserToDeleteRows = false;
        _gridWatch.AllowUserToResizeRows = false;
        _gridWatch.BackgroundColor = Color.FromArgb(17, 24, 39);
        _gridWatch.BorderStyle = BorderStyle.None;
        _gridWatch.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _gridWatch.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _gridWatch.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _gridWatch.ColumnHeadersHeight = 28;
        _gridWatch.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _gridWatch.Columns.AddRange(new DataGridViewColumn[] { _colWatchName, _colWatchKind, _colWatchValue });
        _gridWatch.Dock = DockStyle.Fill;
        _gridWatch.EnableHeadersVisualStyles = false;
        _gridWatch.GridColor = Color.FromArgb(31, 41, 55);
        _gridWatch.Location = new Point(0, 24);
        _gridWatch.MultiSelect = false;
        _gridWatch.Name = "_gridWatch";
        _gridWatch.ReadOnly = true;
        _gridWatch.RowHeadersVisible = false;
        _gridWatch.RowHeadersWidth = 51;
        _gridWatch.RowTemplate.Height = 24;
        _gridWatch.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridWatch.Size = new Size(620, 115);
        _gridWatch.TabIndex = 0;
        // 
        // _colWatchName
        // 
        _colWatchName.HeaderText = "Live Watch";
        _colWatchName.MinimumWidth = 6;
        _colWatchName.Name = "_colWatchName";
        _colWatchName.ReadOnly = true;
        _colWatchName.Width = 110;
        // 
        // _colWatchKind
        // 
        _colWatchKind.HeaderText = "Kind";
        _colWatchKind.MinimumWidth = 6;
        _colWatchKind.Name = "_colWatchKind";
        _colWatchKind.ReadOnly = true;
        _colWatchKind.Width = 86;
        // 
        // _colWatchValue
        // 
        _colWatchValue.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colWatchValue.HeaderText = "Current Value";
        _colWatchValue.MinimumWidth = 6;
        _colWatchValue.Name = "_colWatchValue";
        _colWatchValue.ReadOnly = true;
        // 
        // _lblWatchHeader
        // 
        _lblWatchHeader.BackColor = Color.FromArgb(22, 30, 46);
        _lblWatchHeader.Dock = DockStyle.Top;
        _lblWatchHeader.Font = new Font("Segoe UI", 8.5F);
        _lblWatchHeader.ForeColor = Color.FromArgb(156, 163, 175);
        _lblWatchHeader.Location = new Point(0, 0);
        _lblWatchHeader.Name = "_lblWatchHeader";
        _lblWatchHeader.Padding = new Padding(8, 0, 0, 0);
        _lblWatchHeader.Size = new Size(620, 24);
        _lblWatchHeader.TabIndex = 1;
        _lblWatchHeader.Text = "LIVE RUNTIME MEMORY (Variables & TAC Temporaries)";
        _lblWatchHeader.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _treeAst
        // 
        _treeAst.BackColor = Color.FromArgb(17, 24, 39);
        _treeAst.BorderStyle = BorderStyle.None;
        _treeAst.Dock = DockStyle.Fill;
        _treeAst.Font = new Font("Cascadia Code", 9.25F);
        _treeAst.ForeColor = Color.FromArgb(243, 244, 246);
        _treeAst.FullRowSelect = true;
        _treeAst.LineColor = Color.FromArgb(51, 65, 85);
        _treeAst.Location = new Point(0, 0);
        _treeAst.Name = "_treeAst";
        _treeAst.Size = new Size(620, 288);
        _treeAst.TabIndex = 2;
        // 
        // _gridTokens
        // 
        _gridTokens.AllowUserToAddRows = false;
        _gridTokens.AllowUserToDeleteRows = false;
        _gridTokens.AllowUserToResizeRows = false;
        _gridTokens.BackgroundColor = Color.FromArgb(17, 24, 39);
        _gridTokens.BorderStyle = BorderStyle.None;
        _gridTokens.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _gridTokens.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _gridTokens.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _gridTokens.ColumnHeadersHeight = 28;
        _gridTokens.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _gridTokens.Columns.AddRange(new DataGridViewColumn[] { _colTokIdx, _colTokLoc, _colTokCategory, _colTokType, _colTokLexeme });
        _gridTokens.Dock = DockStyle.Fill;
        _gridTokens.EnableHeadersVisualStyles = false;
        _gridTokens.GridColor = Color.FromArgb(31, 41, 55);
        _gridTokens.Location = new Point(0, 0);
        _gridTokens.MultiSelect = false;
        _gridTokens.Name = "_gridTokens";
        _gridTokens.ReadOnly = true;
        _gridTokens.RowHeadersVisible = false;
        _gridTokens.RowHeadersWidth = 51;
        _gridTokens.RowTemplate.Height = 24;
        _gridTokens.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridTokens.Size = new Size(620, 288);
        _gridTokens.TabIndex = 3;
        // 
        // _colTokIdx
        // 
        _colTokIdx.HeaderText = "#";
        _colTokIdx.MinimumWidth = 6;
        _colTokIdx.Name = "_colTokIdx";
        _colTokIdx.ReadOnly = true;
        _colTokIdx.Width = 32;
        // 
        // _colTokLoc
        // 
        _colTokLoc.HeaderText = "Ln:Col";
        _colTokLoc.MinimumWidth = 6;
        _colTokLoc.Name = "_colTokLoc";
        _colTokLoc.ReadOnly = true;
        _colTokLoc.Width = 54;
        // 
        // _colTokCategory
        // 
        _colTokCategory.HeaderText = "Category";
        _colTokCategory.MinimumWidth = 6;
        _colTokCategory.Name = "_colTokCategory";
        _colTokCategory.ReadOnly = true;
        // 
        // _colTokType
        // 
        _colTokType.HeaderText = "Token Type";
        _colTokType.MinimumWidth = 6;
        _colTokType.Name = "_colTokType";
        _colTokType.ReadOnly = true;
        _colTokType.Width = 112;
        // 
        // _colTokLexeme
        // 
        _colTokLexeme.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colTokLexeme.HeaderText = "Lexeme";
        _colTokLexeme.MinimumWidth = 6;
        _colTokLexeme.Name = "_colTokLexeme";
        _colTokLexeme.ReadOnly = true;
        // 
        // _inspectorTabBar
        // 
        _inspectorTabBar.BackColor = Color.FromArgb(22, 30, 46);
        _inspectorTabBar.Controls.Add(_inspectorTabTable);
        _inspectorTabBar.Dock = DockStyle.Top;
        _inspectorTabBar.Location = new Point(1, 1);
        _inspectorTabBar.Name = "_inspectorTabBar";
        _inspectorTabBar.Padding = new Padding(8, 5, 8, 5);
        _inspectorTabBar.Size = new Size(620, 38);
        _inspectorTabBar.TabIndex = 1;
        // 
        // _inspectorTabTable
        // 
        _inspectorTabTable.BackColor = Color.Transparent;
        _inspectorTabTable.ColumnCount = 4;
        _inspectorTabTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _inspectorTabTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _inspectorTabTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _inspectorTabTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        _inspectorTabTable.Controls.Add(_tabTokens, 0, 0);
        _inspectorTabTable.Controls.Add(_tabAst, 1, 0);
        _inspectorTabTable.Controls.Add(_tabSymbols, 2, 0);
        _inspectorTabTable.Controls.Add(_tabTac, 3, 0);
        _inspectorTabTable.Dock = DockStyle.Fill;
        _inspectorTabTable.Location = new Point(8, 5);
        _inspectorTabTable.Name = "_inspectorTabTable";
        _inspectorTabTable.RowCount = 1;
        _inspectorTabTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        _inspectorTabTable.Size = new Size(604, 28);
        _inspectorTabTable.TabIndex = 0;
        // 
        // _tabTokens
        // 
        _tabTokens.BackColor = Color.Transparent;
        _tabTokens.Dock = DockStyle.Fill;
        _tabTokens.Font = new Font("Segoe UI", 8.5F);
        _tabTokens.ForeColor = Color.FromArgb(243, 244, 246);
        _tabTokens.Location = new Point(0, 0);
        _tabTokens.Margin = new Padding(0, 0, 4, 0);
        _tabTokens.Name = "_tabTokens";
        _tabTokens.Size = new Size(147, 28);
        _tabTokens.TabIndex = 0;
        _tabTokens.Text = "Tokens";
        _tabTokens.Click += TabTokens_Click;
        // 
        // _tabAst
        // 
        _tabAst.BackColor = Color.Transparent;
        _tabAst.Dock = DockStyle.Fill;
        _tabAst.Font = new Font("Segoe UI", 8.5F);
        _tabAst.ForeColor = Color.FromArgb(243, 244, 246);
        _tabAst.Location = new Point(153, 0);
        _tabAst.Margin = new Padding(2, 0, 2, 0);
        _tabAst.Name = "_tabAst";
        _tabAst.Size = new Size(147, 28);
        _tabAst.TabIndex = 1;
        _tabAst.Text = "AST";
        _tabAst.Click += TabAst_Click;
        // 
        // _tabSymbols
        // 
        _tabSymbols.BackColor = Color.Transparent;
        _tabSymbols.Dock = DockStyle.Fill;
        _tabSymbols.Font = new Font("Segoe UI", 8.5F);
        _tabSymbols.ForeColor = Color.FromArgb(243, 244, 246);
        _tabSymbols.Location = new Point(304, 0);
        _tabSymbols.Margin = new Padding(2, 0, 2, 0);
        _tabSymbols.Name = "_tabSymbols";
        _tabSymbols.Size = new Size(147, 28);
        _tabSymbols.TabIndex = 2;
        _tabSymbols.Text = "Symbols";
        _tabSymbols.Click += TabSymbols_Click;
        // 
        // _tabTac
        // 
        _tabTac.BackColor = Color.Transparent;
        _tabTac.Dock = DockStyle.Fill;
        _tabTac.Font = new Font("Segoe UI", 8.5F);
        _tabTac.ForeColor = Color.FromArgb(243, 244, 246);
        _tabTac.Location = new Point(457, 0);
        _tabTac.Margin = new Padding(4, 0, 0, 0);
        _tabTac.Name = "_tabTac";
        _tabTac.Size = new Size(147, 28);
        _tabTac.TabIndex = 3;
        _tabTac.Text = "TAC";
        _tabTac.Click += TabTac_Click;
        // 
        // _diagnosticsCard
        // 
        _diagnosticsCard.BackColor = Color.FromArgb(17, 24, 39);
        _diagnosticsCard.Controls.Add(_gridDiagnostics);
        _diagnosticsCard.Controls.Add(_diagnosticsHeader);
        _diagnosticsCard.Dock = DockStyle.Fill;
        _diagnosticsCard.Location = new Point(0, 0);
        _diagnosticsCard.Name = "_diagnosticsCard";
        _diagnosticsCard.Padding = new Padding(1);
        _diagnosticsCard.Size = new Size(622, 323);
        _diagnosticsCard.TabIndex = 0;
        // 
        // _gridDiagnostics
        // 
        _gridDiagnostics.AllowUserToAddRows = false;
        _gridDiagnostics.AllowUserToDeleteRows = false;
        _gridDiagnostics.AllowUserToResizeRows = false;
        _gridDiagnostics.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _gridDiagnostics.BackgroundColor = Color.FromArgb(17, 24, 39);
        _gridDiagnostics.BorderStyle = BorderStyle.None;
        _gridDiagnostics.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _gridDiagnostics.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        _gridDiagnostics.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        _gridDiagnostics.ColumnHeadersHeight = 28;
        _gridDiagnostics.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _gridDiagnostics.Columns.AddRange(new DataGridViewColumn[] { _colDiagSeverity, _colDiagPhase, _colDiagLocation, _colDiagMessage });
        _gridDiagnostics.Dock = DockStyle.Fill;
        _gridDiagnostics.EnableHeadersVisualStyles = false;
        _gridDiagnostics.GridColor = Color.FromArgb(31, 41, 55);
        _gridDiagnostics.Location = new Point(1, 35);
        _gridDiagnostics.MultiSelect = false;
        _gridDiagnostics.Name = "_gridDiagnostics";
        _gridDiagnostics.ReadOnly = true;
        _gridDiagnostics.RowHeadersVisible = false;
        _gridDiagnostics.RowHeadersWidth = 51;
        _gridDiagnostics.RowTemplate.Height = 24;
        _gridDiagnostics.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _gridDiagnostics.Size = new Size(620, 287);
        _gridDiagnostics.TabIndex = 0;
        _gridDiagnostics.CellClick += GridDiagnostics_CellClick;
        // 
        // _colDiagSeverity
        // 
        _colDiagSeverity.HeaderText = "Level";
        _colDiagSeverity.MinimumWidth = 6;
        _colDiagSeverity.Name = "_colDiagSeverity";
        _colDiagSeverity.ReadOnly = true;
        _colDiagSeverity.Width = 78;
        // 
        // _colDiagPhase
        // 
        _colDiagPhase.HeaderText = "Phase";
        _colDiagPhase.MinimumWidth = 6;
        _colDiagPhase.Name = "_colDiagPhase";
        _colDiagPhase.ReadOnly = true;
        _colDiagPhase.Width = 88;
        // 
        // _colDiagLocation
        // 
        _colDiagLocation.HeaderText = "Loc";
        _colDiagLocation.MinimumWidth = 6;
        _colDiagLocation.Name = "_colDiagLocation";
        _colDiagLocation.ReadOnly = true;
        _colDiagLocation.Width = 68;
        // 
        // _colDiagMessage
        // 
        _colDiagMessage.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _colDiagMessage.HeaderText = "Message (Click row to jump)";
        _colDiagMessage.MinimumWidth = 6;
        _colDiagMessage.Name = "_colDiagMessage";
        _colDiagMessage.ReadOnly = true;
        // 
        // _diagnosticsHeader
        // 
        _diagnosticsHeader.BackColor = Color.FromArgb(22, 30, 46);
        _diagnosticsHeader.Controls.Add(_lblDiagSummary);
        _diagnosticsHeader.Controls.Add(_lblDiagnosticsHeader);
        _diagnosticsHeader.Dock = DockStyle.Top;
        _diagnosticsHeader.Location = new Point(1, 1);
        _diagnosticsHeader.Name = "_diagnosticsHeader";
        _diagnosticsHeader.Size = new Size(620, 34);
        _diagnosticsHeader.TabIndex = 1;
        // 
        // _lblDiagSummary
        // 
        _lblDiagSummary.Dock = DockStyle.Right;
        _lblDiagSummary.Font = new Font("Segoe UI", 8.5F);
        _lblDiagSummary.ForeColor = Color.FromArgb(156, 163, 175);
        _lblDiagSummary.Location = new Point(440, 0);
        _lblDiagSummary.Name = "_lblDiagSummary";
        _lblDiagSummary.Padding = new Padding(0, 0, 10, 0);
        _lblDiagSummary.Size = new Size(180, 34);
        _lblDiagSummary.TabIndex = 0;
        _lblDiagSummary.Text = "0 errors";
        _lblDiagSummary.TextAlign = ContentAlignment.MiddleRight;
        // 
        // _lblDiagnosticsHeader
        // 
        _lblDiagnosticsHeader.AutoSize = true;
        _lblDiagnosticsHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblDiagnosticsHeader.ForeColor = Color.FromArgb(56, 189, 248);
        _lblDiagnosticsHeader.Location = new Point(10, 8);
        _lblDiagnosticsHeader.Name = "_lblDiagnosticsHeader";
        _lblDiagnosticsHeader.Size = new Size(285, 21);
        _lblDiagnosticsHeader.TabIndex = 1;
        _lblDiagnosticsHeader.Text = "DIAGNOSTICS & COMPILER OUTPUT";
        _lblDiagnosticsHeader.UseMnemonic = false;
        // 
        // _inspectorSplit
        // 
        _inspectorSplit.BackColor = Color.FromArgb(11, 15, 25);
        _inspectorSplit.Dock = DockStyle.Fill;
        _inspectorSplit.Location = new Point(0, 0);
        _inspectorSplit.Name = "_inspectorSplit";
        _inspectorSplit.Orientation = Orientation.Horizontal;
        // 
        // _inspectorSplit.Panel1
        // 
        _inspectorSplit.Panel1.Controls.Add(_inspectorCard);
        // 
        // _inspectorSplit.Panel2
        // 
        _inspectorSplit.Panel2.Controls.Add(_diagnosticsCard);
        _inspectorSplit.Size = new Size(622, 657);
        _inspectorSplit.SplitterDistance = 328;
        _inspectorSplit.SplitterWidth = 6;
        _inspectorSplit.TabIndex = 0;
        // 
        // _centerRightSplit
        // 
        _centerRightSplit.BackColor = Color.FromArgb(11, 15, 25);
        _centerRightSplit.Dock = DockStyle.Fill;
        _centerRightSplit.Location = new Point(0, 0);
        _centerRightSplit.Name = "_centerRightSplit";
        // 
        // _centerRightSplit.Panel1
        // 
        _centerRightSplit.Panel1.Controls.Add(_arenaCard);
        // 
        // _centerRightSplit.Panel2
        // 
        _centerRightSplit.Panel2.Controls.Add(_inspectorSplit);
        _centerRightSplit.Size = new Size(942, 657);
        _centerRightSplit.SplitterDistance = 314;
        _centerRightSplit.SplitterWidth = 6;
        _centerRightSplit.TabIndex = 0;
        // 
        // _outerSplit
        // 
        _outerSplit.BackColor = Color.FromArgb(11, 15, 25);
        _outerSplit.Dock = DockStyle.Fill;
        _outerSplit.Location = new Point(0, 150);
        _outerSplit.Name = "_outerSplit";
        // 
        // _outerSplit.Panel1
        // 
        _outerSplit.Panel1.Controls.Add(_editorCard);
        // 
        // _outerSplit.Panel2
        // 
        _outerSplit.Panel2.Controls.Add(_centerRightSplit);
        _outerSplit.Size = new Size(1422, 657);
        _outerSplit.SplitterDistance = 474;
        _outerSplit.SplitterWidth = 6;
        _outerSplit.TabIndex = 0;
        // 
        // MainForm
        // 
        BackColor = Color.FromArgb(11, 15, 25);
        ClientSize = new Size(1422, 833);
        Controls.Add(_outerSplit);
        Controls.Add(_statusBar);
        Controls.Add(_pipelineStrip);
        Controls.Add(_toolbarPanel);
        Controls.Add(_headerPanel);
        ForeColor = Color.FromArgb(243, 244, 246);
        KeyPreview = true;
        MinimumSize = new Size(1120, 700);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "RoboPath — Mini Compiler & 10×10 Robot IDE";
        _headerPanel.ResumeLayout(false);
        _headerPanel.PerformLayout();
        _headerRightPanel.ResumeLayout(false);
        _headerRightPanel.PerformLayout();
        _toolbarPanel.ResumeLayout(false);
        _toolbarLeftFlow.ResumeLayout(false);
        _toolbarLeftFlow.PerformLayout();
        _toolbarRightFlow.ResumeLayout(false);
        _statusBar.ResumeLayout(false);
        _editorCard.ResumeLayout(false);
        _snippetBar.ResumeLayout(false);
        _snippetBar.PerformLayout();
        _editorHeader.ResumeLayout(false);
        _editorHeader.PerformLayout();
        _arenaCard.ResumeLayout(false);
        _telemetryPanel.ResumeLayout(false);
        _arenaEditRow.ResumeLayout(false);
        _arenaEditRow.PerformLayout();
        _arenaTopRow.ResumeLayout(false);
        _arenaTopRow.PerformLayout();
        _mapPickerHost.ResumeLayout(false);
        _mapPickerHost.PerformLayout();
        _inspectorCard.ResumeLayout(false);
        _inspectorBody.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_gridTac).EndInit();
        _symbolsContainer.ResumeLayout(false);
        _symbolsSplit.Panel1.ResumeLayout(false);
        _symbolsSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_symbolsSplit).EndInit();
        _symbolsSplit.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_gridSymbols).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridWatch).EndInit();
        ((System.ComponentModel.ISupportInitialize)_gridTokens).EndInit();
        _inspectorTabBar.ResumeLayout(false);
        _inspectorTabTable.ResumeLayout(false);
        _diagnosticsCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_gridDiagnostics).EndInit();
        _diagnosticsHeader.ResumeLayout(false);
        _diagnosticsHeader.PerformLayout();
        _inspectorSplit.Panel1.ResumeLayout(false);
        _inspectorSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_inspectorSplit).EndInit();
        _inspectorSplit.ResumeLayout(false);
        _centerRightSplit.Panel1.ResumeLayout(false);
        _centerRightSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_centerRightSplit).EndInit();
        _centerRightSplit.ResumeLayout(false);
        _outerSplit.Panel1.ResumeLayout(false);
        _outerSplit.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_outerSplit).EndInit();
        _outerSplit.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private System.Windows.Forms.Timer _runTimer = null!;

    private Panel _headerPanel = null!;
    private FlowLayoutPanel _headerRightPanel = null!;
    private ModernButton _btnDocs = null!;
    private Label _lblTitle = null!;
    private Label _lblSub = null!;

    private Panel _toolbarPanel = null!;
    private FlowLayoutPanel _toolbarLeftFlow = null!;
    private FlowLayoutPanel _toolbarRightFlow = null!;
    private ModernButton _btnCompile = null!;
    private ModernButton _btnRun = null!;
    private ModernButton _btnPause = null!;
    private ModernButton _btnStepTac = null!;
    private ModernButton _btnStepAction = null!;
    private ModernButton _btnReset = null!;
    private Panel _toolbarSpacer1 = null!;
    private Label _lblSpeed = null!;
    private ComboBox _cmbSpeed = null!;
    private Panel _toolbarSpacer2 = null!;
    private Label _lblExample = null!;
    private ComboBox _cmbSamples = null!;
    private ModernButton _btnSave = null!;
    private ModernButton _btnOpen = null!;

    private PipelineStripControl _pipelineStrip = null!;

    private Panel _statusBar = null!;
    private Label _lblStatusText = null!;
    private Label _lblShortcuts = null!;

    private Panel _editorCard = null!;
    private Panel _editorHeader = null!;
    private Label _lblEditorHeader = null!;
    private Label _lblCursorPos = null!;
    private CodeEditorControl _codeEditor = null!;
    private FlowLayoutPanel _snippetBar = null!;
    private Label _lblInsert = null!;
    private ModernButton _btnSnippetStep = null!;
    private ModernButton _btnSnippetTurnL = null!;
    private ModernButton _btnSnippetTurnR = null!;
    private ModernButton _btnSnippetPaint = null!;
    private ModernButton _btnSnippetIfElse = null!;
    private ModernButton _btnSnippetWhile = null!;

    private Panel _arenaCard = null!;
    private Panel _arenaTopRow = null!;
    private Label _lblArena = null!;
    private FlowLayoutPanel _mapPickerHost = null!;
    private ComboBox _cmbMapPreset = null!;
    private Label _lblArenaPicker = null!;
    private FlowLayoutPanel _arenaEditRow = null!;
    private Label _lblGridTool = null!;
    private ModernButton _btnModeInspect = null!;
    private ModernButton _btnModeWall = null!;
    private ModernButton _btnModeGoal = null!;
    private ModernButton _btnModeStart = null!;
    private ModernButton _btnClearWalls = null!;
    private RobotGridControl _robotGrid = null!;
    private TableLayoutPanel _telemetryPanel = null!;
    private Label _lblTelemetryPos = null!;
    private Label _lblTelemetryDir = null!;
    private Label _lblTelemetrySteps = null!;
    private Label _lblTelemetryPainted = null!;
    private Label _lblSensorAhead = null!;
    private Label _lblSensorGoal = null!;
    private Label _lblSensorLeft = null!;
    private Label _lblSensorRight = null!;

    private Panel _inspectorCard = null!;
    private Panel _inspectorTabBar = null!;
    private TableLayoutPanel _inspectorTabTable = null!;
    private ModernButton _tabTokens = null!;
    private ModernButton _tabAst = null!;
    private ModernButton _tabSymbols = null!;
    private ModernButton _tabTac = null!;
    private Panel _inspectorBody = null!;

    private DarkGridView _gridTokens = null!;
    private DataGridViewTextBoxColumn _colTokIdx = null!;
    private DataGridViewTextBoxColumn _colTokLoc = null!;
    private DataGridViewTextBoxColumn _colTokCategory = null!;
    private DataGridViewTextBoxColumn _colTokType = null!;
    private DataGridViewTextBoxColumn _colTokLexeme = null!;

    private TreeView _treeAst = null!;

    private Panel _symbolsContainer = null!;
    private SplitContainer _symbolsSplit = null!;
    private Label _lblSymbolsHeader = null!;
    private DarkGridView _gridSymbols = null!;
    private DataGridViewTextBoxColumn _colSymName = null!;
    private DataGridViewTextBoxColumn _colSymType = null!;
    private DataGridViewTextBoxColumn _colSymScope = null!;
    private DataGridViewTextBoxColumn _colSymLine = null!;
    private DataGridViewTextBoxColumn _colSymInit = null!;
    private DataGridViewTextBoxColumn _colSymConst = null!;
    private Label _lblWatchHeader = null!;
    private DarkGridView _gridWatch = null!;
    private DataGridViewTextBoxColumn _colWatchName = null!;
    private DataGridViewTextBoxColumn _colWatchKind = null!;
    private DataGridViewTextBoxColumn _colWatchValue = null!;

    private DarkGridView _gridTac = null!;
    private DataGridViewTextBoxColumn _colTacPc = null!;
    private DataGridViewTextBoxColumn _colTacInstr = null!;
    private DataGridViewTextBoxColumn _colTacSrcLine = null!;

    private Panel _diagnosticsCard = null!;
    private Panel _diagnosticsHeader = null!;
    private Label _lblDiagnosticsHeader = null!;
    private Label _lblDiagSummary = null!;
    private DarkGridView _gridDiagnostics = null!;
    private DataGridViewTextBoxColumn _colDiagSeverity = null!;
    private DataGridViewTextBoxColumn _colDiagPhase = null!;
    private DataGridViewTextBoxColumn _colDiagLocation = null!;
    private DataGridViewTextBoxColumn _colDiagMessage = null!;

    private SplitContainer _inspectorSplit = null!;
    private SplitContainer _centerRightSplit = null!;
    private SplitContainer _outerSplit = null!;
}
