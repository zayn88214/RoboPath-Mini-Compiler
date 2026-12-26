using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace RoboPath.UI;

/// <summary>
/// Modern dark code editor combining a custom-painted line-number gutter, active execution / error
/// row tinting inside the editor, matching brace/paren highlighting, auto-indent, auto-close pairs,
/// clean undo/redo (unaffected by syntax highlighting), Shift+Tab unindent, and inline Ctrl+F Find bar.
/// </summary>
internal sealed class CodeEditorControl : UserControl
{
    private const int WM_SETREDRAW = 0x000B;
    private const int EM_GETSCROLLPOS = 0x0400 + 221;
    private const int EM_SETSCROLLPOS = 0x0400 + 222;
    private const int MaxUndoEntries = 150;

    private static readonly Color ActiveExecLineBg = Color.FromArgb(56, 42, 14);
    private static readonly Color ErrorLineBg = Color.FromArgb(54, 22, 26);
    private static readonly Color BracketMatchBg = Color.FromArgb(32, 72, 108);
    private static readonly Color BracketMismatchBg = Color.FromArgb(92, 26, 30);

    private static readonly Regex TokenHighlightRegex = new(
        @"//[^\r\n]*|/\*[\s\S]*?(?:\*/|$)|""(?:\\.|[^""\\\r\n])*""?|'(?:\\.|[^'\\\r\n])*'?|\b(?:int|if|else|while)\b|\b(?:step|turn|paint|left|right)\b|\b(?:wall_ahead|on_goal|wall_left|wall_right|at_boundary|true|false)\b|\b\d+\b|==|!=|<=|>=|&&|\|\||[+\-*/=<>!]",
        RegexOptions.Compiled);

    private static readonly HashSet<string> ControlKeywords = new(StringComparer.Ordinal)
    {
        "int", "if", "else", "while"
    };

    private static readonly HashSet<string> CommandKeywords = new(StringComparer.Ordinal)
    {
        "step", "turn", "paint", "left", "right"
    };

    private static readonly HashSet<string> SensorKeywords = new(StringComparer.Ordinal)
    {
        "wall_ahead", "on_goal", "wall_left", "wall_right", "at_boundary", "true", "false"
    };

    private readonly record struct UndoSnapshot(string Text, int SelStart, int SelLen);

    private readonly Panel _findBar;
    private readonly TextBox _findBox;
    private readonly Label _findCount;
    private readonly Panel _editorHost;
    private readonly Panel _gutterPanel;
    private readonly RichTextBox _editor;
    private readonly System.Windows.Forms.Timer _highlightTimer;

    private readonly List<UndoSnapshot> _undoStack = new();
    private readonly List<UndoSnapshot> _redoStack = new();
    private UndoSnapshot _lastCommitted = new(string.Empty, 0, 0);
    private long _lastEditTicks;
    private bool _isApplyingUndo;

    private bool _isHighlighting;
    private int _activeExecutionLine = -1;
    private HashSet<int> _errorLines = new();
    private int _bracketA = -1;
    private int _bracketB = -1;
    private int _lastFindIndex = -1;

    public CodeEditorControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Theme.BgEditor;

        // Inline Find bar (shown via Ctrl+F)
        _findBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Theme.BgElevated,
            Visible = false,
            Padding = new Padding(8, 4, 8, 4)
        };
        _findBar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.BorderSubtle);
            e.Graphics.DrawLine(pen, 0, _findBar.Height - 1, _findBar.Width, _findBar.Height - 1);
        };

        var findLabel = new Label
        {
            Text = "Find:",
            Font = Theme.FontUiSmall,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(8, 8)
        };
        _findBox = new TextBox
        {
            BackColor = Theme.BgEditor,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.FontCodeSmall,
            Location = new Point(44, 5),
            Width = 175
        };
        _findBox.TextChanged += (_, _) =>
        {
            _lastFindIndex = -1;
            UpdateFindCount();
            FindNext(forward: true, restartFromCaret: false);
        };
        _findBox.KeyDown += FindBox_KeyDown;

        _findCount = new Label
        {
            Text = "0/0",
            Font = Theme.FontCodeSmall,
            ForeColor = Theme.TextMuted,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(225, 5),
            Size = new Size(48, 22)
        };

        var btnPrev = new ModernButton
        {
            Text = "↑",
            Size = new Size(28, 22),
            Location = new Point(276, 5),
            CornerRadius = 4,
            Font = Theme.FontUiSmall
        };
        btnPrev.Click += (_, _) => FindNext(forward: false, restartFromCaret: true);

        var btnNext = new ModernButton
        {
            Text = "↓",
            Size = new Size(28, 22),
            Location = new Point(308, 5),
            CornerRadius = 4,
            Font = Theme.FontUiSmall
        };
        btnNext.Click += (_, _) => FindNext(forward: true, restartFromCaret: true);

        var btnCloseFind = new ModernButton
        {
            Text = "×",
            Size = new Size(26, 22),
            Location = new Point(340, 5),
            CornerRadius = 4,
            Font = Theme.FontUiSemiBold
        };
        btnCloseFind.Click += (_, _) => HideFindBar();

        _findBar.Controls.AddRange(new Control[] { findLabel, _findBox, _findCount, btnPrev, btnNext, btnCloseFind });

        _editorHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.BgEditor };

        _gutterPanel = new DoubleBufferedPanel
        {
            Dock = DockStyle.Left,
            Width = 54,
            BackColor = Theme.BgGutter
        };
        _gutterPanel.Paint += GutterPanel_Paint;

        _editor = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.BgEditor,
            ForeColor = Theme.TextPrimary,
            Font = Theme.FontCode,
            AcceptsTab = true,
            WordWrap = false,
            ScrollBars = RichTextBoxScrollBars.Both,
            DetectUrls = false,
            HideSelection = false
        };
        _editor.HandleCreated += (_, _) =>
        {
            Theme.EnableDarkScrollbars(_editor);
            ApplySyntaxHighlighting();
        };

        _editor.TextChanged += Editor_TextChanged;
        _editor.VScroll += (_, _) => _gutterPanel.Invalidate();
        _editor.SelectionChanged += (_, _) =>
        {
            if (!_isHighlighting)
            {
                _gutterPanel.Invalidate();
                UpdateBracketMatch();
                CursorPositionChanged?.Invoke(this, EventArgs.Empty);
            }
        };
        _editor.Resize += (_, _) => _gutterPanel.Invalidate();
        _editor.KeyDown += Editor_KeyDown;
        _editor.KeyPress += Editor_KeyPress;

        _highlightTimer = new System.Windows.Forms.Timer { Interval = 80 };
        _highlightTimer.Tick += (_, _) =>
        {
            _highlightTimer.Stop();
            ApplySyntaxHighlighting();
        };

        _editorHost.Controls.Add(_editor);
        _editorHost.Controls.Add(_gutterPanel);

        Controls.Add(_editorHost);
        Controls.Add(_findBar);
    }

    public event EventHandler? CodeChanged;
    public event EventHandler? CursorPositionChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Code
    {
        get => _editor.Text;
        set
        {
            _highlightTimer.Stop();
            string normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
            _isApplyingUndo = true;
            try
            {
                _editor.Text = normalized;
                _editor.SelectionStart = 0;
                _editor.SelectionLength = 0;
            }
            finally
            {
                _isApplyingUndo = false;
            }
            _undoStack.Clear();
            _redoStack.Clear();
            _lastCommitted = new UndoSnapshot(normalized, 0, 0);
            _lastEditTicks = 0;
            _bracketA = -1;
            _bracketB = -1;
            ApplySyntaxHighlighting();
            _gutterPanel.Invalidate();
            if (_findBar.Visible) UpdateFindCount();
        }
    }

    public int CurrentLine
    {
        get
        {
            int index = _editor.SelectionStart;
            return _editor.GetLineFromCharIndex(index) + 1;
        }
    }

    public int CurrentColumn
    {
        get
        {
            int index = _editor.SelectionStart;
            int line = _editor.GetLineFromCharIndex(index);
            int lineStart = _editor.GetFirstCharIndexFromLine(line);
            return Math.Max(1, index - lineStart + 1);
        }
    }

    public bool IsFindBarVisible => _findBar.Visible;

    public void ShowFindBar()
    {
        _findBar.Visible = true;
        if (_editor.SelectionLength > 0 && _editor.SelectedText.IndexOf('\n') < 0 && _editor.SelectedText.Length <= 64)
        {
            _findBox.Text = _editor.SelectedText;
        }
        _findBox.Focus();
        _findBox.SelectAll();
        UpdateFindCount();
    }

    public void HideFindBar()
    {
        _findBar.Visible = false;
        _editor.Focus();
    }

    public void SetActiveExecutionLine(int line)
    {
        if (_activeExecutionLine == line) return;
        _activeExecutionLine = line;
        _gutterPanel.Invalidate();
        if (_editor.IsHandleCreated && !_isHighlighting)
        {
            ApplySyntaxHighlighting();
        }
    }

    public void SetErrorLines(IEnumerable<int> lines)
    {
        var next = new HashSet<int>(lines.Where(l => l > 0));
        if (_errorLines.SetEquals(next)) return;
        _errorLines = next;
        _gutterPanel.Invalidate();
        if (_editor.IsHandleCreated && !_isHighlighting)
        {
            ApplySyntaxHighlighting();
        }
    }

    public void NavigateToLine(int line, int column = 1)
    {
        if (line <= 0) return;
        int zeroBased = Math.Min(line - 1, Math.Max(0, _editor.Lines.Length - 1));
        int charIndex = _editor.GetFirstCharIndexFromLine(zeroBased);
        if (charIndex >= 0)
        {
            int lineLen = _editor.Lines.Length > zeroBased ? _editor.Lines[zeroBased].Length : 0;
            _editor.Focus();
            if (column > 1 && column - 1 <= lineLen)
            {
                _editor.SelectionStart = charIndex + (column - 1);
                _editor.SelectionLength = 0;
            }
            else
            {
                _editor.SelectionStart = charIndex;
                _editor.SelectionLength = lineLen;
            }
            _editor.ScrollToCaret();
            _gutterPanel.Invalidate();
        }
    }

    public void InsertSnippet(string snippet)
    {
        if (IsDisposed) return;
        PushUndoSnapshot(force: true);
        _editor.Focus();
        _editor.SelectedText = snippet;
        _lastCommitted = CurrentSnapshot();
        _highlightTimer.Stop();
        ApplySyntaxHighlighting();
    }

    public bool UndoEdit()
    {
        if (_undoStack.Count == 0) return false;
        var current = CurrentSnapshot();
        var prev = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        _redoStack.Add(current);
        ApplyUndoSnapshot(prev);
        return true;
    }

    public bool RedoEdit()
    {
        if (_redoStack.Count == 0) return false;
        var current = CurrentSnapshot();
        var next = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        _undoStack.Add(current);
        ApplyUndoSnapshot(next);
        return true;
    }

    private UndoSnapshot CurrentSnapshot() => new(_editor.Text, _editor.SelectionStart, _editor.SelectionLength);

    private void PushUndoSnapshot(bool force)
    {
        if (_isApplyingUndo || _isHighlighting) return;
        var cur = CurrentSnapshot();
        if (cur.Text == _lastCommitted.Text) return;

        long now = Environment.TickCount64;
        bool shouldPush = force || _undoStack.Count == 0 || (now - _lastEditTicks) > 450 ||
                          Math.Abs(cur.Text.Length - _lastCommitted.Text.Length) > 1;
        if (shouldPush)
        {
            _undoStack.Add(_lastCommitted);
            if (_undoStack.Count > MaxUndoEntries) _undoStack.RemoveAt(0);
            _redoStack.Clear();
        }
        _lastCommitted = cur;
        _lastEditTicks = now;
    }

    private void ApplyUndoSnapshot(UndoSnapshot snap)
    {
        _highlightTimer.Stop();
        _isApplyingUndo = true;
        try
        {
            _editor.Text = snap.Text;
            int selStart = Math.Clamp(snap.SelStart, 0, _editor.TextLength);
            int selLen = Math.Clamp(snap.SelLen, 0, _editor.TextLength - selStart);
            _editor.Select(selStart, selLen);
            _lastCommitted = snap;
        }
        finally
        {
            _isApplyingUndo = false;
        }
        ApplySyntaxHighlighting();
        CodeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Editor_TextChanged(object? sender, EventArgs e)
    {
        if (_isHighlighting || _isApplyingUndo) return;
        PushUndoSnapshot(force: false);
        _gutterPanel.Invalidate();
        if (_findBar.Visible) UpdateFindCount();
        _highlightTimer.Stop();
        _highlightTimer.Start();
        CodeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Editor_KeyDown(object? sender, KeyEventArgs e)
    {
        // Clean custom Undo / Redo (never polluted by syntax highlighting or row tints)
        if (e.Control && !e.Alt && e.KeyCode == Keys.Z)
        {
            e.SuppressKeyPress = true;
            if (e.Shift) RedoEdit();
            else UndoEdit();
            return;
        }
        if (e.Control && !e.Alt && e.KeyCode == Keys.Y)
        {
            e.SuppressKeyPress = true;
            RedoEdit();
            return;
        }
        if (e.Control && !e.Alt && e.KeyCode == Keys.F)
        {
            e.SuppressKeyPress = true;
            ShowFindBar();
            return;
        }
        if (e.KeyCode == Keys.Escape && _findBar.Visible)
        {
            e.SuppressKeyPress = true;
            HideFindBar();
            return;
        }

        if (e.KeyCode == Keys.Tab && !e.Control && !e.Alt)
        {
            e.SuppressKeyPress = true;
            if (e.Shift) UnindentSelection();
            else IndentSelection();
            return;
        }

        if (e.KeyCode == Keys.Enter && !e.Control && !e.Alt)
        {
            e.SuppressKeyPress = true;
            HandleAutoIndentEnter();
            return;
        }

        if (e.KeyCode == Keys.Back && !e.Control && !e.Alt && _editor.SelectionLength == 0)
        {
            int pos = _editor.SelectionStart;
            string txt = _editor.Text;
            if (pos > 0 && pos < txt.Length &&
                ((txt[pos - 1] == '(' && txt[pos] == ')') || (txt[pos - 1] == '{' && txt[pos] == '}')))
            {
                e.SuppressKeyPress = true;
                PushUndoSnapshot(force: true);
                _editor.Select(pos - 1, 2);
                _editor.SelectedText = string.Empty;
                _lastCommitted = CurrentSnapshot();
                return;
            }
        }
    }

    private void Editor_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (e.KeyChar is '(' or '{')
        {
            char close = e.KeyChar == '(' ? ')' : '}';
            PushUndoSnapshot(force: true);
            if (_editor.SelectionLength > 0)
            {
                string wrapped = e.KeyChar + _editor.SelectedText + close;
                _editor.SelectedText = wrapped;
            }
            else
            {
                int pos = _editor.SelectionStart;
                _editor.SelectedText = $"{e.KeyChar}{close}";
                _editor.SelectionStart = pos + 1;
                _editor.SelectionLength = 0;
            }
            _lastCommitted = CurrentSnapshot();
            e.Handled = true;
            return;
        }

        if (e.KeyChar is ')' or '}')
        {
            string txt = _editor.Text;
            int pos = _editor.SelectionStart;

            // Skip over existing auto-closed delimiter
            if (_editor.SelectionLength == 0 && pos < txt.Length && txt[pos] == e.KeyChar)
            {
                _editor.SelectionStart = pos + 1;
                e.Handled = true;
                return;
            }

            // Smart dedent when typing '}' on a whitespace-only line with >= 4 leading spaces
            if (e.KeyChar == '}' && _editor.SelectionLength == 0)
            {
                int lineIdx = _editor.GetLineFromCharIndex(pos);
                int lineStart = _editor.GetFirstCharIndexFromLine(lineIdx);
                string before = txt.Substring(lineStart, pos - lineStart);
                if (before.Length >= 4 && before.All(c => c == ' '))
                {
                    PushUndoSnapshot(force: true);
                    _editor.Select(pos - 4, 4);
                    _editor.SelectedText = "}";
                    _lastCommitted = CurrentSnapshot();
                    e.Handled = true;
                    return;
                }
            }
        }
    }

    private void HandleAutoIndentEnter()
    {
        PushUndoSnapshot(force: true);
        string txt = _editor.Text;
        int pos = _editor.SelectionStart;
        int lineIdx = _editor.GetLineFromCharIndex(pos);
        int lineStart = _editor.GetFirstCharIndexFromLine(lineIdx);
        string lineBeforeCaret = txt.Substring(lineStart, Math.Max(0, pos - lineStart));
        string indent = LeadingWhitespace(lineBeforeCaret);
        char prevNonSpace = lineBeforeCaret.TrimEnd().LastOrDefault();
        char nextChar = (pos + _editor.SelectionLength) < txt.Length ? txt[pos + _editor.SelectionLength] : '\0';

        if (prevNonSpace == '{' && nextChar == '}')
        {
            string insert = $"\n{indent}    \n{indent}";
            _editor.SelectedText = insert;
            _editor.SelectionStart = pos + 1 + indent.Length + 4;
            _editor.SelectionLength = 0;
        }
        else if (prevNonSpace == '{')
        {
            _editor.SelectedText = $"\n{indent}    ";
        }
        else
        {
            _editor.SelectedText = $"\n{indent}";
        }

        _lastCommitted = CurrentSnapshot();
    }

    private void IndentSelection()
    {
        PushUndoSnapshot(force: true);
        if (_editor.SelectionLength == 0 || _editor.SelectedText.IndexOf('\n') < 0)
        {
            _editor.SelectedText = "    ";
            _lastCommitted = CurrentSnapshot();
            return;
        }

        int selStart = _editor.SelectionStart;
        int startLine = _editor.GetLineFromCharIndex(selStart);
        int endLine = _editor.GetLineFromCharIndex(Math.Max(selStart, selStart + _editor.SelectionLength - 1));
        int blockStart = _editor.GetFirstCharIndexFromLine(startLine);
        int endLineStart = _editor.GetFirstCharIndexFromLine(endLine);
        int endLineLen = endLine < _editor.Lines.Length ? _editor.Lines[endLine].Length : 0;
        int blockEnd = endLineStart + endLineLen;

        string block = _editor.Text.Substring(blockStart, blockEnd - blockStart);
        string[] lines = block.Split('\n');
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append("    ").Append(lines[i]);
        }

        _editor.Select(blockStart, blockEnd - blockStart);
        _editor.SelectedText = sb.ToString();
        _editor.Select(blockStart, sb.Length);
        _lastCommitted = CurrentSnapshot();
    }

    private void UnindentSelection()
    {
        PushUndoSnapshot(force: true);
        int selStart = _editor.SelectionStart;
        int selLen = _editor.SelectionLength;
        int selEnd = selStart + selLen;
        bool hadSelection = selLen > 0;
        int startLine = _editor.GetLineFromCharIndex(selStart);
        int endLine = hadSelection
            ? _editor.GetLineFromCharIndex(Math.Max(selStart, selEnd - 1))
            : startLine;

        int blockStart = _editor.GetFirstCharIndexFromLine(startLine);
        int endLineStart = _editor.GetFirstCharIndexFromLine(endLine);
        int endLineLen = endLine < _editor.Lines.Length ? _editor.Lines[endLine].Length : 0;
        int blockEnd = endLineStart + endLineLen;

        string block = _editor.Text.Substring(blockStart, Math.Max(0, blockEnd - blockStart));
        string[] lines = block.Split('\n');
        int removedFirst = 0;
        int totalRemoved = 0;
        var sb = new StringBuilder();

        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            string ln = lines[i];
            int strip = 0;
            if (ln.StartsWith('\t')) strip = 1;
            else
            {
                while (strip < 4 && strip < ln.Length && ln[strip] == ' ') strip++;
            }
            if (i == 0) removedFirst = strip;
            totalRemoved += strip;
            sb.Append(ln.AsSpan(strip));
        }

        if (totalRemoved == 0) return;
        _editor.Select(blockStart, blockEnd - blockStart);
        _editor.SelectedText = sb.ToString();
        int newStart = Math.Max(blockStart, selStart - removedFirst);
        int newLen = !hadSelection ? 0 : Math.Max(0, selLen - (totalRemoved - (selStart == blockStart ? 0 : removedFirst)));
        _editor.Select(Math.Clamp(newStart, 0, _editor.TextLength), Math.Clamp(newLen, 0, _editor.TextLength - Math.Clamp(newStart, 0, _editor.TextLength)));
        _lastCommitted = CurrentSnapshot();
    }

    private void FindBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            FindNext(forward: !e.Shift, restartFromCaret: true);
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            HideFindBar();
        }
    }

    private void FindNext(bool forward, bool restartFromCaret)
    {
        string needle = _findBox.Text;
        if (string.IsNullOrEmpty(needle))
        {
            _findCount.Text = "0/0";
            return;
        }

        string text = _editor.Text;
        var matches = FindAllMatches(text, needle);
        if (matches.Count == 0)
        {
            _findCount.Text = "0/0";
            return;
        }

        int anchor = restartFromCaret ? (_lastFindIndex >= 0 ? _lastFindIndex : _editor.SelectionStart) : _editor.SelectionStart;
        int targetIdx;
        if (forward)
        {
            targetIdx = matches.FindIndex(pos => pos > (restartFromCaret ? anchor : anchor - 1));
            if (targetIdx < 0) targetIdx = 0;
        }
        else
        {
            targetIdx = matches.FindLastIndex(pos => pos < anchor);
            if (targetIdx < 0) targetIdx = matches.Count - 1;
        }

        int matchPos = matches[targetIdx];
        _lastFindIndex = matchPos;
        _editor.Select(matchPos, needle.Length);
        _editor.ScrollToCaret();
        _findCount.Text = $"{targetIdx + 1}/{matches.Count}";
    }

    private void UpdateFindCount()
    {
        string needle = _findBox.Text;
        if (string.IsNullOrEmpty(needle))
        {
            _findCount.Text = "0/0";
            return;
        }
        var matches = FindAllMatches(_editor.Text, needle);
        if (matches.Count == 0)
        {
            _findCount.Text = "0/0";
            return;
        }
        int cur = matches.IndexOf(_editor.SelectionStart);
        _findCount.Text = cur >= 0 ? $"{cur + 1}/{matches.Count}" : $"0/{matches.Count}";
    }

    private static List<int> FindAllMatches(string text, string needle)
    {
        var results = new List<int>();
        if (string.IsNullOrEmpty(needle)) return results;
        int pos = 0;
        while ((pos = text.IndexOf(needle, pos, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            results.Add(pos);
            pos += Math.Max(1, needle.Length);
        }
        return results;
    }

    private static string LeadingWhitespace(string line)
    {
        int i = 0;
        while (i < line.Length && (line[i] == ' ' || line[i] == '\t')) i++;
        return line[..i];
    }

    private void UpdateBracketMatch()
    {
        if (_isHighlighting || IsDisposed || !_editor.IsHandleCreated) return;
        string text = _editor.Text;
        int pos = _editor.SelectionStart;

        int nextA = -1;
        int nextB = -1;
        if (pos > 0 && IsBracket(text[pos - 1]))
        {
            nextA = pos - 1;
            nextB = FindMatchingBracket(text, nextA);
        }
        else if (pos < text.Length && IsBracket(text[pos]))
        {
            nextA = pos;
            nextB = FindMatchingBracket(text, nextA);
        }

        if (nextA == _bracketA && nextB == _bracketB) return;

        int oldA = _bracketA;
        int oldB = _bracketB;
        _bracketA = nextA;
        _bracketB = nextB;

        _isHighlighting = true;
        int selStart = _editor.SelectionStart;
        int selLen = _editor.SelectionLength;
        NativePoint scrollPos = default;
        try
        {
            SendMessage(_editor.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            SendMessage(_editor.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref scrollPos);

            RestoreBracketBackground(oldA);
            RestoreBracketBackground(oldB);

            if (_bracketA >= 0)
            {
                Color bg = _bracketB >= 0 ? BracketMatchBg : BracketMismatchBg;
                _editor.Select(_bracketA, 1);
                _editor.SelectionBackColor = bg;
                if (_bracketB >= 0)
                {
                    _editor.Select(_bracketB, 1);
                    _editor.SelectionBackColor = bg;
                }
            }

            _editor.Select(selStart, selLen);
            SendMessage(_editor.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref scrollPos);
        }
        finally
        {
            SendMessage(_editor.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
            _editor.Invalidate();
            _isHighlighting = false;
        }
    }

    private void RestoreBracketBackground(int index)
    {
        if (index < 0 || index >= _editor.TextLength) return;
        int lineNum = _editor.GetLineFromCharIndex(index) + 1;
        Color bg = lineNum == _activeExecutionLine
            ? ActiveExecLineBg
            : _errorLines.Contains(lineNum)
                ? ErrorLineBg
                : Theme.BgEditor;
        _editor.Select(index, 1);
        _editor.SelectionBackColor = bg;
    }

    private static bool IsBracket(char ch) => ch is '(' or ')' or '{' or '}';

    private static int FindMatchingBracket(string text, int index)
    {
        char ch = text[index];
        bool forward = ch is '(' or '{';
        char match = ch switch
        {
            '(' => ')',
            '{' => '}',
            ')' => '(',
            '}' => '{',
            _ => '\0'
        };
        if (match == '\0') return -1;

        int depth = 0;
        if (forward)
        {
            for (int i = index; i < text.Length; i++)
            {
                if (text[i] == ch) depth++;
                else if (text[i] == match)
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
        }
        else
        {
            for (int i = index; i >= 0; i--)
            {
                if (text[i] == ch) depth++;
                else if (text[i] == match)
                {
                    depth--;
                    if (depth == 0) return i;
                }
            }
        }
        return -1;
    }

    private void ApplySyntaxHighlighting()
    {
        if (_isHighlighting || IsDisposed || !_editor.IsHandleCreated) return;

        _isHighlighting = true;
        int selStart = _editor.SelectionStart;
        int selLen = _editor.SelectionLength;
        NativePoint scrollPos = default;

        try
        {
            SendMessage(_editor.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            SendMessage(_editor.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref scrollPos);

            string text = _editor.Text;
            _editor.SelectAll();
            _editor.SelectionColor = Theme.TextPrimary;
            _editor.SelectionBackColor = Theme.BgEditor;

            // Highlight error lines and active execution line inside the editor surface
            foreach (int errLine in _errorLines)
            {
                TintLineBackground(errLine, ErrorLineBg);
            }
            if (_activeExecutionLine > 0)
            {
                TintLineBackground(_activeExecutionLine, ActiveExecLineBg);
            }

            foreach (Match match in TokenHighlightRegex.Matches(text))
            {
                string val = match.Value;
                Color color;

                if (val.StartsWith("//", StringComparison.Ordinal) || val.StartsWith("/*", StringComparison.Ordinal))
                {
                    color = Theme.SyntaxComment;
                }
                else if (val.StartsWith("\"", StringComparison.Ordinal) || val.StartsWith("'", StringComparison.Ordinal))
                {
                    color = Theme.ErrorCoral;
                }
                else if (ControlKeywords.Contains(val))
                {
                    color = Theme.SyntaxKeyword;
                }
                else if (CommandKeywords.Contains(val))
                {
                    color = Theme.SyntaxCommand;
                }
                else if (SensorKeywords.Contains(val))
                {
                    color = Theme.SyntaxSensor;
                }
                else if (char.IsDigit(val[0]))
                {
                    color = Theme.SyntaxNumber;
                }
                else
                {
                    color = Theme.SyntaxOperator;
                }

                _editor.Select(match.Index, match.Length);
                _editor.SelectionColor = color;
            }

            // Re-apply active bracket match tint on top
            _bracketA = -1;
            _bracketB = -1;
            if (selStart > 0 && selStart <= text.Length && IsBracket(text[selStart - 1]))
            {
                _bracketA = selStart - 1;
                _bracketB = FindMatchingBracket(text, _bracketA);
            }
            else if (selStart < text.Length && IsBracket(text[selStart]))
            {
                _bracketA = selStart;
                _bracketB = FindMatchingBracket(text, _bracketA);
            }
            if (_bracketA >= 0)
            {
                Color bg = _bracketB >= 0 ? BracketMatchBg : BracketMismatchBg;
                _editor.Select(_bracketA, 1);
                _editor.SelectionBackColor = bg;
                if (_bracketB >= 0)
                {
                    _editor.Select(_bracketB, 1);
                    _editor.SelectionBackColor = bg;
                }
            }

            _editor.Select(selStart, selLen);
            SendMessage(_editor.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref scrollPos);
        }
        finally
        {
            SendMessage(_editor.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
            _editor.Invalidate();
            _gutterPanel.Invalidate();
            _isHighlighting = false;
        }
    }

    private void TintLineBackground(int oneBasedLine, Color bg)
    {
        int zeroBased = oneBasedLine - 1;
        if (zeroBased < 0 || zeroBased >= _editor.Lines.Length) return;
        int start = _editor.GetFirstCharIndexFromLine(zeroBased);
        int len = _editor.Lines[zeroBased].Length;
        if (start >= 0 && len > 0)
        {
            _editor.Select(start, len);
            _editor.SelectionBackColor = bg;
        }
    }

    private void GutterPanel_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        g.Clear(Theme.BgGutter);
        using var dividerPen = new Pen(Theme.BorderSubtle, 1f);
        g.DrawLine(dividerPen, _gutterPanel.Width - 1, 0, _gutterPanel.Width - 1, _gutterPanel.Height);

        int totalLines = Math.Max(1, _editor.Lines.Length);
        int firstCharIndex = _editor.GetCharIndexFromPosition(new Point(0, 2));
        int firstVisibleLine = _editor.GetLineFromCharIndex(firstCharIndex);
        int currentCaretLine = CurrentLine;

        int lineHeight = TextRenderer.MeasureText("0", _editor.Font).Height;
        int firstLineStart = _editor.GetFirstCharIndexFromLine(firstVisibleLine);
        if (firstLineStart < 0) return;
        int y = _editor.GetPositionFromCharIndex(firstLineStart).Y;

        for (int i = firstVisibleLine; i < totalLines; i++)
        {
            if (y > _gutterPanel.Height) break;

            int lineNum = i + 1;
            bool isActiveExec = lineNum == _activeExecutionLine;
            bool isError = _errorLines.Contains(lineNum);
            bool isCaret = lineNum == currentCaretLine;

            if (isActiveExec)
            {
                using var activeBg = new SolidBrush(Color.FromArgb(45, Theme.WarningAmber));
                g.FillRectangle(activeBg, 0, y, _gutterPanel.Width - 1, lineHeight + 2);
            }
            else if (isError)
            {
                using var errBg = new SolidBrush(Color.FromArgb(40, Theme.ErrorCoral));
                g.FillRectangle(errBg, 0, y, _gutterPanel.Width - 1, lineHeight + 2);
            }

            if (isActiveExec)
            {
                using var arrowBrush = new SolidBrush(Theme.WarningAmber);
                var pts = new[]
                {
                    new PointF(5, y + 4),
                    new PointF(13, y + lineHeight / 2f + 1),
                    new PointF(5, y + lineHeight - 2)
                };
                g.FillPolygon(arrowBrush, pts);
            }
            else if (isError)
            {
                using var errBrush = new SolidBrush(Theme.ErrorCoral);
                g.FillEllipse(errBrush, 5, y + lineHeight / 2f - 3.5f, 8, 8);
            }

            Color numColor = isActiveExec
                ? Theme.WarningAmber
                : isError
                    ? Theme.ErrorCoral
                    : isCaret
                        ? Theme.TextPrimary
                        : Theme.TextMuted;

            var numRect = new Rectangle(14, y, _gutterPanel.Width - 20, lineHeight + 2);
            TextRenderer.DrawText(
                g,
                lineNum.ToString(),
                Theme.FontCodeSmall,
                numRect,
                numColor,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            if (i + 1 < totalLines)
            {
                int nextCharIdx = _editor.GetFirstCharIndexFromLine(i + 1);
                int nextY = nextCharIdx >= 0 ? _editor.GetPositionFromCharIndex(nextCharIdx).Y : y + lineHeight;
                y = nextY > y ? nextY : y + lineHeight;
            }
            else
            {
                y += lineHeight;
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _highlightTimer.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref NativePoint lParam);

    private sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
        }
    }
}
