using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace MathRacer.Quizzes;

/// <summary>The kinds of question about left and right (<see cref="SideChallenge"/>).</summary>
public enum SideTask
{
    /// <summary>A row of three to five pictures: the first or the second one from the left or from the right.</summary>
    Row,

    /// <summary>A left and a right shoe, or a pair of gloves, lying in either order: the one of the side asked.</summary>
    Pair,

    /// <summary>Three signs, an arrow turning left, one straight on and one turning right: the side asked.</summary>
    Turn,

    /// <summary>A girl seen from the front or from the back holds a balloon: in her left hand or her right?</summary>
    Figure,
}

/// <summary>
/// Telling left from right, for a child in the first class who does not read yet. The voice asks ("Ťukni na levou
/// botu.") and the question shows the side asked as the dance meadow does: the heart is the left and the pencil, the
/// hand that writes, the right. Nothing is read: the child taps a picture, and in <see cref="SideTask.Figure"/> the
/// heart or the pencil. <see cref="Left"/> is always the side the answer is on; <see cref="Items"/> are the pictures in
/// the order they are shown, from the left of the screen.
/// </summary>
public sealed record SideChallenge(SideTask Task, bool Left, int Ordinal, IReadOnlyList<string> Items, bool Back)
    : IChallenge
{
    /// <summary>A row is counted to the first or to the second picture from its side, never past its middle.</summary>
    public const int MostOrdinal = 2;

    public const string TurnLeft = "left";
    public const string Straight = "straight";
    public const string TurnRight = "right";

    /// <summary>The things of a pair, each in a left and a right form ("shoe-left", "shoe-right").</summary>
    public static IReadOnlyList<string> Things { get; } = Array.AsReadOnly(new[] { "shoe", "glove" });

    internal static IReadOnlyList<string> Arrows { get; } = Array.AsReadOnly(new[] { TurnLeft, Straight, TurnRight });

    /// <summary>
    /// The pictures of a row: those of the syllable quiz but the pencil, which is the sign of the right here.
    /// </summary>
    internal static IReadOnlyList<string> RowPictures { get; } =
        Array.AsReadOnly(
            SyllableChallengeGenerator.Words.Select(word => word.Id).Where(id => id != "pencil").ToArray()
        );

    private static readonly IReadOnlyList<int>[] Indices = Enumerable
        .Range(0, 6)
        .Select(count => (IReadOnlyList<int>)Array.AsReadOnly(Enumerable.Range(0, count).ToArray()))
        .ToArray();

    [JsonIgnore]
    public IReadOnlyList<int> Choices =>
        Indices[Task == SideTask.Figure ? 2 : Math.Clamp(Items?.Count ?? 0, 0, Indices.Length - 1)];

    /// <summary>
    /// The right choice: the picture of the side asked, or in <see cref="SideTask.Figure"/> 0 for the left hand (the
    /// heart) and 1 for the right (the pencil).
    /// </summary>
    [JsonIgnore]
    public int Answer =>
        Task switch
        {
            SideTask.Row => Left ? Ordinal - 1 : Items.Count - Ordinal,
            SideTask.Pair => IndexOf(item => item.EndsWith(Left ? "-left" : "-right", StringComparison.Ordinal)),
            SideTask.Turn => IndexOf(item => item == (Left ? TurnLeft : TurnRight)),
            _ => Left ? 0 : 1,
        };

    /// <summary>The thing of a pair ("shoe" or "glove").</summary>
    [JsonIgnore]
    public string Thing => Task == SideTask.Pair && Items is [var first, ..] ? first.Split('-')[0] : "";

    [JsonIgnore]
    public string Expression =>
        $"{Task} {(Left ? "L" : "R")}{Ordinal} "
        + string.Join(",", Items ?? Array.Empty<string>())
        + (Back ? " back" : "");

    public bool Accepts(int choice) => choice == Answer;

    private int IndexOf(Func<string, bool> match)
    {
        for (int i = 0; i < Items.Count; i++)
            if (match(Items[i]))
                return i;
        return -1;
    }

    internal bool IsValid() =>
        Enum.IsDefined(Task)
        && Items is { } items
        && Task switch
        {
            SideTask.Row => !Back
                && items.Count is >= 3 and <= 5
                && items.All(RowPictures.Contains)
                && items.Distinct().Count() == items.Count
                && Ordinal is >= 1 and <= MostOrdinal
                // The picture asked lies in the half of its side, so the middle of a row is never the answer.
                && 2 * (Ordinal - 1) < items.Count - 1,
            SideTask.Pair => !Back
                && Ordinal == 0
                && items.Count == 2
                && Things.Any(thing => items.Contains(thing + "-left") && items.Contains(thing + "-right")),
            SideTask.Turn => !Back && Ordinal == 0 && items.Count == 3 && Arrows.All(items.Contains),
            _ => Ordinal == 0 && items.Count == 0,
        };
}

internal sealed class SideChallengeGenerator(int seed)
{
    private readonly Random random = new(seed);
    private readonly Queue<(SideTask Task, bool Left)> round = new();

    /// <summary>
    /// The next question: every kind asks the left once and the right once in a round of eight, in an order of chance,
    /// so the left is never asked much more often than the right.
    /// </summary>
    internal SideChallenge Next()
    {
        if (round.Count == 0)
        {
            var next = Enum.GetValues<SideTask>().SelectMany(task => new[] { (task, true), (task, false) }).ToArray();
            random.Shuffle(next);
            foreach (var question in next)
                round.Enqueue(question);
        }
        var (task, left) = round.Dequeue();
        return Make(task, left);
    }

    /// <summary>A question of one kind, for the views of the captures.</summary>
    internal SideChallenge Next(SideTask task, bool left) => Make(task, left);

    private SideChallenge Make(SideTask task, bool left)
    {
        switch (task)
        {
            case SideTask.Row:
                int count = random.Next(3, 6);
                int ordinal = count >= 4 && random.Next(2) == 0 ? 2 : 1;
                var pictures = SideChallenge.RowPictures.ToArray();
                random.Shuffle(pictures);
                return new(task, left, ordinal, pictures.Take(count).ToArray(), false);
            case SideTask.Pair:
                string thing = SideChallenge.Things[random.Next(SideChallenge.Things.Count)];
                var pair = new[] { thing + "-left", thing + "-right" };
                random.Shuffle(pair);
                return new(task, left, 0, pair, false);
            case SideTask.Turn:
                var arrows = SideChallenge.Arrows.ToArray();
                random.Shuffle(arrows);
                return new(task, left, 0, arrows, false);
            default:
                return new(task, left, 0, Array.Empty<string>(), random.Next(2) == 0);
        }
    }
}
