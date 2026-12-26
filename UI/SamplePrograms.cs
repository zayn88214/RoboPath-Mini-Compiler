using RoboPath.Compiler;

namespace RoboPath.UI;

internal sealed record SampleProgramItem(
    string Title,
    string Category,
    string Description,
    Func<GridMap> CreateMap,
    string SourceCode);

internal static class SamplePrograms
{
    public static IReadOnlyList<SampleProgramItem> All { get; } = new List<SampleProgramItem>
    {
        new(
            "Valid: Square Patrol & Paint",
            "Valid",
            "Demonstrates int variables, arithmetic, while loops, step(n), turn left, and paint.",
            GridMap.CreateDefault,
            """
            // RoboPath Valid Example 1: Square Patrol & Paint
            int side = 4;
            int corners = 0;

            while (corners < 4) {
                paint;
                step(side);
                turn left;
                corners = corners + 1;
            }
            """),

        new(
            "Valid: Corridor Maze Solver",
            "Valid",
            "Uses wall_ahead and on_goal sensors with if/else inside a while loop.",
            GridMap.CreateCorridorMaze,
            """
            // RoboPath Valid Example 2: Sensor-Guided Corridor Maze
            int mode = 0;

            while (!on_goal) {
                paint;
                if (!wall_ahead) {
                    step(1);
                } else if (mode == 0) {
                    turn left;
                    mode = 1;
                } else if (mode == 1) {
                    turn left;
                    mode = 2;
                } else if (mode == 2) {
                    turn right;
                    mode = 3;
                } else {
                    turn right;
                    mode = 0;
                }
            }
            paint;
            """),

        new(
            "Valid: Spiral Target Explorer",
            "Valid",
            "Navigates into the center of the Spiral Target arena using wall_ahead and on_goal.",
            GridMap.CreateSpiralArena,
            """
            // RoboPath Valid Example 3: Spiral Target Navigation
            int stepsTaken = 0;

            while (!on_goal) {
                if (wall_ahead) {
                    turn left;
                } else {
                    paint;
                    step(1);
                    stepsTaken = stepsTaken + 1;
                }
            }
            paint;
            """),

        new(
            "Valid: Arithmetic & Expressions",
            "Valid",
            "Evaluates arithmetic (+, -, *, /), relational comparisons, and multi-cell steps.",
            GridMap.CreateDefault,
            """
            // RoboPath Valid Example 4: Arithmetic & Relational Expressions
            int baseDist = 2;
            int boost = (baseDist * 3) - 2; // evaluates to 4
            int half = boost / 2;           // evaluates to 2

            step(boost);
            paint;
            turn left;
            step(baseDist + half);
            paint;
            """),

        new(
            "Valid: L-Maze Obstacle Course",
            "Valid",
            "Uses wall_ahead, wall_right, and on_goal sensors to climb past the L-wall to (7, 7).",
            GridMap.CreateLMaze,
            """
            // RoboPath Valid Example 5: Sensor-Guided L-Maze Navigation
            while (wall_ahead == false) {
                paint;
                step(1);
            }
            turn left;

            while (wall_right) {
                paint;
                step(1);
            }
            turn right;

            while (!on_goal) {
                paint;
                step(1);
            }
            paint;
            """),

        new(
            "Invalid: Lexical Errors (Invalid Chars & Float)",
            "Invalid",
            "Tests Lexer error reporting for unsupported floats, strings, and invalid symbols.",
            GridMap.CreateDefault,
            """
            // Invalid Test 1: Lexical Errors
            int speed = 3.14;      // float literals excluded
            int bad = 10 @ 2;      // invalid character '@'
            int label = "bot";     // strings excluded
            step(2);
            """),

        new(
            "Invalid: Syntax Errors (Grammar & Missing ';')",
            "Invalid",
            "Tests recursive-descent Parser diagnostics for missing semicolons and unsupported types.",
            GridMap.CreateDefault,
            """
            // Invalid Test 2: Syntax Errors
            int x = 3
            float y = 2;
            if (wall_ahead {
                turn left;
            """),

        new(
            "Invalid: Semantic (Undeclared & Type Mismatch)",
            "Invalid",
            "Tests SymbolTable & SemanticAnalyzer for undeclared variables and step(bool) type errors.",
            GridMap.CreateDefault,
            """
            // Invalid Test 3: Semantic Type & Declaration Errors
            int count = 2;
            int count = 5;        // duplicate declaration
            total = count + 1;    // undeclared variable
            step(wall_ahead);     // command argument type mismatch (bool instead of int)
            if (count + 3) {      // condition must be bool
                paint;
            }
            """),

        new(
            "Invalid: Semantic (Constant Move Outside Grid)",
            "Invalid",
            "Tests SemanticAnalyzer static bounds check for constant moves leaving the 10x10 grid.",
            GridMap.CreateDefault,
            """
            // Invalid Test 4: Constant Moves Outside 10x10 Grid
            step(6);
            step(6);    // 6 + 6 = 12 exceeds columns 0..9!
            """),

        new(
            "Invalid: Runtime (Hit Wall Collision)",
            "Invalid",
            "Compiles cleanly, then TacInterpreter catches a runtime wall collision at (4, 0).",
            GridMap.CreateLMaze,
            """
            // Invalid Test 5: Runtime Wall Collision on L-Maze
            int i = 0;
            while (i < 6) {
                step(1);   // Wall exists at (4, 0) on L-Maze!
                i = i + 1;
            }
            """),

        new(
            "Invalid: Runtime (1,000-Step Safety Limit)",
            "Invalid",
            "Compiles cleanly, then TacInterpreter stops after 1,000 TAC steps to prevent infinite loop.",
            GridMap.CreateDefault,
            """
            // Invalid Test 6: Infinite Loop Safety Limit
            while (!on_goal) {
                turn left;
            }
            """)
    };
}
