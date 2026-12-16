using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// What the music glade (<c>docs/MUSIC_PLAN.md</c>) knows of music, without a scene: the rhythms of the woodpecker in
/// the rhythmic syllables of the school, <i>ta</i> (two eighths) and <i>ti-ti</i> (two of one eighth), how long they and
/// a tune last, and how a child's taps are judged against a rhythm. The taps are judged without their tempo, since a
/// child of six does not hit a beat to the hundredth of a second: the number of taps must be right, and each gap that
/// should be short (a <i>ti</i>) must be clearly shorter than each gap that should be long (a <i>ta</i>), at most
/// <see cref="ShortShare"/> of it. A rhythm of equal beats must be tapped evenly.
/// </summary>
internal static class MusicTheory
{
    /// <summary>A short gap is at most this share of a long one.</summary>
    public const float ShortShare = .7f;

    /// <summary>The longest gap of a rhythm of equal beats is at most this many times its shortest.</summary>
    public const float EvenSpread = 1.9f;

    /// <summary>Gaps shorter than this are a key held down twice, longer ones a rhythm given up (s).</summary>
    public const float ShortestGap = .07f,
        LongestGap = 2.5f;

    /// <summary>How long an eighth lasts when the woodpecker drums (s).</summary>
    public const float Eighth = .3f;

    /// <summary>How long a tone of a tune that Bedřich whistles lasts, with its gap (s).</summary>
    public const float ToneStep = .48f;

    /// <summary>The first rhythms: four (or three) equal beats.</summary>
    public static readonly int[][] Even = { new[] { 2, 2, 2, 2 }, new[] { 2, 2, 2 } };

    /// <summary>Four beats with one <i>ti-ti</i>.</summary>
    public static readonly int[][] WithTiTi =
    {
        new[] { 2, 2, 1, 1, 2 },
        new[] { 1, 1, 2, 2, 2 },
        new[] { 2, 1, 1, 2, 2 },
        new[] { 2, 2, 2, 1, 1 },
    };

    /// <summary>Longer rhythms of four to six beats.</summary>
    public static readonly int[][] Long =
    {
        new[] { 2, 1, 1, 2, 1, 1, 2 },
        new[] { 1, 1, 1, 1, 2, 2 },
        new[] { 2, 2, 1, 1, 1, 1, 2 },
        new[] { 1, 1, 2, 1, 1, 2, 2 },
    };

    /// <summary>The cards of rhythm on the fence: each a rhythm of four beats that sounds unlike the others.</summary>
    public static readonly int[][] Cards =
    {
        new[] { 2, 2, 2, 2 },
        new[] { 1, 1, 2, 2, 2 },
        new[] { 2, 2, 1, 1, 2 },
        new[] { 1, 1, 1, 1, 2, 2 },
        new[] { 2, 1, 1, 1, 1, 2 },
    };

    /// <summary>When each beat of a rhythm sounds, from its start (s).</summary>
    public static float[] Times(int[] rhythm, float eighth = Eighth)
    {
        var times = new float[rhythm.Length];
        float at = 0;
        for (int i = 0; i < rhythm.Length; i++)
        {
            times[i] = at;
            at += rhythm[i] * eighth;
        }
        return times;
    }

    /// <summary>How long a rhythm lasts, its last beat included (s).</summary>
    public static float Length(int[] rhythm, float eighth = Eighth) => rhythm.Sum() * eighth;

    /// <summary>How long a tune of <paramref name="tones"/> tones lasts (s).</summary>
    public static float TuneLength(int tones) => tones * ToneStep;

    /// <summary>Whether the taps at <paramref name="taps"/> (s) play <paramref name="rhythm"/>.</summary>
    public static bool Matches(int[] rhythm, IReadOnlyList<float> taps)
    {
        if (taps.Count != rhythm.Length)
            return false;
        if (rhythm.Length < 2)
            return true;
        var gaps = new float[rhythm.Length - 1];
        for (int i = 0; i < gaps.Length; i++)
            gaps[i] = taps[i + 1] - taps[i];
        if (gaps.Any(gap => gap < ShortestGap || gap > LongestGap))
            return false;
        var shorts = gaps.Where((_, i) => rhythm[i] == 1).ToArray();
        var longs = gaps.Where((_, i) => rhythm[i] == 2).ToArray();
        if (shorts.Length > 0 && longs.Length > 0)
            return shorts.Max() <= longs.Min() * ShortShare;
        return gaps.Max() <= gaps.Min() * EvenSpread;
    }

    /// <summary>How a rhythm sounds as the gaps between its taps: two rhythms that sound alike have the same.</summary>
    public static string Sound(int[] rhythm) => string.Join(",", rhythm.Take(rhythm.Length - 1));

    /// <summary>Whether a tune goes up, down or stays: its last tone against its first.</summary>
    public static ToneWay WayOf(int[] tones) =>
        tones[^1] > tones[0] ? ToneWay.Up
        : tones[^1] < tones[0] ? ToneWay.Down
        : ToneWay.Same;

    /// <summary>Three tones that go <paramref name="way"/>, starting near the middle bar.</summary>
    public static int[] TonesGoing(ToneWay way, Random random)
    {
        int start = 2 + random.Next(4);
        return way switch
        {
            ToneWay.Up => new[] { start - 2, start, start + 2 }.Select(Fit).ToArray(),
            ToneWay.Down => new[] { start + 2, start, start - 2 }.Select(Fit).ToArray(),
            _ => new[] { start, start, start },
        };
    }

    private static int Fit(int tone) => Math.Clamp(tone, 0, MusicPlans.Bars - 1);
}
