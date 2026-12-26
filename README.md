# RoboPath — Mini Compiler & 3D Robot IDE

[![CI](https://github.com/zayn88214/RoboPath-Mini-Compiler/actions/workflows/ci.yml/badge.svg)](https://github.com/zayn88214/RoboPath-Mini-Compiler/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Windows Forms](https://img.shields.io/badge/UI-Windows%20Forms%20(Pseudo--3D)-0078D4)
![Tests](https://img.shields.io/badge/MSTest-33%2F33%20Passing-10B981)
[![License: MIT](https://img.shields.io/badge/License-MIT-F59E0B.svg)](LICENSE)

An educational **5-phase mini compiler** and interactive **10×10 pseudo-3D robot movement IDE** built in **C# (.NET 10 Windows Forms)**. Write RoboPath programs, inspect every compiler stage live (Tokens, AST, Symbol Table, Three-Address Code), toggle optional TAC optimization, and watch execution animate step-by-step across customizable 3D mazes.

> **Course:** Compiler Construction  
> **Author:** Zain Ul Abideen (`FA23-BCS-229/VHR`)  
> **Submitted To:** Ma'am Ume Habiba

---

## Screenshots

### Main IDE — Square Patrol Executed
All 5 compiler phases passing, painted 3D corner pads, glowing breadcrumb trail, Symbol Table, and Live Watch memory inspection.

![Main IDE showing Square Patrol executed on the 3D 10x10 arena](docs/screenshots/01_main_ide_square_patrol.png)

### 3D Corridor Maze Solved
Sensor-guided navigation (`!on_goal`, `!wall_ahead`) solving the extruded beveled 3D Corridor Challenge to reach `(9, 9)`.

![Corridor Maze solved in the pseudo-3D robot arena](docs/screenshots/02_corridor_maze_3d.png)

### Optional TAC Optimizer & Inline Find Bar
Unoptimized TAC remains the default; toggling **Optimize TAC: On** runs constant folding, algebraic simplification, intra-block temp propagation, dead-branch elimination, and jump/label cleanup (`15 → 8 instr`, `-46.7%`).

![Optional TAC optimizer showing 15 to 8 instructions reduction](docs/screenshots/03_tac_optimizer.png)

### Error Handling Across Compiler Phases

| Phase 1: Lexical Errors & Partial Tokens Banner | Phase 2: Syntax Errors & AST Gating |
| :---: | :---: |
| ![Phase 1 lexical error with partial tokens banner](docs/screenshots/04_phase1_lexical_error.png) | ![Phase 2 syntax error with AST gated and Did you mean hint](docs/screenshots/05_phase2_syntax_error.png) |

| Phase 3: Semantic Hints & Loop Warnings | Phase 5: Runtime Wall Collision |
| :---: | :---: |
| ![Phase 3 semantic errors with edit-distance hints and infinite loop warning](docs/screenshots/06_phase3_semantic_error.png) | ![Phase 5 runtime wall collision on Obstacle L-Maze](docs/screenshots/07_phase5_wall_collision.png) |

### Built-In Language Specification & Grammar Reference
Dark formatted reference dialog covering language scope, EBNF grammar, compiler phases, and editor keyboard shortcuts.

![Dark formatted Grammar and Docs dialog](docs/screenshots/08_grammar_docs.png)

---

## Features

### 5-Phase Compiler Pipeline (`Compiler/`)
- **Phase 1 — Lexical Analysis** (`Lexer.cs`, `Token.cs`): Scans keywords, identifiers, integers, sensors, operators, and single/multi-line comments with exact line/column tracking; rejects invalid characters, floats, strings, and malformed literals while surfacing partial tokens under a warning banner.
- **Phase 2 — Syntax Analysis** (`Parser.cs`, `AstNodes.cs`): Recursive-descent parser building the AST (`ProgramNode` and 15 concrete record types) with panic-mode recovery, nesting depth limits, AST gating on syntax errors, and Damerau-Levenshtein `"Did you mean...?"` hints for mistyped keywords.
- **Phase 3 — Semantic Analysis** (`SemanticAnalyzer.cs`, `SymbolTable.cs`): Validates declarations, scoping, types, division-by-zero and `int.MinValue / -1` overflow, static 10×10 grid bounds, edit-distance suggestions for misspelled sensors/directions/variables, and non-blocking infinite-loop warnings.
- **Phase 4 — Intermediate Code Generation & Optional Optimizer** (`TacGenerator.cs`, `TacOptimizer.cs`): Emits linear Three-Address Code (unoptimized by default) with short-circuit `&&`/`||` lowering and collision-safe temporary naming. Optional optimization pass reduces constant expressions, algebraic identities, dead branches, unreachable code, and unused labels/temps.
- **Phase 5 — Execution & Runtime Errors** (`TacInterpreter.cs`): Step-by-step TAC VM supporting `Step TAC`, `Step Action`, animated speed presets (`0.5x`–`Instant`), wall/boundary collision checks, division-by-zero checks, and a `1,000`-step infinite-loop safety cap.
- **Helpers**: `EditDistance.cs` (Damerau-Levenshtein suggestions), `ArtifactExporter.cs` (Tokens/AST/Symbols/TAC/full report export to `.csv` and `.txt`), and `GridModel.cs` (built-in arenas + validated `.json` maze save/load).

### Modern Dark-Mode WinForms IDE (`MainForm.cs`, `UI/`)
- Custom in-code RoboPath icon, dark owner-drawn dropdowns (`Speed`, `Example`, `Arena`), dark menus/scrollbars, and proportional splitter resizing.
- **Pseudo-3D Robot Arena** (`RobotGridControl.cs`): Floating 3D board slab, depth-sorted beveled walls with shadows, hovering rounded robot chassis with twin thrusters and tilting antenna, bobbing emerald goal crystal, breathing sensor cone, particles/shockwaves, Inspect-mode cell tooltips, and muted-by-default synthesized audio cues (`SoundCues.cs`).
- **Enhanced Code Editor** (`CodeEditorControl.cs`): Syntax highlighting, amber active-execution & coral error row tinting, matching `()`/`{}` bracket highlight, auto-indent, auto-close pairs, clean custom Undo/Redo stack (`Ctrl+Z`/`Ctrl+Y`), `Tab`/`Shift+Tab`, and inline `Ctrl+F` Find bar.
- **Visual Studio Designer Friendly**: Runtime polish stays in `MainForm.cs` while keeping `MainForm.Designer.cs` cleanly split.

---

## Language Quick Reference

- **Types:** `int` only (no floats, strings, arrays, or custom functions)
- **Commands:** `step(n);` · `turn left;` · `turn right;` · `paint;`
- **Sensors:** `wall_ahead`, `on_goal`, `wall_left`, `wall_right`, `at_boundary`
- **Operators:** `+` `-` `*` `/` `==` `!=` `<` `<=` `>` `>=` `&&` `||` `!` `=`
- **Control Flow:** `if (cond) { ... } else { ... }`, `while (cond) { ... }`
- **Comments:** `// single-line` and `/* multi-line */`

### Keyboard Shortcuts

| Shortcut | Action |
| :--- | :--- |
| `F5` / `Ctrl+B` | Compile source (Phases 1–4) |
| `F6` | Run compiled TAC on the 10×10 arena |
| `F10` | Step one TAC instruction |
| `F11` | Step to next robot action |
| `Ctrl+S` / `Ctrl+O` | Save / Open `.robo` source file |
| `Ctrl+F` | Open inline Find bar (`Enter`, `Shift+Enter`, `Esc`) |
| `Ctrl+Z` / `Ctrl+Y` | Clean Undo / Redo |
| `Tab` / `Shift+Tab` | Indent / Unindent by 4 spaces |

---

## Project Structure

```text
RoboPath-Mini-Compiler/
├── Compiler/              # Lexer, Parser, AST, SemanticAnalyzer, SymbolTable,
│                          # TacGenerator, TacOptimizer, TacInterpreter, EditDistance,
│                          # ArtifactExporter, GridModel
├── UI/                    # Theme, DarkComboBoxStyler, CodeEditorControl,
│                          # RobotGridControl, GrammarReferenceForm, SamplePrograms, SoundCues
├── Tests/                 # MSTest suite (33 tests) & .robo sample programs
├── docs/screenshots/      # Live IDE showcase screenshots
├── MainForm.cs            # IDE controller & runtime visual wiring
├── MainForm.Designer.cs   # WinForms Designer layout
├── Program.cs             # Entry point
├── RoboPath.csproj
└── RoboPath.sln
```

---

## Build, Run & Test

**Requirements:** Windows 10/11 and [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build RoboPath.sln
dotnet test Tests\RoboPath.Tests.csproj
dotnet run --project RoboPath.csproj
```
