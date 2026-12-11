using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the market.</summary>
internal enum MarketEventKind
{
    /// <summary>A seed went into a bed.</summary>
    Planted,

    /// <summary>A bed was visited before the water: it waits for it.</summary>
    NeedWater,

    /// <summary>The barrel was filled at the well.</summary>
    Water,

    /// <summary>A bed was watered.</summary>
    Watered,

    /// <summary>A plant of the first lesson grew a part (<see cref="MarketEvent.Number"/>: 1 root, 2 stem, 3 leaves, 4 flower).</summary>
    Grew,

    /// <summary>The bumblebee visited the flower wanted.</summary>
    Pollinated,

    /// <summary>The bumblebee visited another flower.</summary>
    FlowerWrong,

    /// <summary>Something was picked from a bed or a tree.</summary>
    Harvested,

    /// <summary>The harvest went into its crate.</summary>
    Stored,

    /// <summary>The harvest does not go into that crate.</summary>
    CrateWrong,

    /// <summary>A coin (or another of them) was put on the trailer.</summary>
    CoinLoaded,

    /// <summary>A coin went into its box.</summary>
    BoxRight,

    /// <summary>A coin does not go into that box.</summary>
    BoxWrong,

    /// <summary>The small coins were changed for a big one at the counter.</summary>
    Exchanged,

    /// <summary>An item of a stall or a crate was put on the trailer.</summary>
    ItemLoaded,

    /// <summary>The car stopped at another stall, crate or bed than the one wanted.</summary>
    WrongSpot,

    /// <summary>A price waits to be paid: the dish opens with the wallet.</summary>
    PayOpen,

    /// <summary>Change waits to be given: the dish opens with the till.</summary>
    ChangeOpen,

    /// <summary>A coin was put on the dish (<see cref="MarketEvent.Number"/> is what it holds now).</summary>
    CoinPut,

    /// <summary>A coin was taken back from the dish.</summary>
    CoinBack,

    /// <summary>The dish holds more than wanted.</summary>
    TooMuch,

    /// <summary>The price was paid exactly.</summary>
    Paid,

    /// <summary>The change was given exactly.</summary>
    ChangeGiven,

    /// <summary>The shopping was given to the hamster.</summary>
    Delivered,

    /// <summary>A customer of the child's stall bought and paid (<see cref="MarketEvent.Number"/> Kč earned).</summary>
    Sold,

    /// <summary>The trailer cannot take more.</summary>
    TrailerFull,

    /// <summary>The car stopped where it must bring something first.</summary>
    NoCargo,

    /// <summary>A task of the lesson is done.</summary>
    TaskDone,

    /// <summary>The lesson's tasks are done.</summary>
    Finished,

    /// <summary>The car drove away from the yard.</summary>
    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct MarketEvent(
    MarketEventKind Kind,
    MarketItem Item = MarketItem.Carrot,
    int Number = 0,
    int Index = -1,
    bool FirstTry = false
);

/// <summary>What the trailer carries for the market: an item, a coin or the barrel of water.</summary>
internal readonly record struct MarketLoad(MarketItem Item, int Coin = 0, bool Water = false)
{
    public static MarketLoad OfCoin(int coin) => new(MarketItem.Carrot, coin);

    public static MarketLoad Barrel => new(MarketItem.Carrot, 0, true);

    public bool IsItem => Coin == 0 && !Water;
}

/// <summary>Whether the car drives, or the dish of a payment or of change waits for coins.</summary>
internal enum MarketPhase
{
    Drive,
    Pay,
    Change,
}

/// <summary>
/// One lesson of the market (<c>docs/MARKET_PLAN.md</c>), or the free play, without scene nodes: it is told where the car
/// is in the yard's frame and in the world, works out how fast the car goes and where it stands, and leads the lesson's
/// tasks (<see cref="MarketRules.Tasks"/>): the beds sown and watered and the plants growing, the flowers visited, the
/// harvest and its crates, the coins and their boxes, the items loaded at the stalls, and the dish of a payment or of
/// change, which the game fills coin by coin from the panel (<see cref="PutCoin"/>). A lesson under way is not saved; the
/// beds of the free garden are, through the array the game passes in.
/// </summary>
internal sealed class MarketLesson
{
    private readonly List<MarketEvent> events = new();
    private readonly MarketTask[] tasks;
    private readonly List<MarketLoad> cargo = new();
    private readonly List<int> dish = new();
    private readonly int[] parts = Enumerable.Repeat(-1, MarketPlans.Beds).ToArray();
    private readonly bool[] picked = new bool[MarketPlans.Beds + MarketPlans.Trees];
    private readonly bool[] fruits = new bool[MarketPlans.Flowers];
    private readonly int[] stored = new int[MarketPlans.Crates];
    private readonly int[] beds;

    private Vector2 last;
    private bool fresh = true;
    private float outside,
        hold,
        again,
        growing;
    private bool armed = true;
    private bool acted;
    private MarketSpot standingAt;
    private bool missed;
    private bool tooMuchSaid;
    private int step;
    private int loaded;
    private int sold;

    internal MarketLessonKind Kind { get; }

    internal IReadOnlyList<MarketTask> Tasks => tasks;

    internal int Index { get; private set; }

    internal MarketTask? Task => Index < tasks.Length ? tasks[Index] : null;

    internal int Done { get; private set; }

    internal int Goal => tasks.Length;

    internal int Mistakes { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The child's stall gives its stamp only with at most <see cref="MarketPlans.StallMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != MarketLessonKind.Stall || Mistakes <= MarketPlans.StallMistakes;

    /// <summary>The step of the task under way: what must be done next for it.</summary>
    internal int Step => step;

    /// <summary>What the trailer carries, the last on top.</summary>
    internal IReadOnlyList<MarketLoad> Cargo => cargo;

    internal MarketPhase Phase { get; private set; }

    /// <summary>The coins on the dish, as their values.</summary>
    internal IReadOnlyList<int> Dish => dish;

    /// <summary>The coins of the wallet of a payment, or of the till for change.</summary>
    internal int[] Purse { get; private set; } = Coins.None();

    /// <summary>What the dish must hold: the price, or the change.</summary>
    internal int Wanted { get; private set; }

    /// <summary>The price of what is being paid or sold, and the coin paid with for change.</summary>
    internal int Price { get; private set; }

    internal int PaidWith { get; private set; }

    /// <summary>The koruny the customers of the child's stall paid in this lesson, which go into the wallet.</summary>
    internal int Earnings { get; private set; }

    /// <summary>The item a customer of the free play wants, and how many, while one waits at the stall.</summary>
    internal (MarketItem Item, int Count)? Customer { get; private set; }

    /// <summary>How many customers of the free play were served, which picks the next one.</summary>
    internal int Served => sold;

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <param name="kind">The lesson.</param>
    /// <param name="tasks">Its tasks (<see cref="MarketRules.Tasks"/>).</param>
    /// <param name="beds">The stages of the beds of the free garden, which the free play changes.</param>
    internal MarketLesson(MarketLessonKind kind, MarketTask[] tasks, int[] beds)
    {
        Kind = kind;
        this.tasks = tasks;
        this.beds = beds;
    }

    // ---- What the yard shows ----

    /// <summary>The part a plant of the first lesson has grown in a bed: −1 none, 0 a seed, 1 a root … 4 a flower.</summary>
    internal int PartOf(int bed) => bed >= 0 && bed < parts.Length ? parts[bed] : -1;

    /// <summary>Whether a bed of the first lesson waits for water.</summary>
    internal bool Thirsty(int bed) => Task is { Kind: MarketTaskKind.Plant } task && task.Bed == bed && step is 1 or 2;

    /// <summary>Whether the crop of a bed (0–5) or a tree (6–7) was picked in the harvest lesson.</summary>
    internal bool Picked(int place) => place >= 0 && place < picked.Length && picked[place];

    /// <summary>Whether a flower of the bumblebee lesson has its fruit.</summary>
    internal bool Fruit(int flower) => flower >= 0 && flower < fruits.Length && fruits[flower];

    /// <summary>How much harvest lies in each crate after the lesson's sorting.</summary>
    internal IReadOnlyList<int> Stored => stored;

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 world)
    {
        last = world;
        fresh = true;
        Speed = 0;
        hold = 0;
        armed = false;
        acted = false;
    }

    /// <summary>
    /// A step: the car is at <paramref name="local"/> in the yard's frame and at <paramref name="world"/> on the flat.
    /// Returns what happened. While the dish waits, nothing moves but the plants.
    /// </summary>
    internal IReadOnlyList<MarketEvent> Tick(Vector2 local, Vector2 world, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        if (!fresh && (world - last).Length() / dt > MarketPlans.Jump)
            Teleported(world);
        float raw = fresh ? 0 : (world - last).Length() / dt;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        fresh = false;
        last = world;
        TickGrowing(dt);
        if (Over || Phase != MarketPhase.Drive)
            return events;
        if (!MarketPlans.InYard(local, MarketPlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Over = true;
                events.Add(new(MarketEventKind.Abandoned));
            }
            return events;
        }
        outside = 0;
        if (Speed > 1.5f)
            armed = true;
        bool standing = Speed < MarketPlans.StopSpeed;
        var spot = SpotAt(local);
        if (!standing || spot.Kind == MarketSpotKind.None || spot != standingAt)
        {
            standingAt = standing ? spot : default;
            hold = 0;
            acted = false;
            return events;
        }
        hold += dt;
        if (!acted)
        {
            if (hold < MarketPlans.StopHold || !armed)
                return events;
            acted = true;
            armed = false;
            again = MarketPlans.LoadEvery;
            Act(spot);
            return events;
        }
        // A stall, a crate or a box goes on loading while the car stands.
        if (!Continuous(spot))
            return events;
        again -= dt;
        if (again > 0)
            return events;
        again = MarketPlans.LoadEvery;
        Act(spot);
        return events;
    }

    /// <summary>Where the car stands, if on a pad of the yard.</summary>
    internal static MarketSpot SpotAt(Vector2 local)
    {
        foreach (var spot in MarketPlans.AllSpots())
            if (MarketPlans.OnPad(MarketPlans.PadOf(spot), local, MarketPlans.HalfOf(spot)))
                return spot;
        return default;
    }

    /// <summary>The plant of the first lesson grows a part every little while once it is watered.</summary>
    private void TickGrowing(float dt)
    {
        if (Task is not { Kind: MarketTaskKind.Plant } task || step != 3)
            return;
        growing += dt;
        if (growing < MarketPlans.PartEvery)
            return;
        growing = 0;
        parts[task.Bed] = Math.Min(MarketPlans.Parts, parts[task.Bed] + 1);
        events.Add(new(MarketEventKind.Grew, MarketPlans.BedCrop(task.Bed), parts[task.Bed], task.Bed));
        if (parts[task.Bed] >= MarketPlans.Parts)
            TaskDone();
    }

    private bool Continuous(MarketSpot spot) =>
        Task switch
        {
            { Kind: MarketTaskKind.Exchange } task => step == 0
                && spot == new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin)),
            { Kind: MarketTaskKind.Fetch } task => spot == new MarketSpot(MarketSpotKind.Stall, task.Stall),
            { Kind: MarketTaskKind.Customer } task => step == 0
                && spot == new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, false)),
            _ => false,
        };

    private void Act(MarketSpot spot)
    {
        if (Kind == MarketLessonKind.Free)
        {
            ActFree(spot);
            return;
        }
        if (Task is not { } task)
            return;
        switch (task.Kind)
        {
            case MarketTaskKind.Plant:
                ActPlant(task, spot);
                break;
            case MarketTaskKind.Flower:
                ActFlower(task, spot);
                break;
            case MarketTaskKind.Harvest:
                ActHarvest(task, spot);
                break;
            case MarketTaskKind.Sort:
                ActSort(task, spot);
                break;
            case MarketTaskKind.Exchange:
                ActExchange(task, spot);
                break;
            case MarketTaskKind.Buy:
                ActBuy(task, spot);
                break;
            case MarketTaskKind.Fetch:
                ActFetch(task, spot);
                break;
            case MarketTaskKind.Deliver:
                if (spot.Kind == MarketSpotKind.Counter)
                {
                    cargo.Clear();
                    events.Add(new(MarketEventKind.Delivered));
                    TaskDone();
                }
                break;
            case MarketTaskKind.Sell:
                ActSell(task, spot);
                break;
            case MarketTaskKind.Customer:
                ActCustomer(task, spot);
                break;
        }
    }

    private void Mistake(MarketEventKind kind, int index = -1, MarketItem item = MarketItem.Carrot, int number = 0)
    {
        Mistakes++;
        missed = true;
        events.Add(new(kind, item, number, index));
    }

    // ---- The garden ----

    private void ActPlant(MarketTask task, MarketSpot spot)
    {
        var bed = new MarketSpot(MarketSpotKind.Bed, task.Bed);
        switch (step)
        {
            case 0 when spot == bed:
                parts[task.Bed] = 0;
                step = 1;
                events.Add(new(MarketEventKind.Planted, MarketPlans.BedCrop(task.Bed), Index: task.Bed));
                break;
            case 2 when spot == bed:
                cargo.Clear();
                step = 3;
                growing = 0;
                events.Add(new(MarketEventKind.Watered, MarketPlans.BedCrop(task.Bed), Index: task.Bed));
                break;
            case 0 or 2 when spot.Kind == MarketSpotKind.Bed:
                Mistake(MarketEventKind.WrongSpot, task.Bed);
                break;
            case 1 when spot.Kind == MarketSpotKind.Well:
                cargo.Clear();
                cargo.Add(MarketLoad.Barrel);
                step = 2;
                events.Add(new(MarketEventKind.Water));
                break;
            case 1 when spot == bed:
                events.Add(new(MarketEventKind.NeedWater, Index: task.Bed));
                break;
        }
    }

    private void ActFlower(MarketTask task, MarketSpot spot)
    {
        if (spot.Kind != MarketSpotKind.Flower)
            return;
        if (spot.Index != task.Flower)
        {
            Mistake(MarketEventKind.FlowerWrong, spot.Index);
            return;
        }
        fruits[task.Flower] = true;
        events.Add(new(MarketEventKind.Pollinated, MarketPlans.FlowerFruit(task.Flower), Index: task.Flower));
        TaskDone();
    }

    /// <summary>The bed or the tree an item grows on, as one of the places 0–7, or −1.</summary>
    internal static int PlaceOf(MarketItem item)
    {
        int bed = MarketPlans.BedOf(item);
        if (bed >= 0)
            return bed;
        int tree = MarketPlans.TreeOf(item);
        return tree >= 0 ? MarketPlans.Beds + tree : -1;
    }

    private static int PlaceOf(MarketSpot spot) =>
        spot.Kind switch
        {
            MarketSpotKind.Bed => spot.Index,
            MarketSpotKind.Tree => MarketPlans.Beds + spot.Index,
            _ => -1,
        };

    private void ActHarvest(MarketTask task, MarketSpot spot)
    {
        if (step == 0)
        {
            int place = PlaceOf(spot);
            if (place < 0)
            {
                if (spot.Kind == MarketSpotKind.Crate)
                    events.Add(new(MarketEventKind.NoCargo));
                return;
            }
            if (place != PlaceOf(task.Item))
            {
                Mistake(MarketEventKind.WrongSpot, PlaceOf(task.Item), task.Item);
                return;
            }
            picked[place] = true;
            cargo.Clear();
            cargo.Add(new MarketLoad(task.Item));
            step = 1;
            events.Add(new(MarketEventKind.Harvested, task.Item, Index: place));
            return;
        }
        if (spot.Kind != MarketSpotKind.Crate)
            return;
        int crate = MarketPlans.CrateFor(task.Item, task.TwoCrates);
        if (spot.Index != crate)
        {
            Mistake(MarketEventKind.CrateWrong, spot.Index, task.Item);
            return;
        }
        cargo.Clear();
        stored[crate]++;
        events.Add(new(MarketEventKind.Stored, task.Item, Index: crate));
        TaskDone();
    }

    // ---- The coins ----

    private void ActSort(MarketTask task, MarketSpot spot)
    {
        if (step == 0)
        {
            if (spot.Kind == MarketSpotKind.Counter)
            {
                cargo.Clear();
                cargo.Add(MarketLoad.OfCoin(task.Coin));
                step = 1;
                events.Add(new(MarketEventKind.CoinLoaded, Number: task.Coin, Index: 1));
            }
            else if (spot.Kind == MarketSpotKind.Box)
                events.Add(new(MarketEventKind.NoCargo));
            return;
        }
        if (spot.Kind != MarketSpotKind.Box)
            return;
        if (MarketPlans.Coins[spot.Index] != task.Coin)
        {
            Mistake(MarketEventKind.BoxWrong, spot.Index, number: task.Coin);
            return;
        }
        cargo.Clear();
        events.Add(new(MarketEventKind.BoxRight, Number: task.Coin, Index: spot.Index));
        TaskDone();
    }

    private void ActExchange(MarketTask task, MarketSpot spot)
    {
        int from = MarketPlans.CoinIndex(task.Coin),
            to = MarketPlans.CoinIndex(task.ToCoin);
        switch (step)
        {
            case 0 when spot == new MarketSpot(MarketSpotKind.Box, from):
                if (cargo.Any(load => load.Coin != task.Coin))
                    cargo.Clear();
                cargo.Add(MarketLoad.OfCoin(task.Coin));
                events.Add(new(MarketEventKind.CoinLoaded, Number: task.Coin, Index: cargo.Count));
                if (cargo.Count >= task.Count)
                {
                    step = 1;
                    again = float.MaxValue;
                }
                break;
            case 0 when spot.Kind == MarketSpotKind.Box:
                events.Add(new(MarketEventKind.BoxWrong, Number: task.Coin, Index: spot.Index));
                break;
            case 0 when spot.Kind == MarketSpotKind.Counter && cargo.Count > 0:
                // Too few coins: the hamster counts them and sends the car back for the rest.
                events.Add(new(MarketEventKind.NoCargo, Number: cargo.Count));
                break;
            case 1 when spot.Kind == MarketSpotKind.Counter:
                cargo.Clear();
                cargo.Add(MarketLoad.OfCoin(task.ToCoin));
                step = 2;
                events.Add(new(MarketEventKind.Exchanged, Number: task.ToCoin, Index: task.Count));
                break;
            case 2 when spot.Kind == MarketSpotKind.Box:
                if (spot.Index != to)
                {
                    Mistake(MarketEventKind.BoxWrong, spot.Index, number: task.ToCoin);
                    break;
                }
                cargo.Clear();
                events.Add(new(MarketEventKind.BoxRight, Number: task.ToCoin, Index: spot.Index));
                TaskDone();
                break;
        }
    }

    // ---- The market ----

    private void ActBuy(MarketTask task, MarketSpot spot)
    {
        if (spot.Kind != MarketSpotKind.Stall)
            return;
        if (spot.Index != task.Stall)
        {
            Mistake(MarketEventKind.WrongSpot, task.Stall, MarketPlans.StallItems[task.Stall], spot.Index);
            return;
        }
        OpenPay(task.Price, task.Wallet);
    }

    private void ActFetch(MarketTask task, MarketSpot spot)
    {
        if (spot.Kind == MarketSpotKind.Counter)
        {
            events.Add(new(MarketEventKind.NoCargo));
            return;
        }
        if (spot.Kind != MarketSpotKind.Stall)
            return;
        if (spot.Index != task.Stall)
        {
            if (loaded == 0)
                Mistake(MarketEventKind.WrongSpot, task.Stall, MarketPlans.StallItems[task.Stall], spot.Index);
            again = float.MaxValue;
            return;
        }
        if (cargo.Count >= MarketPlans.MaxCargo)
        {
            events.Add(new(MarketEventKind.TrailerFull));
            again = float.MaxValue;
            return;
        }
        var item = MarketPlans.StallItems[task.Stall];
        cargo.Add(new MarketLoad(item));
        loaded++;
        events.Add(new(MarketEventKind.ItemLoaded, item, loaded, task.Stall));
        if (loaded >= task.Count)
        {
            again = float.MaxValue;
            OpenPay(task.Count * task.Price, task.Wallet);
        }
    }

    private void ActSell(MarketTask task, MarketSpot spot)
    {
        if (step == 0)
        {
            if (spot.Kind == MarketSpotKind.Counter)
            {
                events.Add(new(MarketEventKind.NoCargo));
                return;
            }
            if (spot.Kind != MarketSpotKind.Stall)
                return;
            if (spot.Index != task.Stall)
            {
                Mistake(MarketEventKind.WrongSpot, task.Stall, MarketPlans.StallItems[task.Stall], spot.Index);
                return;
            }
            var item = MarketPlans.StallItems[task.Stall];
            cargo.Clear();
            cargo.Add(new MarketLoad(item));
            step = 1;
            events.Add(new(MarketEventKind.ItemLoaded, item, 1, task.Stall));
            return;
        }
        if (spot.Kind == MarketSpotKind.Counter)
            OpenChange(task.Price, task.Paid);
    }

    private void ActCustomer(MarketTask task, MarketSpot spot)
    {
        int crate = MarketPlans.CrateFor(task.Item, false);
        if (step == 0)
        {
            if (spot.Kind == MarketSpotKind.Own)
            {
                events.Add(new(MarketEventKind.NoCargo));
                return;
            }
            if (spot.Kind != MarketSpotKind.Crate)
                return;
            if (spot.Index != crate)
            {
                if (loaded == 0)
                    Mistake(MarketEventKind.CrateWrong, crate, task.Item, spot.Index);
                again = float.MaxValue;
                return;
            }
            cargo.Add(new MarketLoad(task.Item));
            loaded++;
            events.Add(new(MarketEventKind.ItemLoaded, task.Item, loaded, crate));
            if (loaded >= task.Count)
            {
                step = 1;
                again = float.MaxValue;
            }
            return;
        }
        if (spot.Kind != MarketSpotKind.Own)
            return;
        if (task.Paid == task.Price)
        {
            Sell(task.Price);
            TaskDone();
            return;
        }
        OpenChange(task.Price, task.Paid);
    }

    // ---- The dish ----

    private void OpenPay(int price, IReadOnlyList<int> wallet)
    {
        Phase = MarketPhase.Pay;
        dish.Clear();
        Purse = wallet.ToArray();
        Price = price;
        Wanted = price;
        PaidWith = 0;
        tooMuchSaid = false;
        events.Add(new(MarketEventKind.PayOpen, Number: price));
    }

    private void OpenChange(int price, int paid)
    {
        Phase = MarketPhase.Change;
        dish.Clear();
        Purse = MarketPlans.Till();
        Price = price;
        PaidWith = paid;
        Wanted = paid - price;
        tooMuchSaid = false;
        events.Add(new(MarketEventKind.ChangeOpen, Number: Wanted));
    }

    /// <summary>
    /// A coin of the purse put on the dish. When the dish holds exactly what is wanted the payment or the change is done;
    /// when it holds more, that is said once, and a coin must be taken back. Returns what happened.
    /// </summary>
    internal IReadOnlyList<MarketEvent> PutCoin(int value)
    {
        events.Clear();
        int i = MarketPlans.CoinIndex(value);
        if (Phase == MarketPhase.Drive || Over || i < 0 || Purse[i] <= 0)
            return events;
        Purse[i]--;
        dish.Add(value);
        int sum = Coins.Sum(dish);
        events.Add(new(MarketEventKind.CoinPut, Number: sum, Index: value));
        if (sum > Wanted)
        {
            if (!tooMuchSaid)
            {
                tooMuchSaid = true;
                missed = true;
                // At the child's own stall a change too big counts as a mistake; elsewhere it only teaches.
                if (Kind == MarketLessonKind.Stall)
                    Mistakes++;
            }
            events.Add(new(MarketEventKind.TooMuch, Number: sum - Wanted));
            return events;
        }
        if (sum < Wanted)
            return events;
        CloseDish();
        return events;
    }

    /// <summary>A coin taken back from the dish into the purse.</summary>
    internal IReadOnlyList<MarketEvent> TakeCoin(int value)
    {
        events.Clear();
        int i = MarketPlans.CoinIndex(value);
        if (Phase == MarketPhase.Drive || Over || i < 0 || !dish.Remove(value))
            return events;
        Purse[i]++;
        int sum = Coins.Sum(dish);
        events.Add(new(MarketEventKind.CoinBack, Number: sum, Index: value));
        if (sum == Wanted && Wanted > 0)
            CloseDish();
        return events;
    }

    /// <summary>The dish was put away before it was done: its coins go back, and the next stop opens it again.</summary>
    internal void CancelDish()
    {
        if (Phase == MarketPhase.Drive)
            return;
        Phase = MarketPhase.Drive;
        dish.Clear();
        armed = false;
        acted = false;
        if (Task is { Kind: MarketTaskKind.Fetch })
        {
            // The last item goes back to the stall; the next stop there loads it again and asks for the money.
            loaded = Math.Max(0, loaded - 1);
            if (cargo.Count > 0)
                cargo.RemoveAt(cargo.Count - 1);
        }
    }

    private void CloseDish()
    {
        var phase = Phase;
        Phase = MarketPhase.Drive;
        dish.Clear();
        armed = false;
        if (phase == MarketPhase.Pay)
        {
            events.Add(new(MarketEventKind.Paid, Number: Price));
            if (Task is { Kind: MarketTaskKind.Buy } buy)
            {
                var item = MarketPlans.StallItems[buy.Stall];
                cargo.Clear();
                cargo.Add(new MarketLoad(item));
                events.Add(new(MarketEventKind.ItemLoaded, item, 1, buy.Stall));
            }
            TaskDone();
            return;
        }
        events.Add(new(MarketEventKind.ChangeGiven, Number: Wanted, Index: PaidWith));
        if (Kind == MarketLessonKind.Free || Task is { Kind: MarketTaskKind.Customer })
            Sell(Price);
        else
            cargo.Clear();
        if (Kind != MarketLessonKind.Free)
            TaskDone();
    }

    private void Sell(int price)
    {
        cargo.Clear();
        Earnings += price;
        sold++;
        Customer = null;
        events.Add(new(MarketEventKind.Sold, Number: price));
    }

    // ---- The free garden and market ----

    private void ActFree(MarketSpot spot)
    {
        switch (spot.Kind)
        {
            case MarketSpotKind.Bed:
            {
                int bed = spot.Index;
                var crop = MarketPlans.BedCrop(bed);
                switch (beds[bed])
                {
                    case MarketPlans.BedEmpty:
                        beds[bed] = MarketPlans.BedDry;
                        events.Add(new(MarketEventKind.Planted, crop, Index: bed));
                        break;
                    case MarketPlans.BedDry when cargo.Any(load => load.Water):
                        cargo.Clear();
                        beds[bed] = MarketPlans.BedSprout;
                        events.Add(new(MarketEventKind.Watered, crop, Index: bed));
                        break;
                    case MarketPlans.BedDry:
                        events.Add(new(MarketEventKind.NeedWater, Index: bed));
                        break;
                    case MarketPlans.BedRipe:
                        if (Pick(crop, MarketPlans.HarvestCount, bed))
                            beds[bed] = MarketPlans.BedEmpty;
                        break;
                }
                break;
            }
            case MarketSpotKind.Tree:
                Pick(MarketPlans.TreeCrop(spot.Index), MarketPlans.HarvestCount, MarketPlans.Beds + spot.Index);
                break;
            case MarketSpotKind.Well:
                if (cargo.Any(load => load.IsItem))
                {
                    events.Add(new(MarketEventKind.TrailerFull));
                    break;
                }
                cargo.Clear();
                cargo.Add(MarketLoad.Barrel);
                events.Add(new(MarketEventKind.Water));
                break;
            case MarketSpotKind.Own:
            {
                var items = cargo.Where(load => load.IsItem).ToList();
                if (items.Count == 0)
                {
                    events.Add(new(MarketEventKind.NoCargo));
                    break;
                }
                var item = items[0].Item;
                int price = MarketRules.PriceOf(item, items.Count);
                Customer = (item, items.Count);
                int paid = MarketRules.PaidFor(price);
                if (paid == price)
                {
                    Sell(price);
                    break;
                }
                OpenChange(price, paid);
                break;
            }
        }
    }

    /// <summary>Picks <paramref name="count"/> of a crop onto the trailer, if it carries nothing else.</summary>
    private bool Pick(MarketItem crop, int count, int place)
    {
        if (cargo.Any(load => !load.IsItem || load.Item != crop))
        {
            if (cargo.Any(load => load.Water))
                cargo.Clear();
            else
            {
                events.Add(new(MarketEventKind.TrailerFull));
                return false;
            }
        }
        int room = MarketPlans.FreeCargo - cargo.Count;
        if (room <= 0)
        {
            events.Add(new(MarketEventKind.TrailerFull));
            return false;
        }
        for (int i = 0; i < Math.Min(room, count); i++)
            cargo.Add(new MarketLoad(crop));
        events.Add(new(MarketEventKind.Harvested, crop, cargo.Count, place));
        return true;
    }

    // ---- Tasks ----

    private void TaskDone()
    {
        events.Add(new(MarketEventKind.TaskDone, FirstTry: !missed, Number: Index));
        Done++;
        Index++;
        missed = false;
        step = 0;
        loaded = 0;
        growing = 0;
        if (Index >= tasks.Length)
        {
            Over = true;
            events.Add(new(MarketEventKind.Finished));
        }
    }
}
