using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The tasks of each lesson of the music glade (<c>docs/MUSIC_PLAN.md</c>), drawn from a seed: which tones, animals,
/// ways, bushes, rhythms, cards, instruments and songs a lesson asks for. The seed is the game's and the number of the
/// lesson's attempt, so a lesson driven again asks differently. The first task of a kind shows the way (it glows gold);
/// the great concert never does.
/// </summary>
internal static class MusicRules
{
    public static MusicTask[] Tasks(MusicLessonKind kind, int seed)
    {
        var random = new Random(seed);
        return kind switch
        {
            MusicLessonKind.High => High(random),
            MusicLessonKind.Steps => Steps(random),
            MusicLessonKind.Loud => Loud(random),
            MusicLessonKind.Tempo => Tempo(random),
            MusicLessonKind.Rhythm => Rhythm(random),
            MusicLessonKind.Band => Band(random),
            MusicLessonKind.Echo => Echo(random),
            _ => Concert(random),
        };
    }

    private static T[] Shuffled<T>(IEnumerable<T> items, Random random) =>
        items.OrderBy(_ => random.Next()).ToArray();

    /// <summary>Booleans with as many true as false (one more of either when odd), shuffled.</summary>
    private static bool[] Mixed(int count, Random random)
    {
        bool flip = random.Next(2) == 0;
        return Shuffled(Enumerable.Range(0, count).Select(i => i % 2 == 0 != flip), random);
    }

    private static MusicTask[] High(Random random)
    {
        var tasks = new List<MusicTask>
        {
            new(MusicTaskKind.FindLow) { Gold = true },
            new(MusicTaskKind.FindHigh) { Gold = true },
        };
        var high = Mixed(3, random);
        for (int i = 0; i < high.Length; i++)
            tasks.Add(
                new(MusicTaskKind.HighOrLow) { Tone = high[i] ? 5 + random.Next(3) : random.Next(3), Gold = i == 0 }
            );
        var animals = Shuffled(MusicPlans.Animals.Where(MusicPlans.IsHigh), random)
            .Take(2)
            .Concat(Shuffled(MusicPlans.Animals.Where(animal => !MusicPlans.IsHigh(animal)), random).Take(2));
        int n = 0;
        foreach (var animal in Shuffled(animals, random))
            tasks.Add(new(MusicTaskKind.Animal) { Animal = animal, Gold = n++ == 0 });
        return tasks.ToArray();
    }

    private static MusicTask[] Steps(Random random)
    {
        var tasks = new List<MusicTask>();
        int n = 0;
        foreach (var way in Shuffled(new[] { ToneWay.Up, ToneWay.Down, ToneWay.Same }, random))
            tasks.Add(
                new(MusicTaskKind.Way)
                {
                    Way = way,
                    Tones = MusicTheory.TonesGoing(way, random),
                    Gold = n++ == 0,
                }
            );
        n = 0;
        foreach (int tone in Shuffled(Enumerable.Range(1, MusicPlans.Bars - 2), random).Take(3))
            tasks.Add(new(MusicTaskKind.SameTone) { Tone = tone, Gold = n++ == 0 });
        return tasks.ToArray();
    }

    private static MusicTask[] Loud(Random random)
    {
        var tasks = new List<MusicTask>();
        var loud = Mixed(3, random);
        for (int i = 0; i < loud.Length; i++)
            tasks.Add(new(MusicTaskKind.LoudOrQuiet) { Loud = loud[i], Gold = i == 0 });
        int n = 0;
        foreach (int bush in Shuffled(Enumerable.Range(0, MusicPlans.Bushes), random).Take(3))
            tasks.Add(new(MusicTaskKind.MusicBox) { Bush = bush, Gold = n++ == 0 });
        return tasks.ToArray();
    }

    private static MusicTask[] Tempo(Random random)
    {
        var tasks = new List<MusicTask>
        {
            new(MusicTaskKind.Listen) { Song = MusicSong.Star },
            new(MusicTaskKind.Slow) { Song = MusicSong.Lullaby },
            new(MusicTaskKind.Fast) { Song = MusicSong.Polka },
            new(MusicTaskKind.Steady) { Song = MusicSong.Kubo },
        };
        var quick = Mixed(2, random);
        for (int i = 0; i < quick.Length; i++)
            tasks.Add(
                new(MusicTaskKind.FastOrSlow)
                {
                    Quick = quick[i],
                    Song = quick[i] ? MusicSong.Polka : MusicSong.Lullaby,
                    Gold = i == 0,
                }
            );
        return tasks.ToArray();
    }

    private static int[] Pick(int[][] rhythms, Random random) => rhythms[random.Next(rhythms.Length)];

    private static MusicTask[] Rhythm(Random random)
    {
        var tasks = new List<MusicTask>
        {
            new(MusicTaskKind.Echo) { Rhythm = MusicTheory.Even[0], Gold = true },
        };
        foreach (var rhythm in Shuffled(MusicTheory.WithTiTi, random).Take(2))
            tasks.Add(new(MusicTaskKind.Echo) { Rhythm = rhythm });
        tasks.Add(new(MusicTaskKind.Echo) { Rhythm = Pick(MusicTheory.Long, random) });
        for (int i = 0; i < 2; i++)
            tasks.Add(CardTask(random, i == 0));
        return tasks.ToArray();
    }

    /// <summary>Three different cards of rhythm and the one the woodpecker drums.</summary>
    private static MusicTask CardTask(Random random, bool gold)
    {
        var cards = Shuffled(MusicTheory.Cards, random).Take(MusicPlans.CardCount).ToArray();
        int card = random.Next(cards.Length);
        return new MusicTask(MusicTaskKind.Card)
        {
            Cards = cards,
            Card = card,
            Rhythm = cards[card],
            Gold = gold,
        };
    }

    private static MusicTask[] Band(Random random)
    {
        var tasks = new List<MusicTask>();
        int n = 0;
        foreach (var instrument in Shuffled(MusicPlans.Instruments, random))
            tasks.Add(new(MusicTaskKind.Fetch) { Instrument = instrument, Gold = n++ == 0 });
        var ends = Shuffled(new[] { MusicTaskKind.Lowest, MusicTaskKind.Highest }, random);
        tasks.Add(new(ends[0]) { Gold = true });
        tasks.Add(new(ends[1]));
        return tasks.ToArray();
    }

    /// <summary><paramref name="count"/> tones of the stairs, no two following ones the same.</summary>
    private static int[] RandomTune(int count, Random random)
    {
        var tones = new int[count];
        for (int i = 0; i < count; i++)
        {
            do
                tones[i] = random.Next(MusicPlans.Bars);
            while (i > 0 && (tones[i] == tones[i - 1] || Math.Abs(tones[i] - tones[i - 1]) > 4));
        }
        return tones;
    }

    private static MusicTask[] Echo(Random random)
    {
        var tasks = new List<MusicTask>();
        for (int count = 2; count <= 4; count++)
            tasks.Add(new(MusicTaskKind.Melody) { Tones = RandomTune(count, random), Gold = count == 2 });
        foreach (var song in Shuffled(MusicSongs.Echoed, random).Take(2))
            tasks.Add(
                new(MusicTaskKind.Melody)
                {
                    Song = song,
                    Tones = MusicSongs.Beginning(song),
                    Gold = true,
                }
            );
        return tasks.ToArray();
    }

    private static MusicTask[] Concert(Random random)
    {
        var song = MusicSongs.Echoed[random.Next(MusicSongs.Echoed.Length)];
        var tasks = new List<MusicTask>();
        foreach (var instrument in Shuffled(MusicPlans.Instruments, random).Take(2))
            tasks.Add(new(MusicTaskKind.Fetch) { Instrument = instrument });
        tasks.Add(new(MusicTaskKind.Scale));
        tasks.Add(new(MusicTaskKind.Slow) { Song = MusicSong.Lullaby });
        tasks.Add(new(MusicTaskKind.Fast) { Song = MusicSong.Polka });
        tasks.Add(new(MusicTaskKind.Echo) { Rhythm = Pick(MusicTheory.WithTiTi, random) });
        tasks.Add(new(MusicTaskKind.Melody) { Song = song, Tones = MusicSongs.Beginning(song) });
        return tasks.ToArray();
    }
}
