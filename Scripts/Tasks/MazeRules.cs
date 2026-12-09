using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What a plate of the garden maze shows: a number alone, a sum or a difference of two numbers.</summary>
internal readonly record struct MazeFace(int Left, char Sign, int Right)
{
    public static MazeFace Number(int value) => new(value, ' ', 0);

    /// <summary>What the face makes.</summary>
    public int Value =>
        Sign switch
        {
            '+' => Left + Right,
            '-' => Left - Right,
            _ => Left,
        };

    /// <summary>The face as it is written on the plate: "7", "3 + 4" or "9 − 2".</summary>
    public string Text =>
        Sign switch
        {
            '+' => $"{Left} + {Right}",
            '-' => $"{Left} − {Right}",
            _ => Left.ToString(),
        };

    /// <summary>The dots under the face, for children who do not read numbers yet: "●●● + ●●●●".</summary>
    public string Dots =>
        Sign == ' '
            ? new string('●', Math.Max(0, Left))
            : $"{new string('●', Math.Max(0, Left))} {(Sign == '+' ? "+" : "−")} {new string('●', Math.Max(0, Right))}";
}

/// <summary>A closed gate's number and the three plates that may open it; <see cref="Right"/> is the one that does.</summary>
internal sealed record MazeTask(int Target, MazeFace[] Faces, int Right);

/// <summary>
/// The rules of the garden maze for two (<c>docs/MAZE_PLAN.md</c>) without a scene, so that <c>unit-checks</c> can try
/// them: the numbers of a garden's gates and the faces of their plates, one of three always right and the others
/// making other numbers, all to ten.
/// </summary>
internal static class MazeRules
{
    /// <summary>The largest number a gate or a plate shows.</summary>
    public const int Largest = 10;

    /// <summary>The tasks of the gates of a garden, in the order the gates open, drawn from <paramref name="seed"/>.</summary>
    public static MazeTask[] Tasks(MazeGardenKind kind, int seed)
    {
        var random = new Random(seed);
        int count = MazePlans.GatesOf(kind);
        var tasks = new MazeTask[count];
        int last = -1;
        for (int i = 0; i < count; i++)
        {
            // No two gates in a row ask the same number.
            MazeTask task;
            do task = Task(kind, random);
            while (task.Target == last);
            tasks[i] = task;
            last = task.Target;
        }
        return tasks;
    }

    private static MazeTask Task(MazeGardenKind kind, Random random)
    {
        int target = kind switch
        {
            MazeGardenKind.Same => random.Next(1, Largest),
            MazeGardenKind.Plus => random.Next(2, Largest + 1),
            _ => random.Next(0, Largest + 1),
        };
        var faces = new List<MazeFace> { Face(kind, target, random) };
        var values = new HashSet<int> { target };
        while (faces.Count < 3)
        {
            // A wrong plate makes another number, near enough to be worth a look.
            int value = target + random.Next(-3, 4);
            if (value < (kind == MazeGardenKind.Plus ? 2 : 0) || value > Largest || !values.Add(value))
                continue;
            faces.Add(Face(kind, value, random));
        }
        // The right plate is in a place of its own each time.
        int right = random.Next(3);
        (faces[0], faces[right]) = (faces[right], faces[0]);
        return new MazeTask(target, faces.ToArray(), right);
    }

    /// <summary>A face of the garden's kind that makes <paramref name="value"/>.</summary>
    private static MazeFace Face(MazeGardenKind kind, int value, Random random)
    {
        if (kind == MazeGardenKind.Same)
            return MazeFace.Number(value);
        // Nought and one are only differences (a sum has two numbers of at least one), ten only a sum.
        bool minus = kind != MazeGardenKind.Plus && (value < 2 || value < Largest && random.Next(2) == 0);
        if (minus)
        {
            // A difference: from a number no larger than ten, take away at least one.
            int left = random.Next(Math.Max(value + 1, 1), Largest + 1);
            return new MazeFace(left, '-', left - value);
        }
        // A sum of two numbers of at least one.
        int first = random.Next(1, value);
        return new MazeFace(first, '+', value - first);
    }

    /// <summary>Whether a task holds the rules: three faces, each to ten, and only the right one makes its number.</summary>
    public static bool Holds(MazeGardenKind kind, MazeTask task)
    {
        if (task.Faces.Length != 3 || task.Right is < 0 or > 2)
            return false;
        for (int i = 0; i < 3; i++)
        {
            var face = task.Faces[i];
            if (face.Value < 0 || face.Value > Largest || face.Left > Largest || face.Right > Largest)
                return false;
            if ((face.Value == task.Target) != (i == task.Right))
                return false;
            if (kind == MazeGardenKind.Same != (face.Sign == ' '))
                return false;
            if (kind == MazeGardenKind.Plus && face.Sign != '+')
                return false;
            if (face.Sign != ' ' && face.Right < 1)
                return false;
        }
        return task.Faces.Select(face => face.Value).Distinct().Count() == 3;
    }
}
