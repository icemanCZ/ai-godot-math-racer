using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The rules of the garden and market (<c>docs/MARKET_PLAN.md</c>) without a scene, run by <see cref="UnitChecks"/>: the
/// sums of the coins, the tasks of every lesson on many seeds (every price can be paid from its wallet and every change
/// given from the till), a lesson driven through by a car that stops on the pads, the dish, the free garden, and the saves
/// the rule of the market refuses.
/// </summary>
internal static class MarketUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        CoinsAddUp(check);
        TasksCanBeDone(check);
        SeedLesson(check);
        PayAndChange(check);
        FreeGarden(check);
        SavesRefused(check);
    }

    private static void CoinsAddUp(Action<bool, string> check)
    {
        var purse = new[] { 2, 3, 1, 1, 0 };
        check(Coins.Total(purse) == 23, "Coins: two ones, three twos, a five and a ten are 23 Kč");
        check(Coins.Fewest(17).SequenceEqual(new[] { 0, 1, 1, 1, 0 }), "Coins: 17 Kč is a ten, a five and a two");
        check(Coins.CanPay(purse, 9) && !Coins.CanPay(new[] { 0, 0, 1, 0, 0 }, 3), "Coins: exact payments");
        bool every = Enumerable.Range(1, 23).All(price => Coins.CanPay(purse, price));
        check(every, "Coins: the full wallet of the lessons pays every price from 1 to 23 exactly");
        var spent = (int[])purse.Clone();
        check(Coins.Spend(spent, 8) && Coins.Total(spent) == 15, "Coins: spending 8 of 23 leaves 15");
        check(!Coins.Spend(spent, 40), "Coins: a purse cannot spend more than it holds");
        check(
            Coins.Valid(new int[5]) && !Coins.Valid(new int[4]) && !Coins.Valid(new[] { 0, 0, 0, 0, -1 }),
            "Coins: a saved wallet has five counts, none below zero"
        );
    }

    private static void TasksCanBeDone(Action<bool, string> check)
    {
        foreach (var kind in Enum.GetValues<MarketLessonKind>())
        {
            bool holds = true;
            for (int seed = 1; seed <= 200; seed++)
            {
                var tasks = MarketRules.Tasks(kind, seed);
                holds &= kind == MarketLessonKind.Free ? tasks.Length == 0 : tasks.Length > 0;
                foreach (var task in tasks)
                    holds &= task.Kind switch
                    {
                        MarketTaskKind.Plant => task.Bed is >= 0 and < MarketPlans.Beds,
                        MarketTaskKind.Flower => task.Flower is >= 0 and < MarketPlans.Flowers,
                        MarketTaskKind.Harvest => MarketLesson.PlaceOf(task.Item) >= 0,
                        MarketTaskKind.Sort => MarketPlans.CoinIndex(task.Coin) >= 0,
                        MarketTaskKind.Exchange => task.Coin * task.Count == task.ToCoin,
                        MarketTaskKind.Buy => task.Price > 0 && Coins.CanPay(task.Wallet, task.Price),
                        MarketTaskKind.Fetch => task.Count <= MarketPlans.MaxCargo
                            && Coins.CanPay(task.Wallet, task.Count * task.Price),
                        MarketTaskKind.Deliver => true,
                        MarketTaskKind.Sell => task.Paid > task.Price
                            && Coins.CanPay(MarketPlans.Till(), task.Paid - task.Price),
                        _ => task.Price == MarketRules.PriceOf(task.Item, task.Count)
                            && task.Paid >= task.Price
                            && Coins.CanPay(MarketPlans.Till(), task.Paid - task.Price)
                            && task.Customer is >= 0 and < 4,
                    };
            }
            check(holds, $"MarketRules: every task of the lesson {kind} can be done, paid and given change for");
        }
        var seeds = MarketRules.Tasks(MarketLessonKind.Seed, 7);
        check(seeds.Select(task => task.Bed).Distinct().Count() == 3, "MarketRules: three seeds go into three beds");
    }

    /// <summary>A lesson with a car in it, driven by hand: where it stands in the yard and how long.</summary>
    private sealed class Driver(MarketLesson lesson)
    {
        private Vector2 at = MarketPlans.Start;
        internal readonly List<MarketEvent> Events = new();

        internal Driver Start()
        {
            lesson.Teleported(at);
            return this;
        }

        /// <summary>Drives to the pad of <paramref name="spot"/> and stands on it for <paramref name="seconds"/>.</summary>
        internal Driver Visit(MarketSpot spot, float seconds = 2)
        {
            var to = MarketPlans.PadOf(spot);
            // Away from the pad first, so that the car drives up to it fast.
            var from = to + new Vector2(0, -5);
            for (int i = 0; i <= 10; i++)
                Tick(from.Lerp(to, i / 10f), .1f);
            return Stand(seconds);
        }

        internal Driver Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += .1f)
                Tick(at, .1f);
            return this;
        }

        private void Tick(Vector2 p, float dt)
        {
            at = p;
            Events.AddRange(lesson.Tick(p, p, dt));
        }

        internal bool Saw(MarketEventKind kind) => Events.Any(e => e.Kind == kind);
    }

    private static void SeedLesson(Action<bool, string> check)
    {
        var tasks = MarketRules.Tasks(MarketLessonKind.Seed, 3);
        var lesson = new MarketLesson(MarketLessonKind.Seed, tasks, new int[MarketPlans.Beds]);
        var bed = new MarketSpot(MarketSpotKind.Bed, tasks[0].Bed);
        var car = new Driver(lesson).Start().Visit(bed);
        check(car.Saw(MarketEventKind.Planted) && lesson.PartOf(tasks[0].Bed) == 0, "MarketLesson: the seed is sown");
        car.Events.Clear();
        car.Visit(bed);
        check(car.Saw(MarketEventKind.NeedWater) && lesson.Thirsty(tasks[0].Bed), "MarketLesson: it waits for water");
        car.Visit(new MarketSpot(MarketSpotKind.Well));
        check(lesson.Cargo.Any(load => load.Water), "MarketLesson: the barrel is filled at the well");
        car.Events.Clear();
        car.Visit(bed).Stand(MarketPlans.PartEvery * (MarketPlans.Parts + 1));
        check(
            car.Saw(MarketEventKind.Watered)
                && car.Events.Count(e => e.Kind == MarketEventKind.Grew) == MarketPlans.Parts
                && lesson.Done == 1,
            "MarketLesson: the watered seed grows a root, a stem, leaves and a flower, and the task is done"
        );
        var wrong = new MarketSpot(MarketSpotKind.Bed, Enumerable.Range(0, 6).First(b => b != tasks[1].Bed));
        car.Events.Clear();
        car.Visit(wrong);
        check(car.Saw(MarketEventKind.WrongSpot) && lesson.Mistakes == 1, "MarketLesson: another bed is a mistake");
    }

    private static void PayAndChange(Action<bool, string> check)
    {
        var buy = MarketRules.Tasks(MarketLessonKind.Pay, 5);
        var pay = new MarketLesson(MarketLessonKind.Pay, buy, new int[MarketPlans.Beds]);
        var car = new Driver(pay).Start().Visit(new MarketSpot(MarketSpotKind.Stall, buy[0].Stall));
        check(
            car.Saw(MarketEventKind.PayOpen) && pay.Phase == MarketPhase.Pay && pay.Wanted == buy[0].Price,
            "MarketLesson: stopping at the stall opens the dish with the price"
        );
        int biggest = MarketPlans.Coins.Reverse().First(coin => pay.Purse[MarketPlans.CoinIndex(coin)] > 0);
        if (biggest > pay.Wanted)
        {
            var tooMuch = pay.PutCoin(biggest);
            check(tooMuch.Any(e => e.Kind == MarketEventKind.TooMuch), "MarketLesson: too much on the dish is said");
            pay.TakeCoin(biggest);
        }
        var coins = Coins.FewestFrom(pay.Purse, pay.Wanted)!;
        var events = new List<MarketEvent>();
        for (int i = 0; i < coins.Length; i++)
        for (int n = 0; n < coins[i]; n++)
            events.AddRange(pay.PutCoin(MarketPlans.Coins[i]));
        check(
            events.Any(e => e.Kind == MarketEventKind.Paid) && pay.Done == 1 && pay.Phase == MarketPhase.Drive,
            "MarketLesson: the exact price on the dish pays and the task is done"
        );

        var sells = MarketRules.Tasks(MarketLessonKind.Change, 9);
        var change = new MarketLesson(MarketLessonKind.Change, sells, new int[MarketPlans.Beds]);
        var seller = new Driver(change).Start().Visit(new MarketSpot(MarketSpotKind.Stall, sells[0].Stall));
        seller.Visit(new MarketSpot(MarketSpotKind.Counter));
        check(
            seller.Saw(MarketEventKind.ChangeOpen) && change.Wanted == sells[0].Paid - sells[0].Price,
            "MarketLesson: at the counter the hamster pays and waits for her change"
        );
        events.Clear();
        var back = Coins.FewestFrom(change.Purse, change.Wanted)!;
        for (int i = 0; i < back.Length; i++)
        for (int n = 0; n < back[i]; n++)
            events.AddRange(change.PutCoin(MarketPlans.Coins[i]));
        check(
            events.Any(e => e.Kind == MarketEventKind.ChangeGiven) && change.Done == 1,
            "MarketLesson: the change given exactly is the task done"
        );
    }

    private static void FreeGarden(Action<bool, string> check)
    {
        var beds = new int[MarketPlans.Beds];
        var free = new MarketLesson(MarketLessonKind.Free, MarketRules.Tasks(MarketLessonKind.Free, 1), beds);
        var bed = new MarketSpot(MarketSpotKind.Bed, 2);
        var car = new Driver(free).Start().Visit(bed);
        check(beds[2] == MarketPlans.BedDry, "MarketLesson: the free garden sows a bed");
        car.Visit(new MarketSpot(MarketSpotKind.Well)).Visit(bed);
        check(beds[2] == MarketPlans.BedSprout, "MarketLesson: the free garden waters a bed with the barrel");
        beds[2] = MarketPlans.BedRipe;
        car.Visit(bed);
        check(
            beds[2] == MarketPlans.BedEmpty && free.Cargo.Count == MarketPlans.HarvestCount,
            "MarketLesson: a ripe bed of the free garden is harvested onto the trailer"
        );
        car.Events.Clear();
        car.Visit(new MarketSpot(MarketSpotKind.Own));
        check(
            car.Saw(MarketEventKind.ChangeOpen) || car.Saw(MarketEventKind.Sold),
            "MarketLesson: the harvest is sold at the child's own stall"
        );
    }

    private static void SavesRefused(Action<bool, string> check)
    {
        static SaveData With(Action<MarketSave> change)
        {
            var data = new SaveData();
            change(data.Market);
            return data;
        }
        check(!OutlandRules.HasInvalidMarket(new SaveData()), "OutlandRules: a save without the market is fine");
        check(
            OutlandRules.HasInvalidMarket(With(m => m.Stamps[2] = true)),
            "OutlandRules: a stamp of the market book without the one before it is refused"
        );
        check(
            OutlandRules.HasInvalidMarket(With(m => m.Wallet[0] = 3)),
            "OutlandRules: koruny in the wallet before the book is full are refused"
        );
        check(
            !OutlandRules.HasInvalidMarket(
                With(m =>
                {
                    Array.Fill(m.Stamps, true);
                    m.Wallet[4] = 2;
                    m.Beds[0] = MarketPlans.BedRipe;
                    m.Decor[1] = true;
                })
            ),
            "OutlandRules: a full book with a wallet, a ripe bed and balloons is fine"
        );
        check(
            OutlandRules.HasInvalidMarket(
                With(m =>
                {
                    Array.Fill(m.Stamps, true);
                    m.Beds[3] = 9;
                })
            ),
            "OutlandRules: a bed of an unknown stage is refused"
        );
        check(
            OutlandRules.HasInvalidMarket(
                With(m =>
                {
                    Array.Fill(m.Stamps, true);
                    m.Wallet = new int[3];
                })
            ),
            "OutlandRules: a wallet of three counts is refused"
        );
        var away = new SaveData { State = GameState.MarketStatus, Nearby = World.GrocerId + 1 };
        check(OutlandRules.HasInvalidMarket(away), "OutlandRules: the hamster's panel away from her is refused");
        var talking = new SaveData { State = GameState.Challenge, Nearby = World.GrocerId };
        check(OutlandRules.HasInvalidMarket(talking), "OutlandRules: a question of the hamster is refused");
    }
}
