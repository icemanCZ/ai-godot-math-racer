using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The eight lessons of the card of notes, in the order of its notes (saved by number).</summary>
internal enum MusicLessonKind
{
    /// <summary>High and low: the highest and the deepest tone of the stairs, a tone up or down, the animals' voices.</summary>
    High,

    /// <summary>Up and down: three tones that rise, fall or stay, and the same tone found on the stairs.</summary>
    Steps,

    /// <summary>Loud and quiet: the big drum or the nest, and the music box found by ear.</summary>
    Loud,

    /// <summary>Fast and slow: the singing road driven slowly, fast and in time, and a song told fast or slow.</summary>
    Tempo,

    /// <summary>Knock knock: the woodpecker's rhythm tapped back, and its card found on the fence.</summary>
    Rhythm,

    /// <summary>Who plays it: each instrument told by its sound and brought to its musician.</summary>
    Band,

    /// <summary>The echo of a tune: tones and the beginnings of songs played back on the stairs.</summary>
    Echo,

    /// <summary>The great concert: a bit of everything, with at most two mistakes.</summary>
    Concert,
}

/// <summary>An instrument of the forest band, each with its musician.</summary>
internal enum Instrument
{
    /// <summary>The woodpecker's drum.</summary>
    Drum,

    /// <summary>The mouse's triangle.</summary>
    Triangle,

    /// <summary>The nightingale's flute.</summary>
    Flute,

    /// <summary>The drake's trumpet.</summary>
    Trumpet,

    /// <summary>The frog's double bass.</summary>
    Bass,
}

/// <summary>A song of the glade (saved by number: what the singing road plays).</summary>
internal enum MusicSong
{
    /// <summary>A lullaby, slow.</summary>
    Lullaby,

    /// <summary>Bedřich's polka, fast.</summary>
    Polka,

    /// <summary>Brother John (Bratře Kubo).</summary>
    Kubo,

    /// <summary>Twinkle, twinkle, little star.</summary>
    Star,

    /// <summary>The ode to joy.</summary>
    Joy,

    /// <summary>The cuckoo's call, sol and mi.</summary>
    Cuckoo,
}

/// <summary>An animal whose voice is high or low, in the lesson of high and low.</summary>
internal enum SingingAnimal
{
    Mouse,
    Chick,
    Bird,
    Cow,
    Bear,
    Frog,
}

/// <summary>Which way three tones go.</summary>
internal enum ToneWay
{
    Up,
    Down,
    Same,
}

/// <summary>How fast the singing road plays its song.</summary>
internal enum TempoBand
{
    /// <summary>Between the bands, or not on the road.</summary>
    None,

    /// <summary>Slowly, like a tortoise.</summary>
    Slow,

    /// <summary>Just right, with Bedřich's claps.</summary>
    Middle,

    /// <summary>Fast, like a hare.</summary>
    Fast,
}

/// <summary>Where the car stops on the music glade.</summary>
internal enum MusicSpotKind
{
    None,

    /// <summary>The platform at the foot of the stairs, by the bear: low.</summary>
    Low,

    /// <summary>The platform at the top of the stairs, by the bird: high.</summary>
    High,

    /// <summary>Where the singing animals wait to be loaded, right of Bedřich.</summary>
    Animals,

    /// <summary>The tortoise of the sign of the road: slow.</summary>
    Tortoise,

    /// <summary>The hare of the sign of the road: fast.</summary>
    Hare,

    /// <summary>The nest of the blackbird's chicks: quiet.</summary>
    Nest,

    /// <summary>The big drum: loud.</summary>
    Drum,

    /// <summary>A musician of the stage (<see cref="Instrument"/> by index).</summary>
    Stage,

    /// <summary>A pad of the instrument shed (<see cref="Instrument"/> by index).</summary>
    Shed,

    /// <summary>The stump drum under the woodpecker's tree.</summary>
    Stump,

    /// <summary>A card of rhythm on the fence by the tree (0 to 2).</summary>
    Card,

    /// <summary>A bush where the music box may hide (0 to 5).</summary>
    Bush,
}

internal readonly record struct MusicSpot(MusicSpotKind Kind, int Index = 0);

/// <summary>What the trailer carries in a lesson of the glade.</summary>
internal enum MusicCargo
{
    None,

    /// <summary>A singing animal (<see cref="MusicLoad.Animal"/>).</summary>
    Animal,

    /// <summary>The chicks' music box.</summary>
    MusicBox,

    /// <summary>An instrument (<see cref="MusicLoad.Instrument"/>).</summary>
    Instrument,
}

/// <summary>What the trailer carries: its kind and what of it.</summary>
internal readonly record struct MusicLoad(
    MusicCargo Kind,
    SingingAnimal Animal = SingingAnimal.Mouse,
    Instrument Instrument = Instrument.Drum
);

/// <summary>What a task of a lesson wants.</summary>
internal enum MusicTaskKind
{
    /// <summary>Stand on the deepest bar of the stairs.</summary>
    FindLow,

    /// <summary>Stand on the highest bar of the stairs.</summary>
    FindHigh,

    /// <summary>A tone sounds (<see cref="MusicTask.Tone"/>): up to the bird if it is high, down to the bear if low.</summary>
    HighOrLow,

    /// <summary>Load <see cref="MusicTask.Animal"/> and take it up to the bird or down to the bear by its voice.</summary>
    Animal,

    /// <summary>Three tones go <see cref="MusicTask.Way"/>: drive up the stairs, down them, or stay.</summary>
    Way,

    /// <summary>A tone sounds (<see cref="MusicTask.Tone"/>): stop on the bar of the same tone.</summary>
    SameTone,

    /// <summary>The drum sounds loud or quiet (<see cref="MusicTask.Loud"/>): the big drum or the nest.</summary>
    LoudOrQuiet,

    /// <summary>The music box plays in a bush (<see cref="MusicTask.Bush"/>): find it and take it to the nest.</summary>
    MusicBox,

    /// <summary>Drive on the singing road and listen, at any speed.</summary>
    Listen,

    /// <summary>Drive on the singing road slowly, like a tortoise.</summary>
    Slow,

    /// <summary>Drive on the singing road fast, like a hare.</summary>
    Fast,

    /// <summary>Drive on the singing road in time with Bedřich's claps.</summary>
    Steady,

    /// <summary>The band plays a song fast or slow (<see cref="MusicTask.Quick"/>): stop at the hare or the tortoise.</summary>
    FastOrSlow,

    /// <summary>The woodpecker drums a rhythm (<see cref="MusicTask.Rhythm"/>): tap it back on the stump.</summary>
    Echo,

    /// <summary>The woodpecker drums one of three cards (<see cref="MusicTask.Cards"/>): stop at it.</summary>
    Card,

    /// <summary>An instrument sounds from the stage (<see cref="MusicTask.Instrument"/>): fetch it from the shed.</summary>
    Fetch,

    /// <summary>The whole band plays: stop before the musician who plays deepest.</summary>
    Lowest,

    /// <summary>The whole band plays: stop before the musician who plays highest.</summary>
    Highest,

    /// <summary>Bedřich whistles tones (<see cref="MusicTask.Tones"/>): play them back on the stairs.</summary>
    Melody,

    /// <summary>The scale: drive up the stairs from the deepest bar to the highest.</summary>
    Scale,
}

/// <summary>One task of a lesson of the music glade.</summary>
internal sealed record MusicTask(MusicTaskKind Kind)
{
    /// <summary>A bar of the stairs, 0 the deepest c to 7 the high c.</summary>
    public int Tone { get; init; }

    /// <summary>The bars of a tune, in order.</summary>
    public int[] Tones { get; init; } = Array.Empty<int>();

    /// <summary>The song a tune begins, or null for tones drawn by chance.</summary>
    public MusicSong? Song { get; init; }

    public SingingAnimal Animal { get; init; }

    public ToneWay Way { get; init; }

    public bool Loud { get; init; }

    public int Bush { get; init; }

    /// <summary>A rhythm in eighths: 2 is <i>ta</i>, 1 is half of <i>ti-ti</i>.</summary>
    public int[] Rhythm { get; init; } = Array.Empty<int>();

    /// <summary>The three cards of rhythm on the fence; <see cref="Rhythm"/> is the one drummed.</summary>
    public int[][] Cards { get; init; } = Array.Empty<int[]>();

    public int Card { get; init; }

    public Instrument Instrument { get; init; }

    /// <summary>The band plays fast (or slowly).</summary>
    public bool Quick { get; init; }

    /// <summary>The way is shown: the pad or the bar glows gold.</summary>
    public bool Gold { get; init; }
}

/// <summary>
/// The plan of the music glade of the blackbird bandmaster Bedřich (<c>docs/MUSIC_PLAN.md</c>) in the frame of its site
/// (<see cref="Valley.MusicSite"/>): X across, Y along from the road into the glade. The frame is mirrored as seen from
/// above: for one who comes in at the gate, +X is on the LEFT. The singing road runs round the glade inside the fence;
/// within it the tone stairs climb from the gate side to the far side, the stage with the forest band is on the left,
/// the nest at its near end and the big drum at its far end, the instrument shed on the right and beyond it the
/// woodpecker's stump and the three cards of rhythm. Bedřich, the singing animals and the sign of the tortoise and the
/// hare wait between the fence and the road by the gate, and six bushes may hide the music box.
/// </summary>
internal static class MusicPlans
{
    // ---- The glade ----

    public const float FenceAcross = 30,
        FenceNear = 8,
        FenceFar = 72;

    public const float GateHalf = 6;

    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>Where a lesson puts the car: inside the gate, facing in.</summary>
    public static readonly Vector2 Start = new(0, 10.5f),
        StartDirection = new(0, 1);

    /// <summary>The middle of the glade, for the celebrations and the views.</summary>
    public static readonly Vector2 Middle = new(0, 40);

    /// <summary>Bedřich right of the gate (as seen coming in), by his music stand, and the stand.</summary>
    public static readonly Vector2 BandmasterSpot = new(-11.5f, 10),
        MusicStand = new(-9.2f, 10.6f),
        WoodpeckerChickSpot = new(-14, 9.6f);

    // ---- The tone stairs ----

    /// <summary>The bars of the stairs: the scale of C major, c d e f g a h c.</summary>
    public const int Bars = 8;

    /// <summary>The ramp reaches this far across; its top platform further.</summary>
    public const float RampHalf = 4.5f,
        TopHalf = 6;

    /// <summary>Along the glade: the foot platform, the bars, the top platform and the bank behind it.</summary>
    public const float FootStart = 18.8f,
        BarsStart = 23,
        BarLength = 3.5f,
        BarsEnd = BarsStart + Bars * BarLength,
        TopEnd = BarsEnd + 6,
        BackBank = 3.8f;

    /// <summary>How high the top of the stairs is over the foot (m).</summary>
    public const float Rise = 2.4f;

    /// <summary>A bank of earth falls this many metres across for each metre of height.</summary>
    public const float BankRun = 1.6f;

    /// <summary>The middle of a bar along the glade.</summary>
    public static float BarMiddle(int bar) => BarsStart + (bar + .5f) * BarLength;

    /// <summary>How long a bar is across: the deepest the whole ramp, the highest half of it, as on a xylophone.</summary>
    public static float BarHalf(int bar) => RampHalf * (1 - bar * .5f / (Bars - 1));

    /// <summary>How high the deck of the stairs is at a point along it, over its foot (0 off the ramp's length).</summary>
    public static float RampRise(float along) =>
        along <= BarsStart ? 0
        : along >= BarsEnd ? Rise
        : Rise * (along - BarsStart) / (BarsEnd - BarsStart);

    /// <summary>How far across the deck reaches at a point along it.</summary>
    public static float DeckHalf(float along) => along >= BarsEnd ? TopHalf : RampHalf;

    /// <summary>
    /// The height of the stairs over the foot at a point of the frame, with the banks of earth round them, or null off
    /// them. The deck is level across; beside it and behind the top platform the banks fall to the ground.
    /// </summary>
    public static float? StairsRise(Vector2 p)
    {
        if (p.Y < FootStart || p.Y > TopEnd + BackBank + .01f)
            return null;
        float along = Mathf.Min(p.Y, TopEnd);
        float rise = RampRise(along);
        float half = DeckHalf(along);
        float across = Mathf.Abs(p.X);
        float top = rise;
        if (p.Y > TopEnd)
            top = rise * (1 - (p.Y - TopEnd) / BackBank);
        if (across <= half)
            return top;
        float bank = top * BankRun;
        if (across > half + bank)
            return null;
        return top * (1 - (across - half) / Mathf.Max(.01f, bank));
    }

    /// <summary>The bar the car stands on, or null off the bars.</summary>
    public static int? BarAt(Vector2 p)
    {
        if (Mathf.Abs(p.X) > RampHalf || p.Y < BarsStart || p.Y >= BarsEnd)
            return null;
        return Mathf.Clamp(Mathf.FloorToInt((p.Y - BarsStart) / BarLength), 0, Bars - 1);
    }

    /// <summary>Where on the stairs a lesson puts the car: in the middle of a bar, facing up.</summary>
    public static (Vector2 Point, Vector2 Direction) OnBar(int bar) => (new Vector2(0, BarMiddle(bar)), new(0, 1));

    /// <summary>The bar in the middle of the stairs, where the lesson of up and down starts.</summary>
    public const int MiddleBar = 3;

    // ---- The singing road ----

    /// <summary>The middle line of the road: a rectangle with round corners inside the fence.</summary>
    public const float RoadAcross = 25.5f,
        RoadNear = 16,
        RoadFar = 67,
        RoadCorner = 9,
        RoadHalf = 2.5f;

    /// <summary>How far apart the grooves of a quarter note are (m): at the middle tempo, two quarters a second.</summary>
    public const float QuarterSpacing = 3.4f;

    /// <summary>The bands of speed of the singing road (m/s): below slow, between the middle ones, above fast.</summary>
    public const float SlowBelow = 4.2f,
        MiddleFrom = 5,
        MiddleTo = 8.5f,
        FastAbove = 9.7f;

    /// <summary>The speed of the middle tempo, at which a quarter note lasts half a second.</summary>
    public const float MiddleSpeed = QuarterSpacing * 2;

    /// <summary>How far a lap of a tempo task goes on the road (m), and how far the lap of listening goes.</summary>
    public const float TempoRun = 60,
        ListenRun = 40;

    /// <summary>How many of the notes of a tempo lap must sound in the band wanted.</summary>
    public const float TempoShare = .75f;

    private static readonly Vector2[] RoadLine = BuildRoad();

    /// <summary>The points of the road's middle line, half a metre apart, round from the middle of the near side.</summary>
    private static Vector2[] BuildRoad()
    {
        var corners = new (Vector2 Center, float From)[]
        {
            (new(RoadAcross - RoadCorner, RoadNear + RoadCorner), Mathf.Pi * 1.5f),
            (new(RoadAcross - RoadCorner, RoadFar - RoadCorner), 0),
            (new(-RoadAcross + RoadCorner, RoadFar - RoadCorner), Mathf.Pi * .5f),
            (new(-RoadAcross + RoadCorner, RoadNear + RoadCorner), Mathf.Pi),
        };
        var points = new List<Vector2>();
        void Line(Vector2 from, Vector2 to)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(from.DistanceTo(to) / .5f));
            for (int i = 0; i < steps; i++)
                points.Add(from.Lerp(to, i / (float)steps));
        }
        void Arc(Vector2 center, float from)
        {
            int steps = Mathf.RoundToInt(RoadCorner * Mathf.Pi / 2 / .5f);
            for (int i = 0; i < steps; i++)
            {
                float a = from + Mathf.Pi / 2 * i / steps;
                points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RoadCorner);
            }
        }
        float straightAcross = RoadAcross - RoadCorner,
            straightNear = RoadNear + RoadCorner,
            straightFar = RoadFar - RoadCorner;
        Line(new(0, RoadNear), new(straightAcross, RoadNear));
        Arc(corners[0].Center, corners[0].From);
        Line(new(RoadAcross, straightNear), new(RoadAcross, straightFar));
        Arc(corners[1].Center, corners[1].From);
        Line(new(straightAcross, RoadFar), new(-straightAcross, RoadFar));
        Arc(corners[2].Center, corners[2].From);
        Line(new(-RoadAcross, straightFar), new(-RoadAcross, straightNear));
        Arc(corners[3].Center, corners[3].From);
        Line(new(-straightAcross, RoadNear), new(0, RoadNear));
        return points.ToArray();
    }

    /// <summary>How long a lap of the road is (m).</summary>
    public static float RoadLength => RoadLine.Length * .5f;

    /// <summary>The point of the road's middle line at <paramref name="s"/> metres round it.</summary>
    public static Vector2 RoadAt(float s)
    {
        float i = Mathf.PosMod(s, RoadLength) / .5f;
        int a = Mathf.FloorToInt(i) % RoadLine.Length;
        int b = (a + 1) % RoadLine.Length;
        return RoadLine[a].Lerp(RoadLine[b], i - Mathf.Floor(i));
    }

    /// <summary>The way along the road at <paramref name="s"/>, the way the metres grow.</summary>
    public static Vector2 RoadWay(float s) => (RoadAt(s + .5f) - RoadAt(s - .5f)).Normalized();

    /// <summary>The nearest point of the road to <paramref name="p"/>: how far round it is and how far from its middle.</summary>
    public static (float S, float Off) NearestOnRoad(Vector2 p)
    {
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < RoadLine.Length; i++)
        {
            float d = RoadLine[i].DistanceSquaredTo(p);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return (best * .5f, Mathf.Sqrt(bestDistance));
    }

    /// <summary>Whether a point is on the road, with a little room either side.</summary>
    public static bool OnRoad(Vector2 p) => NearestOnRoad(p).Off <= RoadHalf + .8f;

    /// <summary>The band of a speed on the road.</summary>
    public static TempoBand BandOf(float speed) =>
        speed < SlowBelow ? TempoBand.Slow
        : speed >= MiddleFrom && speed <= MiddleTo ? TempoBand.Middle
        : speed > FastAbove ? TempoBand.Fast
        : TempoBand.None;

    /// <summary>
    /// The grooves of a song round the road: how far round each lies and which note of the song it plays. The song is
    /// laid again and again from the near side, a quarter note <see cref="QuarterSpacing"/> long, as long as a whole
    /// song still fits.
    /// </summary>
    public static (float S, int Note)[] Grooves(MusicSong song)
    {
        var notes = MusicSongs.Notes(song);
        int eighths = notes.Sum(note => note.Eighths);
        float eighth = QuarterSpacing / 2;
        float songLength = eighths * eighth;
        var grooves = new List<(float, int)>();
        // A short gap at the start, where the road crosses the way in from the gate.
        float s = 4;
        while (s + songLength <= RoadLength - 4)
        {
            float at = s;
            for (int i = 0; i < notes.Length; i++)
            {
                grooves.Add((at, i));
                at += notes[i].Eighths * eighth;
            }
            s += songLength + eighth * 2;
        }
        return grooves.ToArray();
    }

    // ---- The pads ----

    public const float PadRadius = 2.2f;

    public static readonly Vector2 LowPad = new(0, 20.9f),
        HighPad = new(0, BarsEnd + 3);

    /// <summary>Between the fence and the road by the gate: the singing animals right, the tortoise and hare left.</summary>
    public static readonly Vector2 AnimalsPad = new(-20.5f, 10.8f),
        TortoisePad = new(12, 10.8f),
        HarePad = new(20.5f, 10.8f);

    /// <summary>The nest at the near end of the stage, the big drum at its far end.</summary>
    public static readonly Vector2 NestPad = new(12.5f, 23.5f),
        DrumPad = new(12.5f, 58);

    public static Vector2 StagePad(int musician) => new(13, 31 + 4.6f * musician);

    /// <summary>Where a musician sits on the stage.</summary>
    public static Vector2 SeatOf(int musician) => new(19, 31 + 4.6f * musician);

    public static Vector2 ShedPad(int instrument) => new(-13.5f, 23 + 4.6f * instrument);

    public static readonly Vector2 StumpPad = new(-13.5f, 46.5f);

    public const int CardCount = 3;

    public static Vector2 CardPad(int card) => new(-13.5f, 51.6f + 4.6f * card);

    public const int Bushes = 6;

    public static readonly Vector2[] BushPads =
    {
        new(7.5f, 21.5f),
        new(-7.5f, 21.5f),
        new(19.5f, 26.5f),
        new(19.5f, 54),
        new(6, 61.8f),
        new(-6, 61.8f),
    };

    /// <summary>Where a bush of the music box grows: just beside its pad, away from the middle line.</summary>
    public static Vector2 BushAt(int bush)
    {
        var pad = BushPads[bush];
        return pad + new Vector2(Mathf.Sign(pad.X) * 2.6f, 0);
    }

    /// <summary>The car stopped this near a bush is at it.</summary>
    public const float BushReach = 4;

    public static Vector2 PadOf(MusicSpot spot) =>
        spot.Kind switch
        {
            MusicSpotKind.Low => LowPad,
            MusicSpotKind.High => HighPad,
            MusicSpotKind.Animals => AnimalsPad,
            MusicSpotKind.Tortoise => TortoisePad,
            MusicSpotKind.Hare => HarePad,
            MusicSpotKind.Nest => NestPad,
            MusicSpotKind.Drum => DrumPad,
            MusicSpotKind.Stage => StagePad(spot.Index),
            MusicSpotKind.Shed => ShedPad(spot.Index),
            MusicSpotKind.Stump => StumpPad,
            MusicSpotKind.Card => CardPad(spot.Index),
            MusicSpotKind.Bush => BushPads[spot.Index],
            _ => Start,
        };

    public static MusicSpot[] AllSpots()
    {
        var spots = new List<MusicSpot>
        {
            new(MusicSpotKind.Low),
            new(MusicSpotKind.High),
            new(MusicSpotKind.Animals),
            new(MusicSpotKind.Tortoise),
            new(MusicSpotKind.Hare),
            new(MusicSpotKind.Nest),
            new(MusicSpotKind.Drum),
            new(MusicSpotKind.Stump),
        };
        for (int i = 0; i < Instruments.Length; i++)
            spots.Add(new(MusicSpotKind.Stage, i));
        for (int i = 0; i < Instruments.Length; i++)
            spots.Add(new(MusicSpotKind.Shed, i));
        for (int i = 0; i < CardCount; i++)
            spots.Add(new(MusicSpotKind.Card, i));
        for (int i = 0; i < Bushes; i++)
            spots.Add(new(MusicSpotKind.Bush, i));
        return spots.ToArray();
    }

    public static bool OnPad(Vector2 pad, Vector2 p) => p.DistanceTo(pad) <= PadRadius;

    /// <summary>The pad the car is on, if any.</summary>
    public static MusicSpot SpotAt(Vector2 p)
    {
        foreach (var spot in AllSpots())
            if (OnPad(PadOf(spot), p))
                return spot;
        return default;
    }

    // ---- What sounds how ----

    public static readonly Instrument[] Instruments = Enum.GetValues<Instrument>();

    public static readonly SingingAnimal[] Animals = Enum.GetValues<SingingAnimal>();

    public static readonly MusicSong[] Songs = Enum.GetValues<MusicSong>();

    /// <summary>The song the singing road plays until a full card chooses another.</summary>
    public const MusicSong FirstRoadSong = MusicSong.Kubo;

    /// <summary>Whether an animal's voice is high (the mouse, the chick, the bird) or low (the cow, the bear, the frog).</summary>
    public static bool IsHigh(SingingAnimal animal) =>
        animal is SingingAnimal.Mouse or SingingAnimal.Chick or SingingAnimal.Bird;

    /// <summary>Whether a bar sounds high (the top three) or low (the bottom three); the middle two are neither.</summary>
    public static bool? HighTone(int bar) =>
        bar >= Bars - 3 ? true
        : bar < 3 ? false
        : null;

    /// <summary>The instrument that plays deepest, and the one that plays highest.</summary>
    public const Instrument Deepest = Instrument.Bass,
        Highest = Instrument.Triangle;

    // ---- The lessons ----

    public const int Lessons = 8;

    /// <summary>The great concert gives its note only with at most this many mistakes.</summary>
    public const int ConcertMistakes = 2;

    public const int StampCoins = 10,
        ConcertCoins = 15,
        TaskCoins = 2,
        ReplayCoins = 1;

    public static int CoinsOfStamp(MusicLessonKind kind) => kind == MusicLessonKind.Concert ? ConcertCoins : StampCoins;

    /// <summary>The car stands when slower than this (m/s) for <see cref="StopHold"/> seconds.</summary>
    public const float StopSpeed = .9f,
        StopHold = .6f;

    /// <summary>Stood this long without moving, the car stays for the way of the same tones (s).</summary>
    public const float StayHold = 3;

    /// <summary>A lesson ends when the car is this far outside the fence.</summary>
    public const float LeaveMargin = 6;

    /// <summary>A step faster than this (m/s) was the car put somewhere, not driven.</summary>
    public const float Jump = 40;

    /// <summary>How long after a tune or a rhythm the lesson waits on a car that stands before it plays it again (s).</summary>
    public const float Again = 12;

    /// <summary>How long the woodpecker waits for the next tap before the taps are judged (s).</summary>
    public const float TapWait = 2.2f;
}
