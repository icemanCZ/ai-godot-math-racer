using System;
using Godot;

namespace MathRacer.Buildings;

/// <summary>What grows in the garden and what the stalls of the market sell (saved by number, never renumbered).</summary>
internal enum MarketItem
{
    Carrot,
    Potato,
    Radish,
    Tomato,
    Cucumber,
    Pea,
    Apple,
    Pear,
    Strawberry,
    Roll,
    Milk,
}

/// <summary>Where a crop grows: under the ground (its root is eaten), above it, or on a tree.</summary>
internal enum MarketGrowth
{
    Under,
    Above,
    Tree,
}

/// <summary>The eight lessons of the market book, in the order of its stamps (saved by number), and the free play.</summary>
internal enum MarketLessonKind
{
    /// <summary>Semínko: a seed is planted and watered and grows a root, a stem, leaves and a flower.</summary>
    Seed,

    /// <summary>Čmelák: the car is a bumblebee and flies from flower to flower; a flower visited grows its fruit.</summary>
    Bee,

    /// <summary>Pod zemí a nad zemí: the harvest is sorted into crates by where it grew, then fruit and vegetables.</summary>
    Harvest,

    /// <summary>Poznej koruny: the coins into their boxes, and small coins changed for a big one.</summary>
    Coins,

    /// <summary>Zaplať přesně: a price paid with the coins of the wallet.</summary>
    Pay,

    /// <summary>Nákupní seznam: a list of pictures and dots fetched stall by stall and paid.</summary>
    List,

    /// <summary>Kolik vrátit: the hamster pays with ten (or twenty) and the child gives the change.</summary>
    Change,

    /// <summary>Můj stánek: the child's own stall, five customers, the harvest and the change.</summary>
    Stall,

    /// <summary>The free garden and market once the book is full. It has no stamp.</summary>
    Free,
}

/// <summary>A place of the yard where the car stops.</summary>
internal enum MarketSpotKind
{
    None,
    Bed,
    Well,
    Tree,
    Flower,
    Crate,
    Stall,
    Box,
    Counter,
    Own,
}

internal readonly record struct MarketSpot(MarketSpotKind Kind, int Index = 0);

/// <summary>What a task of a lesson asks; which fields of <see cref="MarketTask"/> count depends on it.</summary>
internal enum MarketTaskKind
{
    /// <summary>Plant a seed in <see cref="MarketTask.Bed"/>, fetch water from the well and water it; it grows.</summary>
    Plant,

    /// <summary>Fly to the flower <see cref="MarketTask.Flower"/>.</summary>
    Flower,

    /// <summary>Harvest <see cref="MarketTask.Item"/> and take it to its crate (of two with <see cref="MarketTask.TwoCrates"/>).</summary>
    Harvest,

    /// <summary>Take the coin <see cref="MarketTask.Coin"/> from the counter to its box.</summary>
    Sort,

    /// <summary>Take <see cref="MarketTask.Count"/> coins of <see cref="MarketTask.Coin"/> to the counter for one of <see cref="MarketTask.ToCoin"/>.</summary>
    Exchange,

    /// <summary>Buy the item of <see cref="MarketTask.Stall"/> for <see cref="MarketTask.Price"/> from <see cref="MarketTask.Wallet"/>.</summary>
    Buy,

    /// <summary>A line of the shopping list: <see cref="MarketTask.Count"/> items of a stall, each for <see cref="MarketTask.Price"/>.</summary>
    Fetch,

    /// <summary>The shopping taken to the hamster's counter.</summary>
    Deliver,

    /// <summary>Fetch the item of a stall for the hamster, who pays <see cref="MarketTask.Paid"/> for <see cref="MarketTask.Price"/>.</summary>
    Sell,

    /// <summary>A customer of the child's stall wants <see cref="MarketTask.Count"/> of <see cref="MarketTask.Item"/>.</summary>
    Customer,
}

/// <summary>One task of a lesson.</summary>
internal sealed record MarketTask(MarketTaskKind Kind)
{
    public int Bed { get; init; }

    public int Flower { get; init; }

    public MarketItem Item { get; init; }

    public bool TwoCrates { get; init; }

    public int Coin { get; init; }

    public int ToCoin { get; init; }

    public int Count { get; init; } = 1;

    public int Stall { get; init; }

    /// <summary>The price of the whole task: of one item when buying, of each item on a line of the list.</summary>
    public int Price { get; init; }

    /// <summary>The coin the hamster or a customer pays with.</summary>
    public int Paid { get; init; }

    /// <summary>The coins of the wallet given for the task, how many of each of <see cref="MarketPlans.Coins"/>.</summary>
    public int[] Wallet { get; init; } = Array.Empty<int>();

    /// <summary>Which customer comes (one of <see cref="MarketPlans.CustomerAnimals"/>).</summary>
    public int Customer { get; init; }

    /// <summary>The place wanted glows gold.</summary>
    public bool Gold { get; init; }
}

/// <summary>
/// The plan of the garden and market of the hamster stallholder (<c>docs/MARKET_PLAN.md</c>) in its own frame, X across
/// and Y along from the road (<see cref="Valley.MarketSite"/>); the frame is mirrored seen from above, so seen from the
/// gate +X is on the left. A fenced yard with a gate towards the road: on the left the garden (the well and two fruit
/// trees by the fence near the gate, six beds, a box of four flowers and three crates), on the right the market (four
/// stalls along the right fence and the child's own stall), and across the far side the boxes of the coins and the
/// hamster's stall with her counter. Also what grows where, the coins and the rewards.
/// </summary>
internal static class MarketPlans
{
    // ---- The yard ----

    /// <summary>Half the width of the yard inside its fence, and its near (gate) and far sides.</summary>
    public const float FenceAcross = 30,
        FenceNear = 8,
        FenceFar = 58;

    /// <summary>Half the width of the gate.</summary>
    public const float GateHalf = 7;

    /// <summary>Half the size of a pad; a car is 1.85 × 3.1 m.</summary>
    public static readonly Vector2 PadHalf = new(2.2f, 2.2f);

    /// <summary>Half the size of the narrow pads of the coin boxes.</summary>
    public static readonly Vector2 BoxPadHalf = new(1.8f, 2.2f);

    /// <summary>The well by the near fence and the pad before it, where the barrel is filled.</summary>
    public static readonly Vector2 Well = new(8.5f, 12),
        WellPad = new(8.5f, 17);

    /// <summary>The apple tree and the pear tree by the near fence, and the pads under them.</summary>
    public const int Trees = 2;

    public static Vector2 TreeAt(int tree) => new(17 + tree * 8.5f, 11.6f);

    public static Vector2 TreePad(int tree) => new(17 + tree * 8.5f, 17);

    public static MarketItem TreeCrop(int tree) => tree == 0 ? MarketItem.Apple : MarketItem.Pear;

    /// <summary>The six beds in two rows of three, the first row nearer to the gate.</summary>
    public const int Beds = 6;

    public static Vector2 BedPad(int bed) => new(10 + (bed % 3) * 7.5f, 25 + (bed / 3) * 7.5f);

    /// <summary>What grows in each bed: the carrot, the potato and the radish in front, the tomato, the cucumber and the pea behind.</summary>
    public static MarketItem BedCrop(int bed) => (MarketItem)Mathf.Clamp(bed, 0, Beds - 1);

    public static int BedOf(MarketItem item) => item <= MarketItem.Pea ? (int)item : -1;

    public static int TreeOf(MarketItem item) =>
        item switch
        {
            MarketItem.Apple => 0,
            MarketItem.Pear => 1,
            _ => -1,
        };

    /// <summary>The four flowers in their box, the pads before them.</summary>
    public const int Flowers = 4;

    public static Vector2 FlowerPad(int flower) => new(7.5f + flower * 6.5f, 41);

    public static Vector2 FlowerAt(int flower) => new(7.5f + flower * 6.5f, 45.2f);

    /// <summary>The colour of each flower, its name's number in the texts, and the fruit that grows from it.</summary>
    public static readonly string[] FlowerHex = { "f59ac0", "f7d93a", "9a5ad0", "fbfbf7" };

    public static MarketItem FlowerFruit(int flower) =>
        flower switch
        {
            0 => MarketItem.Apple,
            1 => MarketItem.Tomato,
            2 => MarketItem.Pea,
            _ => MarketItem.Strawberry,
        };

    /// <summary>The three crates under a roof along the far fence of the garden, and their pads.</summary>
    public const int Crates = 3;

    public static Vector2 CratePad(int crate) => new(10 + crate * 7.5f, 50.5f);

    public static Vector2 CrateAt(int crate) => new(10 + crate * 7.5f, 55.2f);

    /// <summary>The four stalls along the right fence (the vegetables, the fruit, the bread and the milk), and their pads.</summary>
    public const int Stalls = 4;

    public static Vector2 StallPad(int stall) => new(-20.5f, 16 + stall * 8);

    public static Vector2 StallAt(int stall) => new(-26.6f, 16 + stall * 8);

    public static readonly MarketItem[] StallItems =
    {
        MarketItem.Carrot,
        MarketItem.Apple,
        MarketItem.Roll,
        MarketItem.Milk,
    };

    /// <summary>Who sells at each stall: the hedgehog, the duck, the bunny and the fox.</summary>
    public static readonly RescueAnimal[] StallSellers =
    {
        RescueAnimal.Hedgehog,
        RescueAnimal.Duck,
        RescueAnimal.Bunny,
        RescueAnimal.Fox,
    };

    public static readonly string[] StallHex = { "4f9a3c", "e0433a", "e0a028", "3a74d8" };

    public static int StallOf(MarketItem item) => Array.IndexOf(StallItems, item);

    /// <summary>The child's own stall in the middle of the market, facing the gate, its pad and where a customer stands.</summary>
    public static readonly Vector2 OwnStall = new(-9.5f, 34),
        OwnPad = new(-9.5f, 28.5f),
        CustomerAt = new(-13.4f, 29.5f);

    /// <summary>The customers of the child's stall, one after another.</summary>
    public static readonly RescueAnimal[] CustomerAnimals =
    {
        RescueAnimal.Bunny,
        RescueAnimal.Hedgehog,
        RescueAnimal.Duck,
        RescueAnimal.Fox,
    };

    /// <summary>The five boxes of the coins along the far fence of the market, from the smallest coin, and their pads.</summary>
    public static readonly int[] Coins = { 1, 2, 5, 10, 20 };

    public static int CoinIndex(int value) => Array.IndexOf(Coins, value);

    public static Vector2 BoxPad(int box) => new(-9 - box * 4.4f, 50.5f);

    public static Vector2 BoxAt(int box) => new(-9 - box * 4.4f, 55);

    /// <summary>The hamster's stall in the middle of the far side, where she stands, her counter and where her pup waits.</summary>
    public static readonly Vector2 HamsterStall = new(0, 54.8f),
        GrocerSpot = new(0, 51.6f),
        CounterPad = new(0, 46.5f),
        PupSpot = new(3.2f, 52.4f);

    /// <summary>Where a lesson puts the car: inside the gate, facing the hamster.</summary>
    public static readonly Vector2 Start = new(0, 12.5f);

    public static readonly Vector2 StartDirection = new(0, 1);

    /// <summary>The ground the yard and its gate take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    /// <summary>Whether a point of the frame is inside the fence.</summary>
    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    public static bool OnPad(Vector2 pad, Vector2 p, Vector2 half)
    {
        var d = p - pad;
        return Mathf.Abs(d.X) <= half.X && Mathf.Abs(d.Y) <= half.Y;
    }

    public static bool OnPad(Vector2 pad, Vector2 p) => OnPad(pad, p, PadHalf);

    /// <summary>Where a spot is in the frame, and how big its pad is.</summary>
    public static Vector2 PadOf(MarketSpot spot) =>
        spot.Kind switch
        {
            MarketSpotKind.Bed => BedPad(spot.Index),
            MarketSpotKind.Well => WellPad,
            MarketSpotKind.Tree => TreePad(spot.Index),
            MarketSpotKind.Flower => FlowerPad(spot.Index),
            MarketSpotKind.Crate => CratePad(spot.Index),
            MarketSpotKind.Stall => StallPad(spot.Index),
            MarketSpotKind.Box => BoxPad(spot.Index),
            MarketSpotKind.Counter => CounterPad,
            MarketSpotKind.Own => OwnPad,
            _ => Start,
        };

    public static Vector2 HalfOf(MarketSpot spot) => spot.Kind == MarketSpotKind.Box ? BoxPadHalf : PadHalf;

    /// <summary>Every spot of the yard, in a fixed order.</summary>
    public static MarketSpot[] AllSpots()
    {
        var spots = new System.Collections.Generic.List<MarketSpot> { new(MarketSpotKind.Well) };
        for (int i = 0; i < Trees; i++)
            spots.Add(new(MarketSpotKind.Tree, i));
        for (int i = 0; i < Beds; i++)
            spots.Add(new(MarketSpotKind.Bed, i));
        for (int i = 0; i < Flowers; i++)
            spots.Add(new(MarketSpotKind.Flower, i));
        for (int i = 0; i < Crates; i++)
            spots.Add(new(MarketSpotKind.Crate, i));
        for (int i = 0; i < Stalls; i++)
            spots.Add(new(MarketSpotKind.Stall, i));
        for (int i = 0; i < Coins.Length; i++)
            spots.Add(new(MarketSpotKind.Box, i));
        spots.Add(new(MarketSpotKind.Counter));
        spots.Add(new(MarketSpotKind.Own));
        return spots.ToArray();
    }

    // ---- What grows where ----

    public static MarketGrowth Growth(MarketItem item) =>
        item switch
        {
            MarketItem.Carrot or MarketItem.Potato or MarketItem.Radish => MarketGrowth.Under,
            MarketItem.Apple or MarketItem.Pear => MarketGrowth.Tree,
            _ => MarketGrowth.Above,
        };

    /// <summary>Fruit, as a first class says it: what grows on a tree or a bush and is sweet.</summary>
    public static bool IsFruit(MarketItem item) => item is MarketItem.Apple or MarketItem.Pear or MarketItem.Strawberry;

    /// <summary>
    /// The crate an item goes into: by where it grew (roots, leaves, a tree), or with two crates the vegetables into the
    /// first and the fruit into the second.
    /// </summary>
    public static int CrateFor(MarketItem item, bool twoCrates) =>
        twoCrates ? (IsFruit(item) ? 1 : 0) : (int)Growth(item);

    /// <summary>The harvest heaped in each crate, which the customers of the child's stall buy.</summary>
    public static readonly MarketItem[] CrateItems = { MarketItem.Carrot, MarketItem.Tomato, MarketItem.Apple };

    /// <summary>What one item costs at the child's stall (Kč).</summary>
    public static int UnitPrice(MarketItem item) =>
        item switch
        {
            MarketItem.Carrot or MarketItem.Potato or MarketItem.Radish => 1,
            MarketItem.Apple or MarketItem.Pear or MarketItem.Strawberry => 3,
            _ => 2,
        };

    // ---- Driving ----

    /// <summary>Below this the car stands (m/s); it must stand for <see cref="StopHold"/> seconds.</summary>
    public const float StopSpeed = .6f,
        StopHold = .5f;

    /// <summary>While the car stands at a stall, a crate or a box, an item or a coin is loaded every this many seconds.</summary>
    public const float LoadEvery = 1.1f;

    /// <summary>A car this far beyond the yard for a second has left it.</summary>
    public const float LeaveMargin = 6;

    /// <summary>A car that moved faster than this between two steps was put there by the game, not driven (m/s).</summary>
    public const float Jump = 40;

    /// <summary>The trailer takes this many items at most, and in the free play this many of a harvest.</summary>
    public const int MaxCargo = 9,
        FreeCargo = 6;

    /// <summary>How long a part of a plant takes to grow in the first lesson (s), and its four parts.</summary>
    public const float PartEvery = 1.8f;

    public const int Parts = 4;

    /// <summary>In the free garden, how long each stage of a watered bed takes to grow (s of play).</summary>
    public const float StageEvery = 45;

    /// <summary>The stages of a bed of the free garden (saved by number).</summary>
    public const int BedEmpty = 0,
        BedDry = 1,
        BedSprout = 2,
        BedFlower = 3,
        BedRipe = 4;

    /// <summary>A ripe bed of the free garden gives this many items.</summary>
    public const int HarvestCount = 3;

    // ---- The lessons ----

    /// <summary>The number of lessons and of stamps of the book (the free play has none).</summary>
    public const int Lessons = 8;

    /// <summary>The child's stall gives its stamp with at most this many mistakes.</summary>
    public const int StallMistakes = 2;

    /// <summary>The till of the hamster and of the child's stall: how many of each coin, enough for any change.</summary>
    public static int[] Till() => new[] { 9, 9, 3, 2, 0 };

    // ---- The decorations of the child's stall, bought with koruny ----

    public static readonly int[] DecorPrices = { 5, 10, 20 };

    public const int Decors = 3;

    /// <summary>A save keeps at most this many of a coin in the wallet.</summary>
    public const int MaxCoins = 99;

    // ---- Coins of the game ----

    /// <summary>A lesson's first stamp pays its coins, the child's stall its most; a task done at the first try pays its own.</summary>
    public const int StampCoins = 10,
        StallCoins = 15,
        TaskCoins = 2,
        ReplayCoins = 1;

    public static int CoinsOfStamp(MarketLessonKind kind) => kind == MarketLessonKind.Stall ? StallCoins : StampCoins;
}
