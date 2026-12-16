using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The hamster's garden and market, its second part: what a step of a lesson did becomes her words, the sounds of the
/// yard and the coins of the game; the dish of a payment or of change, filled coin by coin from her panel; and the
/// decorations of the child's stall bought with the koruny of the wallet.
/// </summary>
public partial class Game
{
    /// <summary>What a step of the lesson did: the hamster's words, the yard, the dish and the coins.</summary>
    private void HandleMarketEvents(MarketLesson lesson, MarketEvent[] events)
    {
        var yard = world.MarketYard!;
        var hamster = world.Grocer;
        // The dish is put away before anything is said: closing the panel stops the voice.
        bool paid = events.Any(e => e.Kind is MarketEventKind.Paid or MarketEventKind.ChangeGiven);
        if (State == GameState.MarketStatus && paid)
            CloseInteraction();
        bool stamped = lesson.Kind != MarketLessonKind.Free && marketCard.WasEarned((int)lesson.Kind);
        bool free = lesson.Kind == MarketLessonKind.Free;
        var words = new List<string>();
        // The task the events speak of: the one under way before a task was done.
        var taskDone = events.FirstOrDefault(e => e.Kind == MarketEventKind.TaskDone);
        var task = taskDone is { Kind: MarketEventKind.TaskDone } done ? lesson.Tasks[done.Number] : lesson.Task;
        bool openDish = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case MarketEventKind.Planted:
                    hamster?.Celebrate();
                    words.Add(MarketTexts.Planted);
                    break;
                case MarketEventKind.NeedWater:
                    yard.Blink(new MarketSpot(MarketSpotKind.Well));
                    words.Add(free ? MarketTexts.Wilts : MarketTexts.NeedWater);
                    break;
                case MarketEventKind.Water:
                    SayMarketSound(MarketSound.Splash);
                    words.Add(MarketTexts.Water);
                    break;
                case MarketEventKind.Watered:
                    SayMarketSound(MarketSound.Splash);
                    words.Add(free ? MarketTexts.GrowsAway : MarketTexts.Sun);
                    break;
                case MarketEventKind.Grew:
                    words.Clear();
                    words.Add(MarketTexts.Grew(happened.Number));
                    break;
                case MarketEventKind.Pollinated:
                    SayMarketSound(MarketSound.Buzz);
                    words.Add(MarketTexts.Pollinated(happened.Item));
                    break;
                case MarketEventKind.FlowerWrong:
                    yard.Knock();
                    if (task != null)
                    {
                        yard.Blink(new MarketSpot(MarketSpotKind.Flower, task.Flower));
                        words.Add(MarketTexts.FlowerWrong(happened.Index, task.Flower));
                    }
                    break;
                case MarketEventKind.Harvested:
                    SayMarketSound(MarketSound.Pick);
                    words.Add(
                        free
                            ? MarketTexts.FreeHarvest(happened.Item, happened.Number)
                            : MarketTexts.Harvested(happened.Item, task?.TwoCrates == true)
                    );
                    break;
                case MarketEventKind.Stored:
                    hamster?.Celebrate();
                    words.Add(MarketTexts.Stored(happened.Item, task?.TwoCrates == true));
                    break;
                case MarketEventKind.CrateWrong:
                    yard.Knock();
                    if (task != null)
                    {
                        bool two = task.Kind == MarketTaskKind.Harvest && task.TwoCrates;
                        yard.Blink(new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, two)));
                        words.Add(MarketTexts.CrateWrong(task.Item, two));
                    }
                    break;
                case MarketEventKind.CoinLoaded:
                    SayMarketSound(MarketSound.Coin);
                    if (task is { Kind: MarketTaskKind.Exchange } exchange)
                    {
                        words.Clear();
                        words.Add(MarketTexts.Counted(happened.Index));
                        if (happened.Index >= exchange.Count)
                            words.Add(MarketTexts.Enough);
                    }
                    else
                        words.Add(MarketTexts.CoinLoaded(happened.Number));
                    break;
                case MarketEventKind.BoxRight:
                    SayMarketSound(MarketSound.Coin);
                    words.Add(MarketTexts.BoxRight(happened.Number));
                    break;
                case MarketEventKind.BoxWrong:
                    yard.Knock();
                    yard.Blink(new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(happened.Number)));
                    words.Add(MarketTexts.BoxWrong(happened.Index, happened.Number));
                    break;
                case MarketEventKind.Exchanged:
                    hamster?.Celebrate();
                    SayMarketSound(MarketSound.Coin);
                    if (task != null)
                        words.Add(MarketTexts.Exchanged(task.Coin, task.Count, task.ToCoin));
                    break;
                case MarketEventKind.ItemLoaded:
                    words.Add(ItemLoadedWords(lesson, task, happened, words));
                    break;
                case MarketEventKind.WrongSpot:
                    yard.Knock();
                    words.Add(WrongSpotWords(task, happened));
                    break;
                case MarketEventKind.PayOpen:
                    openDish = true;
                    if (task is { Kind: MarketTaskKind.Fetch } line)
                    {
                        words.Clear();
                        words.Add(
                            MarketTexts.FetchPay(
                                line.Count,
                                MarketPlans.StallItems[line.Stall],
                                line.Price,
                                happened.Number
                            )
                        );
                    }
                    else
                        words.Add(MarketTexts.PayOpen(happened.Number));
                    break;
                case MarketEventKind.ChangeOpen:
                    openDish = true;
                    words.Clear();
                    words.Add(ChangeOpenWords(lesson, task));
                    break;
                case MarketEventKind.CoinPut:
                case MarketEventKind.CoinBack:
                    SayMarketSound(MarketSound.Coin);
                    words.Add(MarketTexts.Counted(happened.Number));
                    break;
                case MarketEventKind.TooMuch:
                    words.Add(lesson.Phase == MarketPhase.Change ? MarketTexts.TooMuchChange : MarketTexts.TooMuch);
                    break;
                case MarketEventKind.Paid:
                    words.Clear();
                    if (task is { Kind: MarketTaskKind.Buy } buy)
                        words.Add(MarketTexts.Paid(MarketPlans.StallItems[buy.Stall]));
                    else
                        words.Add(MarketTexts.Exactly);
                    break;
                case MarketEventKind.ChangeGiven:
                    words.Clear();
                    words.Add(MarketTexts.ChangeGiven(lesson.Price, happened.Number, happened.Index));
                    break;
                case MarketEventKind.Delivered:
                    hamster?.Celebrate();
                    words.Add(MarketTexts.Delivered);
                    break;
                case MarketEventKind.Sold:
                    SayMarketSound(MarketSound.Coin);
                    words.Add(MarketTexts.Sold(happened.Number));
                    if (free)
                    {
                        AddToWallet(happened.Number);
                        FlashMarket(MarketTexts.WalletSpoken(Tasks.Coins.Total(marketWallet)));
                    }
                    break;
                case MarketEventKind.TrailerFull:
                    words.Add(MarketTexts.TrailerFull);
                    break;
                case MarketEventKind.NoCargo:
                    words.Add(task is { Kind: MarketTaskKind.Exchange } ? MarketTexts.TooFew : MarketTexts.NoCargo);
                    break;
                case MarketEventKind.TaskDone:
                    MarketTaskDone(lesson, task, happened.FirstTry, stamped, words);
                    break;
                case MarketEventKind.Finished:
                    FinishMarketLesson(lesson, words);
                    return;
                case MarketEventKind.Abandoned:
                    if (free)
                    {
                        EndMarketLesson(null);
                        Speak(MarketTexts.FreeEnd, hamster);
                        SaveProgress();
                    }
                    else
                        EndMarketLesson(MarketTexts.Abandoned);
                    return;
            }
        if (openDish && hamster != null)
        {
            EnterInteraction(GameState.MarketStatus, hamster);
            ShowMarket();
        }
        else if (State == GameState.MarketStatus && MarketDishOpen)
            ShowMarket();
        if (words.Count > 0)
            Speak(string.Join(" ", words), hamster);
    }

    private static string ItemLoadedWords(
        MarketLesson lesson,
        MarketTask? task,
        MarketEvent happened,
        List<string> words
    )
    {
        switch (task?.Kind)
        {
            case MarketTaskKind.Fetch:
                words.Clear();
                return MarketTexts.Count(happened.Number, happened.Item);
            case MarketTaskKind.Customer:
                words.Clear();
                return happened.Number >= task.Count
                    ? MarketTexts.Count(happened.Number, happened.Item) + ". " + MarketTexts.GoOwn
                    : MarketTexts.Count(happened.Number, happened.Item);
            case MarketTaskKind.Sell:
                return MarketTexts.SellBring(happened.Item);
            default:
                // The item bought is handed over with the words of the payment.
                return "";
        }
    }

    private string WrongSpotWords(MarketTask? task, MarketEvent happened)
    {
        var yard = world.MarketYard!;
        switch (task?.Kind)
        {
            case MarketTaskKind.Plant:
                yard.Blink(new MarketSpot(MarketSpotKind.Bed, task.Bed));
                return MarketTexts.AskPlant;
            case MarketTaskKind.Harvest:
                yard.Blink(PlaceSpot(MarketLesson.PlaceOf(task.Item)));
                return MarketTexts.WrongPlace(task.Item);
            case MarketTaskKind.Buy or MarketTaskKind.Fetch or MarketTaskKind.Sell:
                yard.Blink(new MarketSpot(MarketSpotKind.Stall, task.Stall));
                return MarketTexts.WrongStall(happened.Number, task.Stall);
            default:
                return "";
        }
    }

    private static string ChangeOpenWords(MarketLesson lesson, MarketTask? task)
    {
        if (lesson.Kind == MarketLessonKind.Free && lesson.Customer is { } wish)
            return MarketTexts.FreeCustomer(wish.Item, wish.Count, lesson.Price, lesson.PaidWith);
        if (task is { Kind: MarketTaskKind.Customer })
            return MarketTexts.CustomerPays(lesson.Price, lesson.PaidWith);
        var item = task is { Kind: MarketTaskKind.Sell } sell ? MarketPlans.StallItems[sell.Stall] : MarketItem.Carrot;
        return MarketTexts.ChangeOpen(item, lesson.Price, lesson.PaidWith);
    }

    /// <summary>A task is done: its coins, the rule learnt at the end of a part, and the next task asked.</summary>
    private void MarketTaskDone(MarketLesson lesson, MarketTask? done, bool firstTry, bool stamped, List<string> words)
    {
        int coins =
            !firstTry ? 0
            : stamped ? MarketPlans.ReplayCoins
            : MarketPlans.TaskCoins;
        if (coins > 0)
            AddCoins(coins);
        words.RemoveAll(word => word == "");
        FlashMarket(MarketTexts.Coins(words.Count > 0 ? words[^1] : MarketTexts.Exactly, coins));
        var next = lesson.Task;
        if (done?.Kind == MarketTaskKind.Flower && next == null)
            words.Add(MarketTexts.BeeRule);
        if (done?.Kind == MarketTaskKind.Harvest && next is { TwoCrates: true } && !done.TwoCrates)
            words.Add(MarketTexts.HarvestRule + " Teď už jen dvě bedny: zelenina a ovoce.");
        if (done?.Kind == MarketTaskKind.Exchange && next == null)
            words.Add(MarketTexts.CoinsRule);
        if (next != null && !lesson.Over)
            words.Add(MarketAsk(next));
    }

    // ---- The dish ----

    /// <summary>The hamster's panel as the dish: the purse, the dish, the price and, for change, the frame of dots.</summary>
    private void ShowMarketDish(MarketLesson lesson)
    {
        var task = lesson.Task;
        var (item, count) = (MarketItem.Carrot, 0);
        if (lesson.Customer is { } wish)
            (item, count) = (wish.Item, wish.Count);
        else if (task is { Kind: MarketTaskKind.Customer })
            (item, count) = (task.Item, task.Count);
        else if (task is { Kind: MarketTaskKind.Fetch or MarketTaskKind.Buy or MarketTaskKind.Sell })
            (item, count) = (MarketPlans.StallItems[task.Stall], task.Kind == MarketTaskKind.Fetch ? task.Count : 1);
        ui.MarketDish(
            new MarketDishView(
                lesson.Phase == MarketPhase.Change,
                item,
                count,
                lesson.Price,
                lesson.PaidWith,
                lesson.Wanted,
                (int[])lesson.Purse.Clone(),
                lesson.Dish.ToArray()
            )
        );
    }

    /// <summary>A coin of the purse tapped: onto the dish.</summary>
    internal void PutMarketCoin(int value)
    {
        if (State != GameState.MarketStatus || !MarketDishOpen || marketLesson is not { } lesson)
            return;
        var events = lesson.PutCoin(value).ToArray();
        if (events.Length > 0)
            HandleMarketEvents(lesson, events);
    }

    /// <summary>A coin on the dish tapped: back into the purse.</summary>
    internal void TakeMarketCoin(int value)
    {
        if (State != GameState.MarketStatus || !MarketDishOpen || marketLesson is not { } lesson)
            return;
        var events = lesson.TakeCoin(value).ToArray();
        if (events.Length > 0)
            HandleMarketEvents(lesson, events);
    }

    /// <summary>The panel was shut while the dish waited: its coins go back, and the next stop opens it again.</summary>
    private void CancelMarketDish()
    {
        if (marketLesson is not { } lesson)
            return;
        lesson.CancelDish();
        marketCargoKey = null;
        Speak(MarketTexts.Cancelled, world.Grocer);
    }

    /// <summary>The hamster's panel shut, as its red X does; a dish that waits is put away.</summary>
    internal void CloseMarketPanel()
    {
        if (State == GameState.MarketStatus)
            CloseInteraction();
    }

    /// <summary>A decoration of the child's stall: bought with koruny of the wallet once the book is full.</summary>
    internal void BuyMarketDecor(int decor)
    {
        if (
            State != GameState.MarketStatus
            || nearby is not { Role: MarketRole } hamster
            || !MarketBookEverFull
            || MarketDishOpen
            || decor < 0
            || decor >= MarketPlans.Decors
            || marketDecor[decor]
        )
            return;
        if (!Tasks.Coins.Spend(marketWallet, MarketPlans.DecorPrices[decor]))
        {
            Speak(MarketTexts.DecorShort, hamster);
            return;
        }
        marketDecor[decor] = true;
        hamster.Celebrate();
        SayMarketSound(MarketSound.Coin);
        ShowMarket();
        Speak(MarketTexts.DecorBought + " " + MarketTexts.WalletSpoken(Tasks.Coins.Total(marketWallet)), hamster);
        SaveProgress();
    }
}
