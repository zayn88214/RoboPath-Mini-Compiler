namespace RoboPath.UI;

/// <summary>
/// Dark formatted modal reference sheet presenting the RoboPath language specification,
/// grammar rules, compiler phases, optional optimizer, and keyboard shortcuts.
/// </summary>
internal sealed class GrammarReferenceForm : Form
{
    private readonly Icon _appIcon;

    public GrammarReferenceForm()
    {
        Text = "RoboPath Language Specification & Grammar";
        Size = new Size(920, 680);
        MinimumSize = new Size(720, 540);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.BgCanvas;
        ForeColor = Theme.TextPrimary;
        _appIcon = Theme.CreateAppIcon(48);
        Icon = _appIcon;
        ShowIcon = true;
        Theme.EnableDarkTitleBar(this);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = Theme.BgElevated,
            Padding = new Padding(18, 12, 18, 12)
        };
        header.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSubtle);
            e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        };

        var title = new Label
        {
            Text = "RoboPath — Language Reference & Compiler Pipeline",
            Font = Theme.FontTitle,
            ForeColor = Theme.AccentCyan,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(18, 10)
        };
        var subtitle = new Label
        {
            Text = "Zain Ul Abideen (FA23-BCS-229/VHR)  •  Compiler Construction  •  Ma'am Ume Habiba",
            Font = Theme.FontUiSmall,
            ForeColor = Theme.TextSecondary,
            UseMnemonic = false,
            AutoSize = true,
            Location = new Point(18, 40)
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);

        var bodyHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.BgSurface,
            Padding = new Padding(16, 12, 16, 12)
        };

        var body = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.BgSurface,
            ForeColor = Theme.TextPrimary,
            Font = Theme.FontCodeSmall,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            WordWrap = true,
            DetectUrls = false
        };
        body.HandleCreated += (_, _) => Theme.EnableDarkScrollbars(body);
        PopulateReference(body);
        body.SelectionStart = 0;
        body.SelectionLength = 0;

        bodyHost.Controls.Add(body);

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            BackColor = Theme.BgElevated
        };
        footer.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSubtle);
            e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };
        var closeBtn = new ModernButton
        {
            Text = "Close",
            IsPrimary = true,
            Size = new Size(96, 30),
            Anchor = AnchorStyles.Right | AnchorStyles.Top,
            Location = new Point(footer.Width - 114, 9)
        };
        closeBtn.Click += (_, _) => Close();
        footer.Controls.Add(closeBtn);

        Controls.Add(bodyHost);
        Controls.Add(footer);
        Controls.Add(header);
    }

    private static void PopulateReference(RichTextBox rtb)
    {
        AppendSection(rtb, "1. LANGUAGE FEATURES & SCOPE");
        AppendKeyVal(rtb, "Data Type", "int variables only (floats, strings, arrays, functions excluded)", Theme.SyntaxKeyword);
        AppendKeyVal(rtb, "Operators", "+  -  *  /  ==  !=  <  <=  >  >=  &&  ||  !  =", Theme.SyntaxOperator);
        AppendKeyVal(rtb, "Commands", "step(n);   turn left;   turn right;   paint;", Theme.SyntaxCommand);
        AppendKeyVal(rtb, "Sensors", "wall_ahead, on_goal, wall_left, wall_right, at_boundary", Theme.SyntaxSensor);
        AppendKeyVal(rtb, "Control Flow", "if (cond) { ... } else { ... },   while (cond) { ... }", Theme.SyntaxKeyword);
        AppendKeyVal(rtb, "Comments", "// single-line   and   /* multi-line */", Theme.SyntaxComment);
        AppendKeyVal(rtb, "Execution", "Fixed 10×10 grid (0..9, 0..9), 1,000-step safety cap", Theme.SuccessEmerald);
        AppendLine(rtb, "");

        AppendSection(rtb, "2. CUSTOM GRAMMAR (EBNF)");
        string[] grammar =
        {
            "  Program        := Statement* EOF",
            "  Statement      := VarDecl | Assignment | StepStmt | TurnStmt",
            "                  | PaintStmt | IfStmt | WhileStmt | BlockStmt",
            "  BlockStmt      := '{' Statement* '}'",
            "  VarDecl        := 'int' IDENTIFIER ('=' Expression)? ';'",
            "  Assignment     := IDENTIFIER '=' Expression ';'",
            "  StepStmt       := 'step' '(' Expression ')' ';'",
            "  TurnStmt       := 'turn' ('left' | 'right') ';'",
            "  PaintStmt      := 'paint' ';'",
            "  IfStmt         := 'if' '(' Expression ')' BlockOrStmt ('else' BlockOrStmt)?",
            "  WhileStmt      := 'while' '(' Expression ')' BlockOrStmt",
            "",
            "  Expression     := OrExpr",
            "  OrExpr         := AndExpr ( '||' AndExpr )*",
            "  AndExpr        := EqualityExpr ( '&&' EqualityExpr )*",
            "  EqualityExpr   := RelationalExpr ( ('==' | '!=') RelationalExpr )*",
            "  RelationalExpr := AdditiveExpr ( ('<' | '<=' | '>' | '>=') AdditiveExpr )*",
            "  AdditiveExpr   := Multiplicative ( ('+' | '-') Multiplicative )*",
            "  Multiplicative := UnaryExpr ( ('*' | '/') UnaryExpr )*",
            "  UnaryExpr      := ('!' | '-') UnaryExpr | Primary",
            "  Primary        := NUMBER | BOOL | SENSOR | IDENTIFIER | '(' Expression ')'"
        };
        foreach (var line in grammar)
        {
            AppendColored(rtb, line + Environment.NewLine, Theme.TextPrimary, Theme.FontCodeSmall);
        }
        AppendLine(rtb, "");

        AppendSection(rtb, "3. FIVE-PHASE COMPILER PIPELINE");
        AppendPhase(rtb, "Phase 1  Lexical Analysis", "Lexer.cs, Token.cs",
            "Scans keywords, identifiers, ints, sensors, operators, and comments; reports invalid chars, floats, strings, and malformed literals.");
        AppendPhase(rtb, "Phase 2  Syntax Analysis", "Parser.cs, AstNodes.cs",
            "Recursive-descent parser builds the AST, validates blocks, gates AST on errors, and suggests corrections for mistyped keywords.");
        AppendPhase(rtb, "Phase 3  Semantic Analysis", "SemanticAnalyzer.cs, SymbolTable.cs",
            "Checks declarations, types, division-by-zero, static 10×10 bounds, edit-distance suggestions, and infinite-loop warnings.");
        AppendPhase(rtb, "Phase 4  Intermediate Code", "TacGenerator.cs + optional TacOptimizer.cs",
            "Emits unoptimized Three-Address Code (default). Optional OPT toggle folds constants, simplifies algebra, and prunes dead branches.");
        AppendPhase(rtb, "Phase 5  Execution & Errors", "TacInterpreter.cs",
            "Interprets TAC instruction-by-instruction on the 3D 10×10 arena with wall/boundary checks and a 1,000-step safety limit.");
        AppendLine(rtb, "");

        AppendSection(rtb, "4. KEYBOARD SHORTCUTS");
        AppendShortcut(rtb, "F5 / Ctrl+B", "Compile source through Phases 1–4");
        AppendShortcut(rtb, "F6", "Run compiled TAC on the 10×10 arena");
        AppendShortcut(rtb, "F10", "Step one TAC instruction");
        AppendShortcut(rtb, "F11", "Step to next robot action (move, turn, paint)");
        AppendShortcut(rtb, "Ctrl+S", "Save current RoboPath program (.robo)");
        AppendShortcut(rtb, "Ctrl+O", "Open RoboPath program (.robo / .txt)");
        AppendShortcut(rtb, "Ctrl+F", "Open / focus inline Find bar (Enter / Shift+Enter / Esc)");
        AppendShortcut(rtb, "Ctrl+Z / Ctrl+Y", "Clean Undo / Redo (unaffected by syntax highlighting)");
        AppendShortcut(rtb, "Tab / Shift+Tab", "Indent or unindent current line or selection by 4 spaces");
        AppendShortcut(rtb, "Enter", "Auto-indent (adds 4 spaces after '{' and splits '{}')");
    }

    private static void AppendSection(RichTextBox rtb, string heading)
    {
        AppendColored(rtb, heading + Environment.NewLine, Theme.AccentCyan, Theme.FontUiSemiBold);
        AppendColored(rtb, new string('─', 74) + Environment.NewLine, Theme.BorderStrong, Theme.FontCodeSmall);
    }

    private static void AppendKeyVal(RichTextBox rtb, string key, string value, Color valueColor)
    {
        AppendColored(rtb, $"  • {key,-14}: ", Theme.TextSecondary, Theme.FontCodeSmall);
        AppendColored(rtb, value + Environment.NewLine, valueColor, Theme.FontCodeSmall);
    }

    private static void AppendPhase(RichTextBox rtb, string title, string files, string desc)
    {
        AppendColored(rtb, $"  {title,-27}", Theme.SuccessEmerald, Theme.FontCodeBold);
        AppendColored(rtb, $"({files}){Environment.NewLine}", Theme.TextMuted, Theme.FontCodeSmall);
        AppendColored(rtb, $"     {desc}{Environment.NewLine}", Theme.TextPrimary, Theme.FontCodeSmall);
    }

    private static void AppendShortcut(RichTextBox rtb, string keys, string action)
    {
        AppendColored(rtb, $"  {keys,-18}", Theme.SyntaxNumber, Theme.FontCodeBold);
        AppendColored(rtb, action + Environment.NewLine, Theme.TextPrimary, Theme.FontCodeSmall);
    }

    private static void AppendLine(RichTextBox rtb, string text) =>
        AppendColored(rtb, text + Environment.NewLine, Theme.TextPrimary, Theme.FontCodeSmall);

    private static void AppendColored(RichTextBox rtb, string text, Color color, Font font)
    {
        rtb.SelectionStart = rtb.TextLength;
        rtb.SelectionLength = 0;
        rtb.SelectionColor = color;
        rtb.SelectionFont = font;
        rtb.AppendText(text);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _appIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
