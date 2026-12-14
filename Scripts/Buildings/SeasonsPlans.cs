using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The eight lessons of the calendar of the year, in the order of its stamps (saved by number).</summary>
internal enum SeasonsLessonKind
{
    /// <summary>The four gardens: each quarter visited, then things of the year's basket brought to their season.</summary>
    Gardens,

    /// <summary>The wheel of the year: what comes after and before, a whole round, the missing season of a strip.</summary>
    Wheel,

    /// <summary>The tree all year: a job for the tree in each season, then its four looks put in order.</summary>
    Tree,

    /// <summary>The animals in winter: each taken where it sees the winter through, then the spring brings them back.</summary>
    Animals,

    /// <summary>The weather: its signs written on the board, warm and cold found with a thermometer, a kite in the wind.</summary>
    Weather,

    /// <summary>Hajánek dressed for the weather from the wardrobe.</summary>
    Dress,

    /// <summary>The week: the street of seven houses, tomorrow and yesterday, counting days, the school days.</summary>
    Week,

    /// <summary>The great year: a bit of everything round the year, with at most two mistakes.</summary>
    Year,
}

/// <summary>A season of the year, in its order; a quarter of the wheel is one of them.</summary>
internal enum Season
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

/// <summary>The season of the whole valley that a full calendar lets the child choose (saved by number).</summary>
internal enum ValleySeason
{
    /// <summary>The valley as it always was, in its green summer.</summary>
    Summer,
    Spring,
    Autumn,
    Winter,
}

/// <summary>A thing of the year's basket: each belongs to one season only.</summary>
internal enum YearThing
{
    Snowdrop,
    EasterEgg,
    Chick,
    Strawberries,
    IceCream,
    Bucket,
    Kite,
    Pumpkin,
    Chestnuts,
    Sled,
    Snowman,
    ChristmasTree,
}

/// <summary>What the trailer carries in a lesson of the wheel of the year.</summary>
internal enum SeasonsCargo
{
    None,

    /// <summary>A thing of the year's basket (<see cref="SeasonsLoad.Thing"/>).</summary>
    Thing,

    /// <summary>A bird box for the tree in spring.</summary>
    BirdBox,

    /// <summary>Apples shaken from the tree in summer.</summary>
    Apples,

    /// <summary>Leaves raked in autumn (<see cref="SeasonsLoad.Count"/> heaps).</summary>
    Leaves,

    /// <summary>Seeds for the feeder in winter.</summary>
    Seeds,

    /// <summary>An animal going to its winter place (<see cref="SeasonsLoad.Animal"/>).</summary>
    Animal,

    /// <summary>The thermometer, whose column shows how warm the quarter is.</summary>
    Thermometer,

    /// <summary>The kite, which flies while the wind blows.</summary>
    Kite,

    /// <summary>Clothes for Hajánek (<see cref="SeasonsLoad.Clothes"/>).</summary>
    Clothes,

    /// <summary>Hajánek's schoolbag.</summary>
    Schoolbag,
}

/// <summary>An animal that gets ready for the winter.</summary>
internal enum WinterAnimal
{
    Hedgehog,
    Frog,
    Swallow,
    Stork,
    Deer,
    Hare,
    Tit,
}

/// <summary>Where an animal sees the winter through.</summary>
internal enum WinterPlace
{
    /// <summary>Under the heap of leaves by the tree: it sleeps.</summary>
    Leaves,

    /// <summary>In the mud under the frozen pond: it sleeps.</summary>
    Pond,

    /// <summary>Through the south gate, away to the warm lands: it flies off.</summary>
    South,

    /// <summary>By the deer feeder of the winter quarter: it stays and is fed.</summary>
    Feeder,

    /// <summary>By the bird feeder on the tree: it stays and is fed.</summary>
    BirdFeeder,
}

/// <summary>A weather of the board (<see cref="SeasonsSpotKind.Board"/>, in this order).</summary>
internal enum SkyWeather
{
    Sun,
    Rain,
    Wind,
    Storm,
    Snow,
}

/// <summary>The weather Hajánek goes out in, which says what he must wear.</summary>
internal enum DressWeather
{
    Frost,
    Sun,
    Rain,
    Wind,
}

/// <summary>Where a piece of clothing is worn.</summary>
internal enum ClothesSlot
{
    Head,
    Neck,
    Hands,
    Body,
    Legs,
    Feet,
}

/// <summary>A piece of clothing of the wardrobe.</summary>
internal enum Clothes
{
    WinterHat,
    Scarf,
    Mittens,
    WinterJacket,
    SnowBoots,
    Cap,
    TShirt,
    Shorts,
    Sandals,
    Raincoat,
    Umbrella,
    Wellies,
    Joggers,
    Hoodie,
    Trainers,
    Beanie,
}

/// <summary>What the trailer carries: its kind and what of it.</summary>
internal readonly record struct SeasonsLoad(
    SeasonsCargo Kind,
    YearThing Thing = YearThing.Snowdrop,
    WinterAnimal Animal = WinterAnimal.Hedgehog,
    int Count = 0,
    Clothes[]? Clothes = null
)
{
    public Clothes[] Worn => Clothes ?? Array.Empty<Buildings.Clothes>();
}

/// <summary>Where the car stops on the wheel of the year.</summary>
internal enum SeasonsSpotKind
{
    None,

    /// <summary>The year's basket by the hollow tree, where things, animals and seeds are loaded.</summary>
    Basket,

    /// <summary>Before the dormouse, by her hollow tree.</summary>
    Talk,

    /// <summary>The wardrobe, whose panel gives out clothes.</summary>
    Wardrobe,

    /// <summary>A pad of the weather board (<see cref="SkyWeather"/> by index).</summary>
    Board,

    /// <summary>The south gate in the fence, where the birds fly off.</summary>
    South,

    /// <summary>A pad under the tree of the year, one in each quarter (<see cref="Season"/> by index).</summary>
    Tree,

    /// <summary>Where Hajánek waits to be dressed, one in each quarter.</summary>
    Kit,

    /// <summary>The frozen pond of the winter quarter.</summary>
    Pond,

    /// <summary>The deer feeder of the winter quarter.</summary>
    Feeder,

    /// <summary>A house of the week's street, 0 Monday to 6 Sunday.</summary>
    Day,
}

internal readonly record struct SeasonsSpot(SeasonsSpotKind Kind, int Index = 0);

/// <summary>What a task of a lesson wants.</summary>
internal enum SeasonsTaskKind
{
    /// <summary>Drive into the quarter of <see cref="SeasonsTask.Season"/> and stop there.</summary>
    Visit,

    /// <summary>Load <see cref="SeasonsTask.Thing"/> at the basket and bring it to its quarter.</summary>
    Basket,

    /// <summary>The car stands in <see cref="SeasonsTask.From"/>: drive to the season after it.</summary>
    Next,

    /// <summary>The car stands in <see cref="SeasonsTask.From"/>: drive back to the season before it.</summary>
    Before,

    /// <summary>Drive a whole round of the ring, through the four gates of the year, the way of the arrows.</summary>
    Round,

    /// <summary>A strip of four seasons with one missing (<see cref="SeasonsTask.Gap"/>): drive to that one.</summary>
    Missing,

    /// <summary>The season's job for the tree (<see cref="SeasonsTask.Season"/>).</summary>
    TreeJob,

    /// <summary>The four looks of the tree tapped in their order in the panel.</summary>
    Order,

    /// <summary>Load <see cref="SeasonsTask.Animal"/> at the basket and bring it to its winter place.</summary>
    Animal,

    /// <summary>Drive into the spring: the animals come back.</summary>
    Spring,

    /// <summary>Write the weather of the sky (<see cref="SeasonsTask.Sky"/>) on the board.</summary>
    Sky,

    /// <summary>Find the warmest (<see cref="SeasonsTask.Warm"/>) or the coldest quarter with the thermometer.</summary>
    Thermometer,

    /// <summary>Fly the kite round the autumn quarter while the wind blows.</summary>
    Kite,

    /// <summary>Dress Hajánek for <see cref="SeasonsTask.Dress"/> from the wardrobe.</summary>
    Dress,

    /// <summary>Stop at the house of <see cref="SeasonsTask.Day"/>, starting at <see cref="SeasonsTask.FromDay"/>.</summary>
    Day,

    /// <summary>Take the schoolbag to every school day.</summary>
    School,
}

/// <summary>What a day task asks: just the house, tomorrow, yesterday, a count of days, or after Sunday.</summary>
internal enum DayAsk
{
    Walk,
    Tomorrow,
    Yesterday,
    Count,
    AfterSunday,
}

/// <summary>One task of a lesson of the wheel of the year.</summary>
internal sealed record SeasonsTask(SeasonsTaskKind Kind)
{
    public Season Season { get; init; }

    public Season From { get; init; }

    public YearThing Thing { get; init; }

    public WinterAnimal Animal { get; init; }

    public SkyWeather Sky { get; init; }

    public bool Warm { get; init; }

    public DressWeather Dress { get; init; }

    public DayAsk Ask { get; init; }

    public int Day { get; init; }

    public int FromDay { get; init; } = -1;

    /// <summary>The strip of a missing season: the first season of the four, and the place of the gap.</summary>
    public Season First { get; init; }

    public int Gap { get; init; }

    /// <summary>The four looks of the tree in the order the panel shows them.</summary>
    public Season[] Shuffled { get; init; } = Array.Empty<Season>();

    /// <summary>The way is shown: the quarter or the pad glows gold.</summary>
    public bool Gold { get; init; }

    /// <summary>The season wanted: the target of a quarter task.</summary>
    public Season Wanted =>
        Kind switch
        {
            SeasonsTaskKind.Next => SeasonsPlans.After(From),
            SeasonsTaskKind.Before => SeasonsPlans.Before(From),
            SeasonsTaskKind.Missing => (Season)(((int)First + Gap) % 4),
            SeasonsTaskKind.Basket => SeasonsPlans.SeasonOf(Thing),
            SeasonsTaskKind.Thermometer => Warm ? Season.Summer : Season.Winter,
            SeasonsTaskKind.Spring => Season.Spring,
            _ => Season,
        };
}

/// <summary>
/// The plan of the wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>) in the frame of its site
/// (<see cref="Valley.SeasonsSite"/>): X across, Y along from the road into the yard. The frame is mirrored as seen from
/// above: for one who comes in at the gate, +X is on the LEFT. In the middle of the yard the tree of the year on a low
/// hill, four quarters round it, one for each season, and a ring round them driven clockwise as seen from above, which
/// from the gate turns to the left: the spring by the gate, the summer on the left, the autumn at the far side and the
/// winter on the right. A ring takes its angles with <c>(−sin a, cos a)</c> as <see cref="ClockPlans.OnCircle"/> does
/// (<c>docs/LESSONS.md</c>, the frame of a site is mirrored). By the gate the dormouse, her hollow tree and the year's
/// basket on the right and the wardrobe on the left; the weather board along the left fence, the south gate in the
/// right one, and the week's street of seven houses across the far side.
/// </summary>
internal static class SeasonsPlans
{
    // ---- The yard ----

    public const float FenceAcross = 28,
        FenceNear = 8,
        FenceFar = 70;

    public const float GateHalf = 6;

    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>Where a lesson puts the car: inside the gate, facing in.</summary>
    public static readonly Vector2 Start = new(0, 12),
        StartDirection = new(0, 1);

    // ---- The wheel ----

    public static readonly Vector2 Middle = new(0, 39);

    /// <summary>The hill of the tree, the gardens of the quarters and the ring round them.</summary>
    public const float HillRadius = 3.2f,
        GardenOuter = 12.5f,
        RingRadius = 14.75f,
        RingHalf = 2.25f;

    public const float RingOuter = RingRadius + RingHalf;

    /// <summary>A point at <paramref name="radius"/> from the middle at <paramref name="angle"/> (0 far, clockwise).</summary>
    public static Vector2 OnCircle(float radius, float angle) =>
        Middle + new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * radius;

    /// <summary>The angle of a point round the middle, 0 to τ, clockwise from the far side.</summary>
    public static float AngleOf(Vector2 p)
    {
        var d = p - Middle;
        return Mathf.PosMod(Mathf.Atan2(-d.X, d.Y), Mathf.Tau);
    }

    /// <summary>The way of the year round the ring at an angle: clockwise seen from above.</summary>
    public static Vector2 Clockwise(float angle) => new(-Mathf.Cos(angle), -Mathf.Sin(angle));

    /// <summary>The rotation about Y that turns local +Z toward the middle's outside at an angle.</summary>
    public static float Yaw(float angle) => -angle;

    /// <summary>The middle angle of a season's quarter: the spring by the gate, then clockwise.</summary>
    public static float AngleOf(Season season) => Mathf.Pi + (int)season * Mathf.Pi / 2;

    /// <summary>The angle of the gate of the year between a season and the one after it.</summary>
    public static float GateAngle(Season season) => AngleOf(season) + Mathf.Pi / 4;

    /// <summary>The season of an angle round the middle.</summary>
    public static Season SeasonAt(float angle) =>
        (Season)(Mathf.FloorToInt(Mathf.PosMod(angle - Mathf.Pi + Mathf.Pi / 4, Mathf.Tau) / (Mathf.Pi / 2)) % 4);

    /// <summary>The quarter a point of the frame is in, or null outside the ring.</summary>
    public static Season? QuarterOf(Vector2 p)
    {
        float r = p.DistanceTo(Middle);
        if (r < HillRadius || r > RingOuter + .5f)
            return null;
        return SeasonAt(AngleOf(p));
    }

    public static Season After(Season season) => (Season)(((int)season + 1) % 4);

    public static Season Before(Season season) => (Season)(((int)season + 3) % 4);

    /// <summary>Where a lesson puts the car in a quarter: on the ring at its middle, along the year or against it.</summary>
    public static (Vector2 Point, Vector2 Direction) OnRing(Season season, bool forward = true)
    {
        float a = AngleOf(season);
        var way = Clockwise(a);
        return (OnCircle(RingRadius, a), forward ? way : -way);
    }

    // ---- The pads ----

    public const float PadRadius = 2.2f;

    /// <summary>The dormouse right of the gate (facing it), the pad before her, her hollow tree and the year's basket.</summary>
    public static readonly Vector2 DormouseSpot = new(-14, 15),
        TalkPad = new(-14, 11),
        HollowTree = new(-20, 16.5f),
        BasketAt = new(-9, 16.5f),
        BasketPad = new(-9, 12.5f),
        KitSpot = new(-17, 13);

    /// <summary>The wardrobe left of the gate and its pad.</summary>
    public static readonly Vector2 WardrobeAt = new(19.5f, 16),
        WardrobePad = new(12.5f, 14);

    /// <summary>The weather board: a pad for each weather along the left fence, the hut behind them.</summary>
    public const int Weathers = 5;

    public static Vector2 BoardPad(int weather) => new(22.5f, 27 + 6 * weather);

    public static Vector2 BoardSign(int weather) => new(26.3f, 27 + 6 * weather);

    public static readonly Vector2 WeatherHut = new(24.5f, 21);

    /// <summary>The south gate in the right fence and its pad.</summary>
    public static readonly Vector2 SouthGate = new(-FenceAcross, 39),
        SouthPad = new(-23, 39);

    /// <summary>A pad under the tree in each quarter (the hedgehog's leaves in autumn, the bird feeder in winter).</summary>
    public static Vector2 TreePad(Season season) => OnCircle(5.8f, AngleOf(season));

    /// <summary>Where Hajánek waits to be dressed in each quarter.</summary>
    public static Vector2 KitPad(Season season) => OnCircle(10.3f, AngleOf(season));

    /// <summary>The frozen pond and the deer feeder of the winter quarter.</summary>
    public static readonly Vector2 PondPad = OnCircle(9.5f, AngleOf(Season.Winter) - .62f),
        FeederPad = OnCircle(9.5f, AngleOf(Season.Winter) + .62f);

    /// <summary>The deer feeder (krmelec) beside its pad, toward the tree.</summary>
    public static readonly Vector2 Krmelec = OnCircle(6.3f, AngleOf(Season.Winter) + .72f);

    /// <summary>The houses of the week: Monday on the left as seen from the gate, Sunday on the right.</summary>
    public const int Days = 7;

    public static Vector2 HouseAt(int day) => new(21 - 7 * day, 65.5f);

    public static Vector2 DayPad(int day) => new(21 - 7 * day, 61);

    /// <summary>The leaf heaps raked in autumn, on the ring of the autumn quarter.</summary>
    public const int Heaps = 3;

    public static Vector2 HeapAt(int heap) => OnCircle(RingRadius, AngleOf(Season.Autumn) - .45f + .4f * heap);

    public const float HeapReach = 2.6f;

    public static Vector2 PadOf(SeasonsSpot spot) =>
        spot.Kind switch
        {
            SeasonsSpotKind.Basket => BasketPad,
            SeasonsSpotKind.Talk => TalkPad,
            SeasonsSpotKind.Wardrobe => WardrobePad,
            SeasonsSpotKind.Board => BoardPad(spot.Index),
            SeasonsSpotKind.South => SouthPad,
            SeasonsSpotKind.Tree => TreePad((Season)spot.Index),
            SeasonsSpotKind.Kit => KitPad((Season)spot.Index),
            SeasonsSpotKind.Pond => PondPad,
            SeasonsSpotKind.Feeder => FeederPad,
            SeasonsSpotKind.Day => DayPad(spot.Index),
            _ => Start,
        };

    /// <summary>Every spot of the yard, in a fixed order.</summary>
    public static SeasonsSpot[] AllSpots()
    {
        var spots = new List<SeasonsSpot>
        {
            new(SeasonsSpotKind.Basket),
            new(SeasonsSpotKind.Talk),
            new(SeasonsSpotKind.Wardrobe),
            new(SeasonsSpotKind.South),
            new(SeasonsSpotKind.Pond),
            new(SeasonsSpotKind.Feeder),
        };
        for (int i = 0; i < Weathers; i++)
            spots.Add(new(SeasonsSpotKind.Board, i));
        for (int i = 0; i < 4; i++)
            spots.Add(new(SeasonsSpotKind.Tree, i));
        for (int i = 0; i < 4; i++)
            spots.Add(new(SeasonsSpotKind.Kit, i));
        for (int i = 0; i < Days; i++)
            spots.Add(new(SeasonsSpotKind.Day, i));
        return spots.ToArray();
    }

    public static bool OnPad(Vector2 pad, Vector2 p) => p.DistanceTo(pad) <= PadRadius;

    // ---- What belongs where ----

    /// <summary>The season a thing of the basket belongs to.</summary>
    public static Season SeasonOf(YearThing thing) => (Season)((int)thing / 3);

    public static readonly YearThing[] Things = Enum.GetValues<YearThing>();

    /// <summary>Where an animal sees the winter through.</summary>
    public static WinterPlace PlaceOf(WinterAnimal animal) =>
        animal switch
        {
            WinterAnimal.Hedgehog => WinterPlace.Leaves,
            WinterAnimal.Frog => WinterPlace.Pond,
            WinterAnimal.Swallow or WinterAnimal.Stork => WinterPlace.South,
            WinterAnimal.Deer or WinterAnimal.Hare => WinterPlace.Feeder,
            _ => WinterPlace.BirdFeeder,
        };

    public static readonly WinterAnimal[] Animals = Enum.GetValues<WinterAnimal>();

    /// <summary>The spot of a winter place.</summary>
    public static SeasonsSpot SpotOf(WinterPlace place) =>
        place switch
        {
            WinterPlace.Leaves => new(SeasonsSpotKind.Tree, (int)Season.Autumn),
            WinterPlace.Pond => new(SeasonsSpotKind.Pond),
            WinterPlace.South => new(SeasonsSpotKind.South),
            WinterPlace.Feeder => new(SeasonsSpotKind.Feeder),
            _ => new(SeasonsSpotKind.Tree, (int)Season.Winter),
        };

    /// <summary>The winter place a spot is, or null.</summary>
    public static WinterPlace? PlaceAt(SeasonsSpot spot) =>
        spot.Kind switch
        {
            SeasonsSpotKind.Tree when spot.Index == (int)Season.Autumn => WinterPlace.Leaves,
            SeasonsSpotKind.Tree when spot.Index == (int)Season.Winter => WinterPlace.BirdFeeder,
            SeasonsSpotKind.Pond => WinterPlace.Pond,
            SeasonsSpotKind.South => WinterPlace.South,
            SeasonsSpotKind.Feeder => WinterPlace.Feeder,
            _ => null,
        };

    /// <summary>The slot of a piece of clothing.</summary>
    public static ClothesSlot SlotOf(Clothes clothes) =>
        clothes switch
        {
            Clothes.WinterHat or Clothes.Cap or Clothes.Beanie => ClothesSlot.Head,
            Clothes.Scarf => ClothesSlot.Neck,
            Clothes.Mittens or Clothes.Umbrella => ClothesSlot.Hands,
            Clothes.WinterJacket or Clothes.TShirt or Clothes.Raincoat or Clothes.Hoodie => ClothesSlot.Body,
            Clothes.Shorts or Clothes.Joggers => ClothesSlot.Legs,
            _ => ClothesSlot.Feet,
        };

    /// <summary>Whether a piece of clothing is right for a weather.</summary>
    public static bool Fits(Clothes clothes, DressWeather weather) =>
        clothes switch
        {
            Clothes.WinterHat or Clothes.Scarf or Clothes.Mittens or Clothes.WinterJacket or Clothes.SnowBoots =>
                weather == DressWeather.Frost,
            Clothes.Cap or Clothes.TShirt or Clothes.Shorts or Clothes.Sandals => weather == DressWeather.Sun,
            Clothes.Raincoat or Clothes.Umbrella or Clothes.Wellies => weather == DressWeather.Rain,
            Clothes.Joggers => weather is DressWeather.Rain or DressWeather.Wind,
            _ => weather == DressWeather.Wind,
        };

    /// <summary>What Hajánek must have on in a weather.</summary>
    public static ClothesSlot[] SlotsFor(DressWeather weather) =>
        weather switch
        {
            DressWeather.Frost =>
            [
                ClothesSlot.Head,
                ClothesSlot.Neck,
                ClothesSlot.Hands,
                ClothesSlot.Body,
                ClothesSlot.Feet,
            ],
            DressWeather.Sun => [ClothesSlot.Head, ClothesSlot.Body, ClothesSlot.Legs, ClothesSlot.Feet],
            DressWeather.Rain => [ClothesSlot.Hands, ClothesSlot.Body, ClothesSlot.Legs, ClothesSlot.Feet],
            _ => [ClothesSlot.Head, ClothesSlot.Body, ClothesSlot.Legs, ClothesSlot.Feet],
        };

    /// <summary>The quarter Hajánek goes out to in a weather.</summary>
    public static Season QuarterOf(DressWeather weather) =>
        weather switch
        {
            DressWeather.Frost => Season.Winter,
            DressWeather.Sun => Season.Summer,
            DressWeather.Rain => Season.Autumn,
            _ => Season.Spring,
        };

    public static readonly Clothes[] AllClothes = Enum.GetValues<Clothes>();

    /// <summary>At most this many pieces go on the trailer at once.</summary>
    public const int ClothesLoad = 6;

    /// <summary>The school days: Monday to Friday.</summary>
    public static bool SchoolDay(int day) => day is >= 0 and < 5;

    /// <summary>How warm a quarter is on the thermometer, 0 to 1.</summary>
    public static float WarmthOf(Season? season) =>
        season switch
        {
            Season.Spring => .55f,
            Season.Summer => .95f,
            Season.Autumn => .4f,
            Season.Winter => .08f,
            _ => .5f,
        };

    // ---- Driving ----

    public const float StopSpeed = .6f,
        StopHold = .5f;

    public const float LeaveMargin = 6;

    public const float Jump = 40;

    /// <summary>The kite must be flown this far through the autumn quarter.</summary>
    public const float KiteRun = 18;

    // ---- The lessons ----

    public const int Lessons = 8;

    public const int YearMistakes = 2;

    public const int StampCoins = 10,
        YearCoins = 15,
        TaskCoins = 2,
        ReplayCoins = 1;

    public static int CoinsOfStamp(SeasonsLessonKind kind) => kind == SeasonsLessonKind.Year ? YearCoins : StampCoins;

    /// <summary>The seasons in their order, for the strips.</summary>
    public static readonly Season[] Seasons = Enum.GetValues<Season>();

    /// <summary>Whether two lists hold the same seasons in the same order.</summary>
    public static bool SameOrder(IEnumerable<Season> a, IEnumerable<Season> b) => a.SequenceEqual(b);
}
