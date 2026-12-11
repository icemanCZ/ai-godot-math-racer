using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The tasks of the lessons of the market book (<c>docs/MARKET_PLAN.md</c>), drawn from a seed: which beds are sown,
/// which flowers visited, what is harvested, which coins sorted and changed, the prices and the wallets of the purchases,
/// the shopping lists, what the hamster buys and the customers of the child's stall. Every price can be paid from the
/// wallet the task gives, every change from the till, and no price comes twice in a row.
/// </summary>
internal static class MarketRules
{
    /// <summary>The wallet of a purchase: two korunas, three twos, a five and a ten, which pay every price up to ten.</summary>
    internal static int[] FullWallet() => new[] { 2, 3, 1, 1, 0 };

    /// <summary>A wallet without a five or a ten, so that seven, eight or nine is paid with small coins.</summary>
    internal static int[] SmallWallet() => new[] { 2, 4, 0, 0, 0 };

    internal static MarketTask[] Tasks(MarketLessonKind kind, int seed)
    {
        var random = new Random(seed);
        T[] Shuffled<T>(IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToArray();
        switch (kind)
        {
            case MarketLessonKind.Seed:
                return Shuffled(Enumerable.Range(0, MarketPlans.Beds))
                    .Take(3)
                    .Select(bed => new MarketTask(MarketTaskKind.Plant) { Bed = bed, Gold = true })
                    .ToArray();
            case MarketLessonKind.Bee:
            {
                var first = Shuffled(Enumerable.Range(0, MarketPlans.Flowers));
                var pair = Shuffled(Enumerable.Range(0, MarketPlans.Flowers)).Take(2).ToArray();
                return first
                    .Select((flower, i) => new MarketTask(MarketTaskKind.Flower) { Flower = flower, Gold = i < 2 })
                    .Concat(
                        Enumerable
                            .Range(0, 4)
                            .Select(i => new MarketTask(MarketTaskKind.Flower) { Flower = pair[i % 2] })
                    )
                    .ToArray();
            }
            case MarketLessonKind.Harvest:
            {
                var sure = new[] { MarketItem.Carrot, MarketItem.Tomato, MarketItem.Apple };
                var rest = Shuffled(
                        new[]
                        {
                            MarketItem.Potato,
                            MarketItem.Radish,
                            MarketItem.Cucumber,
                            MarketItem.Pea,
                            MarketItem.Pear,
                        }
                    )
                    .Take(3);
                var three = Shuffled(sure).Concat(Shuffled(rest)).ToArray();
                var vegetables = Shuffled(
                        new[]
                        {
                            MarketItem.Carrot,
                            MarketItem.Potato,
                            MarketItem.Radish,
                            MarketItem.Tomato,
                            MarketItem.Cucumber,
                            MarketItem.Pea,
                        }
                    )
                    .Take(2);
                var two = Shuffled(vegetables.Concat(new[] { MarketItem.Apple, MarketItem.Pear }));
                var harvest = MarketTaskKind.Harvest;
                return three
                    .Select((item, i) => new MarketTask(harvest) { Item = item, Gold = i < 3 })
                    .Concat(two.Select(item => new MarketTask(harvest) { Item = item, TwoCrates = true }))
                    .ToArray();
            }
            case MarketLessonKind.Coins:
            {
                var sorted = MarketPlans.Coins.Select(coin => new MarketTask(MarketTaskKind.Sort)
                {
                    Coin = coin,
                    Gold = true,
                });
                var again = Shuffled(MarketPlans.Coins)
                    .Take(2)
                    .Select(coin => new MarketTask(MarketTaskKind.Sort) { Coin = coin });
                var changes = new[]
                {
                    new MarketTask(MarketTaskKind.Exchange)
                    {
                        Coin = 1,
                        Count = 5,
                        ToCoin = 5,
                    },
                    new MarketTask(MarketTaskKind.Exchange)
                    {
                        Coin = 5,
                        Count = 2,
                        ToCoin = 10,
                    },
                    new MarketTask(MarketTaskKind.Exchange)
                    {
                        Coin = 10,
                        Count = 2,
                        ToCoin = 20,
                    },
                };
                return sorted.Concat(again).Concat(changes).ToArray();
            }
            case MarketLessonKind.Pay:
            {
                var single = Shuffled(new[] { 1, 2, 5, 10 }).Take(3);
                var made = Shuffled(new[] { 3, 4, 6, 7, 8, 9 }).Take(3);
                var small = Shuffled(new[] { 7, 8, 9 }).Take(2);
                var prices = Apart(single.Concat(made).ToArray(), random).Concat(small).ToArray();
                if (prices[5] == prices[6])
                    (prices[6], prices[7]) = (prices[7], prices[6]);
                return prices
                    .Select(
                        (price, i) =>
                            new MarketTask(MarketTaskKind.Buy)
                            {
                                Stall = random.Next(MarketPlans.Stalls),
                                Price = price,
                                Wallet = i < 6 ? FullWallet() : SmallWallet(),
                                Gold = i < 2,
                            }
                    )
                    .ToArray();
            }
            case MarketLessonKind.List:
            {
                var tasks = new List<MarketTask>();
                foreach (int unit in new[] { 1, 2 })
                {
                    foreach (int stall in Shuffled(Enumerable.Range(0, MarketPlans.Stalls)).Take(3))
                        tasks.Add(
                            new MarketTask(MarketTaskKind.Fetch)
                            {
                                Stall = stall,
                                Count = 1 + random.Next(3),
                                Price = unit,
                                Wallet = FullWallet(),
                            }
                        );
                    tasks.Add(new MarketTask(MarketTaskKind.Deliver));
                }
                return tasks.ToArray();
            }
            case MarketLessonKind.Change:
            {
                var prices = Apart(Shuffled(Enumerable.Range(1, 9)).Take(5).ToArray(), random);
                return prices
                    .Select(price => new MarketTask(MarketTaskKind.Sell)
                    {
                        Stall = random.Next(MarketPlans.Stalls),
                        Price = price,
                        Paid = 10,
                    })
                    .ToArray();
            }
            case MarketLessonKind.Stall:
            {
                var tasks = new List<MarketTask>();
                int last = -1;
                for (int i = 0; i < 5; i++)
                {
                    MarketItem item;
                    int count,
                        price;
                    do
                    {
                        item = MarketPlans.CrateItems[random.Next(MarketPlans.CrateItems.Length)];
                        count = 1 + random.Next(3);
                        price = count * MarketPlans.UnitPrice(item);
                    } while (price == last);
                    last = price;
                    int paid =
                        i == 4 ? 20
                        : price < 5 ? 5
                        : 10;
                    tasks.Add(
                        new MarketTask(MarketTaskKind.Customer)
                        {
                            Item = item,
                            Count = count,
                            Price = price,
                            Paid = paid,
                            Customer = i % MarketPlans.CustomerAnimals.Length,
                        }
                    );
                }
                return tasks.ToArray();
            }
            default:
                return Array.Empty<MarketTask>();
        }
    }

    /// <summary>The prices in an order where no price follows itself.</summary>
    private static int[] Apart(int[] prices, Random random)
    {
        for (int i = 1; i < prices.Length; i++)
            if (prices[i] == prices[i - 1])
                for (int j = i + 1; j < prices.Length; j++)
                    if (prices[j] != prices[i - 1])
                    {
                        (prices[i], prices[j]) = (prices[j], prices[i]);
                        break;
                    }
        return prices;
    }

    /// <summary>The coin a customer of the free play pays with: the smallest of five, ten and twenty that covers the price.</summary>
    internal static int PaidFor(int price) =>
        price <= 5 ? 5
        : price <= 10 ? 10
        : 20;

    /// <summary>What a customer of the free play wants to pay for <paramref name="count"/> items.</summary>
    internal static int PriceOf(MarketItem item, int count) => count * MarketPlans.UnitPrice(item);
}
