using System.Text.Json;

namespace RoboPath.Compiler;

public enum Direction
{
    North = 0,
    East = 1,
    South = 2,
    West = 3
}

public readonly record struct GridPoint(int X, int Y)
{
    public override string ToString() => $"({X}, {Y})";
}

public static class DirectionExtensions
{
    public static Direction TurnLeft(this Direction dir) => (Direction)(((int)dir + 3) % 4);

    public static Direction TurnRight(this Direction dir) => (Direction)(((int)dir + 1) % 4);

    public static (int Dx, int Dy) ToDelta(this Direction dir) => dir switch
    {
        Direction.North => (0, 1),
        Direction.East => (1, 0),
        Direction.South => (0, -1),
        Direction.West => (-1, 0),
        _ => (0, 0)
    };

    public static string ToDisplayName(this Direction dir) => dir switch
    {
        Direction.North => "North (Up)",
        Direction.East => "East (Right)",
        Direction.South => "South (Down)",
        Direction.West => "West (Left)",
        _ => dir.ToString()
    };
}

/// <summary>
/// Represents the fixed 10x10 robot environment with start, goal, and wall obstacles.
/// Coordinates use Cartesian indexing: X in [0..9] left-to-right, Y in [0..9] bottom-to-top.
/// </summary>
public sealed class GridMap
{
    public const int GridSize = 10;

    public string Name { get; set; } = "Open Arena";
    public GridPoint StartPosition { get; set; } = new(0, 0);
    public Direction StartDirection { get; set; } = Direction.East;
    public GridPoint GoalPosition { get; set; } = new(9, 9);
    public HashSet<GridPoint> Walls { get; } = new();

    public bool IsInside(GridPoint p) => p.X >= 0 && p.X < GridSize && p.Y >= 0 && p.Y < GridSize;

    public bool IsWallOrBoundary(GridPoint p) => !IsInside(p) || Walls.Contains(p);

    public GridMap Clone()
    {
        var copy = new GridMap
        {
            Name = Name,
            StartPosition = StartPosition,
            StartDirection = StartDirection,
            GoalPosition = GoalPosition
        };
        foreach (var wall in Walls)
        {
            copy.Walls.Add(wall);
        }
        return copy;
    }

    public static GridMap CreateDefault() => new();

    public static GridMap CreateCorridorMaze()
    {
        var map = new GridMap
        {
            Name = "Corridor Challenge",
            StartPosition = new(0, 0),
            StartDirection = Direction.East,
            GoalPosition = new(9, 9)
        };

        // Horizontal walls forming an S-shaped corridor
        for (int x = 0; x <= 7; x++) map.Walls.Add(new(x, 2));
        for (int x = 2; x <= 9; x++) map.Walls.Add(new(x, 5));
        for (int x = 0; x <= 7; x++) map.Walls.Add(new(x, 8));
        return map;
    }

    public static GridMap CreateLMaze()
    {
        var map = new GridMap
        {
            Name = "Obstacle L-Maze",
            StartPosition = new(0, 0),
            StartDirection = Direction.East,
            GoalPosition = new(7, 7)
        };

        for (int y = 0; y <= 6; y++) map.Walls.Add(new(4, y));
        for (int x = 5; x <= 8; x++) map.Walls.Add(new(x, 4));
        map.Walls.Add(new(2, 2));
        map.Walls.Add(new(2, 3));
        map.Walls.Add(new(6, 8));
        return map;
    }

    public static GridMap CreateSpiralArena()
    {
        var map = new GridMap
        {
            Name = "Spiral Target",
            StartPosition = new(0, 0),
            StartDirection = Direction.East,
            GoalPosition = new(5, 5)
        };

        for (int x = 0; x <= 8; x++) map.Walls.Add(new(x, 1));
        for (int y = 2; y <= 8; y++) map.Walls.Add(new(8, y));
        for (int x = 1; x <= 7; x++) map.Walls.Add(new(x, 8));
        for (int y = 3; y <= 7; y++) map.Walls.Add(new(1, y));
        for (int x = 2; x <= 6; x++) map.Walls.Add(new(x, 3));
        for (int y = 4; y <= 6; y++) map.Walls.Add(new(6, y));
        for (int x = 3; x <= 5; x++) map.Walls.Add(new(x, 6));
        return map;
    }

    private sealed record GridPointDto(int X, int Y);

    private sealed record GridMapDto(
        string? Name,
        GridPointDto? StartPosition,
        string? StartDirection,
        GridPointDto? GoalPosition,
        List<GridPointDto>? Walls);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public string ToJson()
    {
        var dto = new GridMapDto(
            Name,
            new GridPointDto(StartPosition.X, StartPosition.Y),
            StartDirection.ToString(),
            new GridPointDto(GoalPosition.X, GoalPosition.Y),
            Walls.OrderBy(w => w.Y).ThenBy(w => w.X).Select(w => new GridPointDto(w.X, w.Y)).ToList());
        return JsonSerializer.Serialize(dto, JsonOptions);
    }

    public static GridMap FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidDataException("Maze JSON file is empty.");
        }

        GridMapDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<GridMapDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Invalid maze JSON format: {ex.Message}", ex);
        }

        if (dto?.StartPosition is null || dto.GoalPosition is null)
        {
            throw new InvalidDataException("Maze JSON must include 'startPosition' and 'goalPosition'.");
        }

        var start = new GridPoint(dto.StartPosition.X, dto.StartPosition.Y);
        var goal = new GridPoint(dto.GoalPosition.X, dto.GoalPosition.Y);

        var map = new GridMap
        {
            Name = string.IsNullOrWhiteSpace(dto.Name) ? "Custom Maze" : dto.Name.Trim(),
            StartPosition = start,
            GoalPosition = goal
        };

        if (!map.IsInside(start))
            throw new InvalidDataException($"Start position {start} is outside the 10x10 grid (0..9).");
        if (!map.IsInside(goal))
            throw new InvalidDataException($"Goal position {goal} is outside the 10x10 grid (0..9).");
        if (start == goal)
            throw new InvalidDataException("Start and Goal positions cannot be the same cell.");

        if (!string.IsNullOrWhiteSpace(dto.StartDirection))
        {
            if (!Enum.TryParse<Direction>(dto.StartDirection, ignoreCase: true, out var dir))
                throw new InvalidDataException($"Invalid startDirection '{dto.StartDirection}'. Use North, East, South, or West.");
            map.StartDirection = dir;
        }

        if (dto.Walls is not null)
        {
            foreach (var w in dto.Walls)
            {
                var pt = new GridPoint(w.X, w.Y);
                if (!map.IsInside(pt))
                    throw new InvalidDataException($"Wall {pt} is outside the 10x10 grid (0..9).");
                if (pt == start || pt == goal) continue;
                map.Walls.Add(pt);
            }
        }

        return map;
    }
}
