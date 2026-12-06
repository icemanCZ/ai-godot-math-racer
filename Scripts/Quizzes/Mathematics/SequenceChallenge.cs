using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace MathRacer.Quizzes;

/// <summary>
/// Filling in a row of numbers from 0 to 10 that go up or down by one or by two, such as "2, 4, ?, 8, ?". One or two
/// of its <see cref="Length"/> numbers are missing; each of the three choices fills every gap at once, and a button
/// shows the numbers it puts in (<see cref="Label"/>) and reads the whole row with them (<see cref="Spoken"/>).
/// </summary>
public sealed record SequenceChallenge(
    int Start,
    int Step,
    IReadOnlyList<int> Gaps,
    IReadOnlyList<IReadOnlyList<int>> Options
) : ISignChallenge
{
    public const int Length = 5;
    public const int Largest = 10;
    public const int OptionCount = 3;

    private static readonly IReadOnlyList<int> OptionIndices = Array.AsReadOnly(new[] { 0, 1, 2 });

    [JsonIgnore]
    public IReadOnlyList<int> Choices => OptionIndices;

    [JsonIgnore]
    public string Expression =>
        string.Join(",  ", Enumerable.Range(0, Length).Select(i => Gaps.Contains(i) ? "?" : Term(i).ToString()));

    /// <summary>The numbers that belong in the gaps, from the left.</summary>
    [JsonIgnore]
    public IReadOnlyList<int> Answer => Gaps.Select(Term).ToArray();

    public int Term(int index) => Start + index * Step;

    public bool Accepts(int choice) =>
        choice >= 0 && choice < Options.Count && Options[choice].SequenceEqual(Gaps.Select(Term));

    public string Label(int choice) => string.Join(", ", Options[choice]);

    /// <summary>The whole row with the numbers of a choice put in, such as "2, 4, 6, 8, 10", right or wrong.</summary>
    public string Spoken(int choice)
    {
        var filled = Enumerable.Range(0, Length).Select(Term).ToArray();
        for (int i = 0; i < Gaps.Count; i++)
            filled[Gaps[i]] = Options[choice][i];
        return string.Join(", ", filled);
    }

    internal bool IsValid() =>
        Step is -2 or -1 or 1 or 2
        && Enumerable.Range(0, Length).All(i => Term(i) is >= 0 and <= Largest)
        && Gaps is { Count: >= 1 and <= 2 }
        && Gaps.All(gap => gap is >= 0 and < Length)
        && Gaps.Zip(Gaps.Skip(1)).All(pair => pair.First < pair.Second)
        && Options is { Count: OptionCount }
        && Options.All(IsSoundOption)
        && Options.Select(option => string.Join(",", option)).Distinct().Count() == OptionCount
        && Choices.Count(Accepts) == 1;

    private bool IsSoundOption(IReadOnlyList<int> option) =>
        option != null && option.Count == Gaps.Count && option.All(n => n is >= 0 and <= Largest);
}

internal sealed class SequenceChallengeGenerator(int seed)
{
    private readonly Random random = new(seed);

    internal SequenceChallenge Next()
    {
        int size = random.Next(1, 3);
        int step = random.Next(2) == 0 ? size : -size;
        int span = size * (SequenceChallenge.Length - 1);
        // The row stays between 0 and 10: one going down starts at the top of the same range.
        int start = random.Next(0, SequenceChallenge.Largest - span + 1) + (step < 0 ? span : 0);
        int[] gaps = Enumerable
            .Range(0, SequenceChallenge.Length)
            .OrderBy(_ => random.Next())
            .Take(random.Next(1, 3))
            .Order()
            .ToArray();
        int[] answer = gaps.Select(gap => start + gap * step).ToArray();
        var wrong = Mistakes(answer, step)
            .Where(option => option.All(n => n is >= 0 and <= SequenceChallenge.Largest))
            .Where(option => !option.SequenceEqual(answer) && option.Distinct().Count() == option.Length)
            .DistinctBy(option => string.Join(",", option))
            .OrderBy(_ => random.Next())
            .Take(SequenceChallenge.OptionCount - 1);
        var options = wrong.ToList();
        options.Insert(random.Next(options.Count + 1), answer);
        return new(start, step, gaps, options.Select(option => (IReadOnlyList<int>)option).ToArray());
    }

    /// <summary>
    /// The mistakes a child makes: a number or two too few or too many, the gaps swapped, the wrong step.
    /// </summary>
    private static IEnumerable<int[]> Mistakes(int[] answer, int step)
    {
        if (answer.Length == 1)
        {
            foreach (int offset in new[] { -2, -1, 1, 2 })
                yield return new[] { answer[0] + offset };
            yield break;
        }
        int a = answer[0];
        int b = answer[1];
        yield return new[] { b, a };
        yield return new[] { a + 1, b + 1 };
        yield return new[] { a - 1, b - 1 };
        yield return new[] { a, b + 1 };
        yield return new[] { a, b - 1 };
        yield return new[] { a + 1, b };
        yield return new[] { a - 1, b };
        // The other step: going by two where the row goes by one, or by one where it goes by two.
        int other = Math.Sign(step) * (Math.Abs(step) == 1 ? 2 : 1);
        yield return new[] { a, a + other * (b - a) / step };
    }
}
