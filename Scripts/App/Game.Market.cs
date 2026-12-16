using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The hamster's garden and market (<c>docs/MARKET_PLAN.md</c>), a task without a question: Křečice trhovkyně Madla's
/// panel (state <see cref="GameState.MarketStatus"/>) shows the market book, a stamp for each of eight lessons, and with a
/// full book the wallet, the decorations of the child's stall and the free garden. A green check mark puts the car at the
/// gate with the trailer and begins a lesson (<see cref="MarketLesson"/>); here its events become the hamster's words, the
/// load of the trailer, the plants, the crates, the golden pads, the corner panel, the stamps, the coins and the pup
/// Grošík. While a price or change waits, her panel is the dish (<see cref="Game.ShowMarketDish"/>). Only the book, the
/// wallet, the beds and the decorations are saved (<c>SaveData.Market</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard marketCard = new(MarketPlans.Lessons);
    private int[] marketWallet = Tasks.Coins.None();
    private int[] marketBeds = new int[MarketPlans.Beds];
    private bool[] marketDecor = new bool[MarketPlans.Decors];
    private MarketLesson? marketLesson;

    /// <summary>What the trailer shows of the lesson's load; null when it must be drawn again.</summary>
    private string? marketCargoKey = "";

    /// <summary>How many lessons were begun since the game started, which draws each one's tasks.</summary>
    private int marketLessonsBegun;

    /// <summary>The seconds toward the next stage of the watered beds of the free garden.</summary>
    private float marketGrowth;

    private string marketFlash = "";
    private double marketFlashTime;

    private bool MarketWanted => world.MarketYard != null && world.Grocer != null && world.MarketPlace != null;

    private int MarketStampCount => marketCard.Count;

    private bool MarketBookFull => marketCard.Full;

    /// <summary>The book was full once: the free garden, the wallet and the decorations stay open.</summary>
    private bool MarketBookEverFull => marketCard.EverFull;

    /// <summary>Every lesson and the free garden hitch the trailer: no other task may use it meanwhile.</summary>
    private bool MarketUsesTrailer => marketLesson != null;

    /// <summary>The hamster's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool MarketFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && duoLesson == null
        && !footballMatch.Playing
        && mazeRun == null
        && danceLesson == null
        && seasonsLesson == null
        && musicLesson == null
        && iceShift == null;

    /// <summary>The hamster shows her mark while the book is not full and no lesson is under way.</summary>
    private bool GrocerAwaits => MarketWanted && marketLesson == null && MarketFree && !MarketBookFull;

    /// <summary>A lesson is open once the one before it has its stamp; the free garden once the book is full.</summary>
    private bool MarketLessonOpen(int lesson) =>
        lesson == (int)MarketLessonKind.Free ? MarketBookEverFull : marketCard.Open(lesson);

    /// <summary>A price or change waits for coins: the hamster's panel is the dish.</summary>
    private bool MarketDishOpen => marketLesson is { Over: false, Phase: not MarketPhase.Drive };

    /// <summary>The book, the wallet, the beds, the decorations and the lesson under way, for the checks.</summary>
    internal bool[] MarketStamps => marketCard.Stamps;

    internal int[] MarketWallet => (int[])marketWallet.Clone();

    internal int[] MarketBeds => (int[])marketBeds.Clone();

    internal bool[] MarketDecor => (bool[])marketDecor.Clone();

    internal MarketLesson? MarketLessonNow => marketLesson;

    /// <summary>The hamster's panel: the book, or the dish while a price or change waits.</summary>
    internal void OpenGrocer(Character hamster)
    {
        if (hamster.Role is not MarketRole || !MarketWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.MarketStatus, hamster);
        ShowMarket();
        if (MarketDishOpen)
        {
            Speak(MarketTexts.Pay, hamster);
            return;
        }
        Speak(
            !MarketFree ? MarketTexts.Busy
                : marketLesson != null ? MarketTexts.UnderWay
                : MarketStampCount == 0 ? hamster.Greeting + "\n" + MarketTexts.Wanted
                : MarketBookFull ? MarketTexts.AllStampsWallet(Tasks.Coins.Total(marketWallet))
                : MarketTexts.Again,
            hamster
        );
    }

    private void ShowMarket()
    {
        if (nearby is not { Role: MarketRole } hamster)
            return;
        if (MarketDishOpen && marketLesson is { } lesson)
        {
            ShowMarketDish(lesson);
            return;
        }
        ui.MarketPanel(
            hamster,
            marketCard.Stamps,
            Enumerable.Range(0, MarketPlans.Lessons + 1).Select(MarketLessonOpen).ToArray(),
            MarketFree && marketLesson == null,
            MarketBookEverFull,
            marketWallet,
            marketDecor,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.HamsterPup),
            CardResettable(LessonCard.Market)
        );
    }

    /// <summary>A green check mark of the book: the car goes to the gate with the trailer, and the lesson begins.</summary>
    internal void BeginMarketLesson(int lesson)
    {
        if (
            State != GameState.MarketStatus
            || nearby is not { Role: MarketRole } hamster
            || !MarketWanted
            || lesson < 0
            || lesson > MarketPlans.Lessons
            || !MarketLessonOpen(lesson)
            || !MarketFree
            || marketLesson != null
        )
            return;
        var kind = (MarketLessonKind)lesson;
        int seed = Settings.Seed * 7927 + 157 * ++marketLessonsBegun + lesson;
        marketLesson = new MarketLesson(kind, MarketRules.Tasks(kind, seed), marketBeds);
        marketFlashTime = 0;
        hamster.Celebrate();
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        trailer.SetCargo(null);
        marketCargoKey = "";
        PutMarketCar(MarketPlans.Start, MarketPlans.StartDirection);
        UpdatePostGuides();
        CloseInteraction();
        var words = new List<string> { MarketTexts.Intro(lesson) };
        if (marketLesson.Task is { } task)
            words.Add(MarketAsk(task));
        Speak(string.Join(" ", words), hamster);
    }

    /// <summary>What the hamster asks for a task.</summary>
    private static string MarketAsk(MarketTask task) =>
        task.Kind switch
        {
            MarketTaskKind.Plant => MarketTexts.AskPlant,
            MarketTaskKind.Flower => MarketTexts.AskFlower(task.Flower),
            MarketTaskKind.Harvest => MarketTexts.AskHarvest(task.Item, task.Gold),
            MarketTaskKind.Sort => MarketTexts.AskCounter,
            MarketTaskKind.Exchange => MarketTexts.AskExchange(task.Coin, task.Count, task.ToCoin),
            MarketTaskKind.Buy => MarketTexts.AskBuy(task.Stall, task.Price),
            MarketTaskKind.Fetch => MarketTexts.AskFetch(task.Stall, task.Count),
            MarketTaskKind.Deliver => MarketTexts.Deliver,
            MarketTaskKind.Sell => MarketTexts.AskSell(task.Stall),
            _ => MarketTexts.AskCustomer(task.Item, task.Count),
        };

    /// <summary>Puts the car at a point of the yard facing a way of it, and tells the lesson.</summary>
    private void PutMarketCar(Vector2 point, Vector2 direction)
    {
        if (world.MarketYard is not { } yard)
            return;
        vehicle.SetPose(yard.WorldAt(point, .15f), yard.Site.Heading(direction));
        marketLesson?.Teleported(OnFlat(vehicle.Position));
    }

    /// <summary>
    /// The yard moves on: the beds of the free garden grow; while the car is driven, the lesson under way is told where it
    /// is and what it did is said and paid; the plants, the crates, the pads, the trailer and the corner panel.
    /// </summary>
    private void TickMarket(double delta)
    {
        if (State is GameState.Title || world.MarketYard is not { } yard)
            return;
        yard.Sounded ??= SayMarketSound;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        yard.Tick(dt);
        if (exploring && marketFlashTime > 0)
            marketFlashTime -= delta;
        GrowMarketBeds(dt);
        if (marketLesson != null && !MarketFree)
            EndMarketLesson(MarketTexts.Stopped);
        if (exploring && dt > 0 && marketLesson is { } lesson)
        {
            var events = lesson.Tick(yard.Site.ToLocal(vehicle.Position), OnFlat(vehicle.Position), dt);
            if (events.Count > 0)
                HandleMarketEvents(lesson, events.ToArray());
        }
        ShowMarketYard(yard);
        ShowMarketHud(exploring);
    }

    /// <summary>The watered beds of the free garden grow a stage now and then, wherever the car is.</summary>
    private void GrowMarketBeds(float dt)
    {
        if (!MarketBookEverFull || dt <= 0)
            return;
        marketGrowth += dt;
        if (marketGrowth < MarketPlans.StageEvery)
            return;
        marketGrowth = 0;
        for (int i = 0; i < marketBeds.Length; i++)
            if (marketBeds[i] is >= MarketPlans.BedSprout and < MarketPlans.BedRipe)
                marketBeds[i]++;
    }

    /// <summary>The plant a bed of the free garden shows at a stage: none, a thirsty seed, a stem, a flower or ripe.</summary>
    private static int PartOfStage(int stage) =>
        stage switch
        {
            MarketPlans.BedDry => 0,
            MarketPlans.BedSprout => 2,
            MarketPlans.BedFlower => 4,
            MarketPlans.BedRipe => 5,
            _ => -1,
        };

    /// <summary>The plants, the trees, the flowers, the crates, the child's stall, a customer, the pads and the trailer.</summary>
    private void ShowMarketYard(MarketYard yard)
    {
        var lesson = marketLesson;
        var kind = lesson?.Kind;
        bool garden = kind == MarketLessonKind.Free || lesson == null && MarketBookEverFull;
        var plants = new (MarketItem, int, bool)[MarketPlans.Beds];
        for (int i = 0; i < plants.Length; i++)
        {
            var crop = MarketPlans.BedCrop(i);
            plants[i] = (
                crop,
                garden ? PartOfStage(marketBeds[i])
                : kind == MarketLessonKind.Seed ? lesson!.PartOf(i)
                : kind == MarketLessonKind.Harvest && lesson!.Picked(i) ? -1
                : 5,
                garden ? marketBeds[i] == MarketPlans.BedDry : lesson?.Thirsty(i) == true
            );
        }
        yard.ShowBeds(plants);
        yard.ShowTrees(
            Enumerable
                .Range(0, MarketPlans.Trees)
                .Select(t => kind != MarketLessonKind.Harvest || !lesson!.Picked(MarketPlans.Beds + t))
                .ToArray()
        );
        yard.ShowFlowers(
            Enumerable
                .Range(0, MarketPlans.Flowers)
                .Select(f => kind == MarketLessonKind.Bee && lesson!.Fruit(f))
                .ToArray()
        );
        yard.ShowCrates(
            kind == MarketLessonKind.Harvest ? lesson!.Stored
                : kind is MarketLessonKind.Stall or MarketLessonKind.Free ? new[] { 6, 6, 6 }
                : new[] { 3, 3, 3 },
            lesson?.Task is { TwoCrates: true }
        );
        yard.ShowOwnStall(MarketBookEverFull || kind is MarketLessonKind.Stall or MarketLessonKind.Free);
        yard.ShowDecor(marketDecor);
        int? customer = null;
        if (lesson?.Task is { Kind: MarketTaskKind.Customer } wish)
            customer = wish.Customer;
        else if (kind == MarketLessonKind.Free && lesson!.Customer != null)
            customer = lesson.Served % MarketPlans.CustomerAnimals.Length;
        yard.ShowCustomer(customer);
        yard.Glow(lesson == null ? [] : MarketGlowOf(lesson));
        if (lesson == null)
            return;
        string key = string.Join(",", lesson.Cargo.Select(load => $"{load.Item}{load.Coin}{load.Water}"));
        if (key == marketCargoKey || trailer.Dumping)
            return;
        marketCargoKey = key;
        if (lesson.Cargo.Count == 0)
            trailer.SetCargo(null);
        else
        {
            var heap = MarketModels.Cargo(lesson.Cargo.Select(load => (load.Item, load.Coin, load.Water)).ToArray());
            Graphics.Art.Outline(heap, .015f);
            trailer.SetCargo(heap);
        }
    }

    /// <summary>The pads that glow gold for the task under way: where it starts until the trailer has its load, then where it goes.</summary>
    private static IEnumerable<MarketSpot> MarketGlowOf(MarketLesson lesson)
    {
        if (lesson.Kind == MarketLessonKind.Free)
        {
            if (lesson.Cargo.Any(load => load.IsItem))
                yield return new MarketSpot(MarketSpotKind.Own);
            yield break;
        }
        if (lesson.Task is not { } task)
            yield break;
        int step = lesson.Step;
        switch (task.Kind)
        {
            case MarketTaskKind.Plant:
                if (step == 1)
                    yield return new MarketSpot(MarketSpotKind.Well);
                else if (step != 3)
                    yield return new MarketSpot(MarketSpotKind.Bed, task.Bed);
                break;
            case MarketTaskKind.Flower when task.Gold:
                yield return new MarketSpot(MarketSpotKind.Flower, task.Flower);
                break;
            case MarketTaskKind.Harvest when task.Gold:
                if (step == 0)
                    yield return PlaceSpot(MarketLesson.PlaceOf(task.Item));
                else
                    yield return new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, task.TwoCrates));
                break;
            case MarketTaskKind.Sort:
                if (step == 0)
                    yield return new MarketSpot(MarketSpotKind.Counter);
                else if (task.Gold)
                    yield return new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin));
                break;
            case MarketTaskKind.Exchange:
                yield return step switch
                {
                    0 => new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin)),
                    1 => new MarketSpot(MarketSpotKind.Counter),
                    _ => new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(task.ToCoin)),
                };
                break;
            case MarketTaskKind.Buy when task.Gold:
            case MarketTaskKind.Fetch:
                yield return new MarketSpot(MarketSpotKind.Stall, task.Stall);
                break;
            case MarketTaskKind.Deliver:
                yield return new MarketSpot(MarketSpotKind.Counter);
                break;
            case MarketTaskKind.Sell:
                yield return step == 0
                    ? new MarketSpot(MarketSpotKind.Stall, task.Stall)
                    : new MarketSpot(MarketSpotKind.Counter);
                break;
            case MarketTaskKind.Customer:
                if (step == 0 && task.Gold)
                    yield return new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, false));
                else if (step == 1)
                    yield return new MarketSpot(MarketSpotKind.Own);
                break;
        }
    }

    /// <summary>The pad of one of the places 0–7 where the harvest grows: a bed or a tree.</summary>
    private static MarketSpot PlaceSpot(int place) =>
        place >= MarketPlans.Beds
            ? new MarketSpot(MarketSpotKind.Tree, place - MarketPlans.Beds)
            : new MarketSpot(MarketSpotKind.Bed, place);

    /// <summary>A sound of the yard said by the game's voice: a knock low, a coin and a pick high and quick.</summary>
    private void SayMarketSound(MarketSound sound)
    {
        var (pitch, rate) = sound switch
        {
            MarketSound.Knock => (.7f, 1f),
            MarketSound.Coin => (1.9f, 1.2f),
            MarketSound.Splash => (1.2f, 1f),
            MarketSound.Buzz => (1.4f, .8f),
            _ => (1.7f, 1.1f),
        };
        SpeakSound(MarketTexts.Sound(sound), pitch, rate, 1, sound == MarketSound.Pick);
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, a ring for each task and a note.</summary>
    private void ShowMarketHud(bool exploring)
    {
        string flash = marketFlashTime > 0 ? marketFlash : "";
        if (marketLesson is not { } lesson)
        {
            ui.MarketHud(exploring && flash != "", null, null, 0, 0, flash);
            return;
        }
        var (sketch, note) = MarketWish(lesson);
        ui.MarketHud(
            exploring,
            MarketPicture.OfLesson((int)lesson.Kind),
            sketch,
            lesson.Done,
            lesson.Kind == MarketLessonKind.Free ? 0 : lesson.Goal,
            flash != "" ? flash : note
        );
    }

    /// <summary>What the corner panel shows the task under way wants, and its note for a parent who reads along.</summary>
    private (MarketSketch Sketch, string Note) MarketWish(MarketLesson lesson)
    {
        if (lesson.Kind == MarketLessonKind.Free)
            return (
                new MarketSketch(MarketPictureKind.Wallet) { Price = Tasks.Coins.Total(marketWallet) },
                MarketTexts.NoteFree
            );
        if (lesson.Task is not { } task)
            return (new MarketSketch(MarketPictureKind.Book), "");
        int step = lesson.Step;
        return task.Kind switch
        {
            MarketTaskKind.Plant => step switch
            {
                1 => (new MarketSketch(MarketPictureKind.Well), MarketTexts.NoteWell),
                2 => (new MarketSketch(MarketPictureKind.Seed), MarketTexts.NoteWater),
                3 => (new MarketSketch(MarketPictureKind.Seed), MarketTexts.NoteGrow),
                _ => (new MarketSketch(MarketPictureKind.Seed), MarketTexts.NotePlant),
            },
            MarketTaskKind.Flower => (
                new MarketSketch(MarketPictureKind.Flower) { Flower = task.Flower },
                MarketTexts.NoteFlower
            ),
            MarketTaskKind.Harvest => (
                new MarketSketch(MarketPictureKind.Item) { Item = task.Item },
                step == 0 ? MarketTexts.NoteHarvest : MarketTexts.NoteCrate
            ),
            MarketTaskKind.Sort => step == 0
                ? (new MarketSketch(MarketPictureKind.Counter), MarketTexts.NoteCounter)
                : (new MarketSketch(MarketPictureKind.Coin) { Coin = task.Coin }, MarketTexts.NoteBox),
            MarketTaskKind.Exchange => (
                new MarketSketch(MarketPictureKind.Exchange)
                {
                    Coin = task.Coin,
                    Count = task.Count,
                    Paid = task.ToCoin,
                    Given = step == 0 ? lesson.Cargo.Count : task.Count,
                },
                MarketTexts.NoteExchange
            ),
            MarketTaskKind.Buy => (
                new MarketSketch(MarketPictureKind.Item)
                {
                    Item = MarketPlans.StallItems[task.Stall],
                    Price = task.Price,
                },
                MarketTexts.NoteBuy
            ),
            MarketTaskKind.Fetch or MarketTaskKind.Deliver => (
                new MarketSketch(MarketPictureKind.List) { Lines = ListLines(lesson) },
                task.Kind == MarketTaskKind.Deliver ? MarketTexts.NoteCounter : MarketTexts.NoteList
            ),
            MarketTaskKind.Sell => (
                new MarketSketch(MarketPictureKind.Item)
                {
                    Item = MarketPlans.StallItems[task.Stall],
                    Price = task.Price,
                },
                MarketTexts.NoteSell
            ),
            _ => (
                new MarketSketch(MarketPictureKind.Item)
                {
                    Item = task.Item,
                    Count = task.Count,
                    Given = step == 0 ? lesson.Cargo.Count : task.Count,
                },
                MarketTexts.NoteCustomer
            ),
        };
    }

    /// <summary>The lines of the shopping list under way: what each wants, how much of it is on the trailer, and whether it is bought.</summary>
    private static MarketLine[] ListLines(MarketLesson lesson)
    {
        int start = lesson.Index;
        while (start > 0 && lesson.Tasks[start - 1].Kind == MarketTaskKind.Fetch)
            start--;
        var lines = new List<MarketLine>();
        for (int i = start; i < lesson.Tasks.Count && lesson.Tasks[i].Kind == MarketTaskKind.Fetch; i++)
        {
            var line = lesson.Tasks[i];
            var item = MarketPlans.StallItems[line.Stall];
            int have =
                i < lesson.Index ? line.Count
                : i == lesson.Index ? lesson.Cargo.Count(load => load.IsItem && load.Item == item)
                : 0;
            lines.Add(new MarketLine(item, line.Count, have, i < lesson.Index));
        }
        return lines.ToArray();
    }

    /// <summary>Puts koruny earned into the wallet as the fewest coins, no count above <see cref="MarketPlans.MaxCoins"/>.</summary>
    private void AddToWallet(int koruny)
    {
        if (koruny <= 0)
            return;
        Tasks.Coins.Add(marketWallet, Tasks.Coins.Fewest(koruny));
        for (int i = 0; i < marketWallet.Length; i++)
            marketWallet[i] = Math.Min(MarketPlans.MaxCoins, marketWallet[i]);
    }

    /// <summary>
    /// The lesson's tasks are done: its stamp (the child's stall only with at most two mistakes), the coins, the koruny it
    /// earned into the wallet, the flag of a full book and the pup, who comes with the eighth stamp. A lesson driven again
    /// earns no stamp coins.
    /// </summary>
    private void FinishMarketLesson(MarketLesson lesson, List<string> words)
    {
        var yard = world.MarketYard!;
        var kind = lesson.Kind;
        int index = (int)kind;
        EndMarketLesson(null);
        if (kind == MarketLessonKind.Free)
            return;
        if (!lesson.Earned)
        {
            FlashMarket(MarketTexts.StallAgain);
            words.Clear();
            words.Add(MarketTexts.StallAgain);
            Speak(string.Join(" ", words), world.Grocer);
            return;
        }
        var (first, paid) = marketCard.Stamp(index);
        int coins = paid ? MarketPlans.CoinsOfStamp(kind) : 0;
        bool book = first && MarketBookFull;
        if (coins > 0)
            AddCoins(coins);
        // The koruny of the child's stall go into the wallet, which only a full book may hold.
        if (kind == MarketLessonKind.Stall && MarketBookEverFull)
            AddToWallet(lesson.Earnings);
        RefreshMarketWorld();
        string message =
            book ? MarketTexts.Card(coins)
            : first ? MarketTexts.Stamp(index, coins)
            : MarketTexts.Repeated;
        CelebrateAt(yard.Site.Middle + Vector3.Up * 9, WithPets(message, EarnPets()));
        words.Add(
            book ? MarketTexts.CardSpoken
            : first ? MarketTexts.StampSpoken(index)
            : MarketTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Grocer);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The lesson ends: done, or with a note. What the trailer carried for the market goes and the pads stop glowing.
    /// </summary>
    private void EndMarketLesson(string? note)
    {
        bool trailerUsed = MarketUsesTrailer;
        marketLesson = null;
        marketCargoKey = "";
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        RefreshMarketWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashMarket(note);
        Speak(note, world.Grocer);
    }

    private void FlashMarket(string note)
    {
        marketFlash = note;
        marketFlashTime = 5;
    }

    /// <summary>The yard shows the book: the stamps for the pup and the flag.</summary>
    private void RefreshMarketWorld()
    {
        if (world.MarketYard is not { } yard)
            return;
        yard.Stamps = marketCard.EarnedCount;
        yard.SetComplete(MarketBookFull);
    }

    /// <summary>
    /// The book is begun again (<see cref="ResetCard"/>): the pup, the garden, the wallet and the stall stay.
    /// </summary>
    private void ResetMarketCard()
    {
        marketCard.Clear();
        RefreshMarketWorld();
    }

    /// <summary>Puts the book, the wallet, the beds and the decorations back from a save, before the pets are.</summary>
    private void RestoreMarket(MarketSave save)
    {
        EndMarketLesson(null);
        marketCard.Restore(save.Stamps, save.Earned);
        marketWallet = Tasks.Coins.None();
        for (int i = 0; i < marketWallet.Length && i < save.Wallet.Length; i++)
            marketWallet[i] = save.Wallet[i];
        marketBeds = new int[MarketPlans.Beds];
        for (int i = 0; i < marketBeds.Length && i < save.Beds.Length; i++)
            marketBeds[i] = save.Beds[i];
        marketDecor = new bool[MarketPlans.Decors];
        for (int i = 0; i < marketDecor.Length && i < save.Decor.Length; i++)
            marketDecor[i] = save.Decor[i];
        marketGrowth = 0;
        marketFlashTime = 0;
        RefreshMarketWorld();
    }

    private MarketSave CaptureMarket() =>
        new()
        {
            Stamps = marketCard.Stamps,
            Earned = marketCard.Earned,
            Wallet = (int[])marketWallet.Clone(),
            Beds = (int[])marketBeds.Clone(),
            Decor = (bool[])marketDecor.Clone(),
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool MarketHudShown => ui.MarketHudShown;

    internal string MarketHudNote => ui.MarketHudNote;

    internal MarketPictureKind? MarketHudWanted => ui.MarketHudWanted;
}
