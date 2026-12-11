using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The Czech coins of the market (<c>docs/MARKET_PLAN.md</c>) without a scene: a purse is how many of each of
/// <see cref="MarketPlans.Coins"/> it holds (1, 2, 5, 10 and 20 Kč), and these are the sums a child of the first class
/// does with them: what a purse is worth, whether a price can be paid from it exactly, the fewest coins of a sum, and
/// what a dish of coins holds.
/// </summary>
internal static class Coins
{
    /// <summary>An empty purse.</summary>
    internal static int[] None() => new int[MarketPlans.Coins.Length];

    /// <summary>What a purse is worth (Kč).</summary>
    internal static int Total(IReadOnlyList<int> purse)
    {
        int total = 0;
        for (int i = 0; i < purse.Count && i < MarketPlans.Coins.Length; i++)
            total += purse[i] * MarketPlans.Coins[i];
        return total;
    }

    /// <summary>What a dish of coins holds (Kč), the coins as their values.</summary>
    internal static int Sum(IEnumerable<int> coins) => coins.Sum();

    /// <summary>How many coins a purse holds.</summary>
    internal static int Count(IReadOnlyList<int> purse) => purse.Sum();

    /// <summary>Whether <paramref name="price"/> can be paid from <paramref name="purse"/> exactly, with no change.</summary>
    internal static bool CanPay(IReadOnlyList<int> purse, int price)
    {
        if (price < 0)
            return false;
        // The sums the purse can make, coin by coin.
        var can = new bool[price + 1];
        can[0] = true;
        for (int i = 0; i < MarketPlans.Coins.Length && i < purse.Count; i++)
        for (int k = 0; k < purse[i]; k++)
        {
            int value = MarketPlans.Coins[i];
            for (int s = price; s >= value; s--)
                can[s] |= can[s - value];
        }
        return can[price];
    }

    /// <summary>
    /// The fewest coins that make <paramref name="sum"/> (the Czech coins make every sum that way greedily), as a purse.
    /// </summary>
    internal static int[] Fewest(int sum)
    {
        var purse = None();
        for (int i = MarketPlans.Coins.Length - 1; i >= 0 && sum > 0; i--)
        {
            purse[i] = sum / MarketPlans.Coins[i];
            sum -= purse[i] * MarketPlans.Coins[i];
        }
        return purse;
    }

    /// <summary>The fewest coins of <paramref name="sum"/> that can be taken from <paramref name="purse"/>, or null.</summary>
    internal static int[]? FewestFrom(IReadOnlyList<int> purse, int sum)
    {
        int want = sum;
        var taken = None();
        for (int i = MarketPlans.Coins.Length - 1; i >= 0 && sum > 0; i--)
        {
            int n = Math.Min(purse[i], sum / MarketPlans.Coins[i]);
            taken[i] = n;
            sum -= n * MarketPlans.Coins[i];
        }
        if (sum == 0)
            return taken;
        // The greedy way can miss when big coins are short; try every way then (the purses here are small).
        return CanPay(purse, want) ? Search(purse, want) : null;
    }

    private static int[]? Search(IReadOnlyList<int> purse, int sum)
    {
        int[]? best = null;
        var now = None();
        void Try(int i, int left)
        {
            if (left == 0)
            {
                if (best == null || Count(now) < Count(best))
                    best = (int[])now.Clone();
                return;
            }
            if (i < 0)
                return;
            int value = MarketPlans.Coins[i];
            for (int n = Math.Min(purse[i], left / value); n >= 0; n--)
            {
                now[i] = n;
                Try(i - 1, left - n * value);
            }
            now[i] = 0;
        }
        Try(MarketPlans.Coins.Length - 1, sum);
        return best;
    }

    /// <summary>Adds the coins of <paramref name="add"/> to <paramref name="purse"/>, at most <see cref="MarketPlans.MaxCoins"/> of each.</summary>
    internal static void Add(int[] purse, IReadOnlyList<int> add)
    {
        for (int i = 0; i < purse.Length && i < add.Count; i++)
            purse[i] = Math.Min(MarketPlans.MaxCoins, purse[i] + add[i]);
    }

    /// <summary>
    /// Takes <paramref name="price"/> out of <paramref name="purse"/>, giving the change back as the fewest coins: how a
    /// purchase with a full purse ends. False, and the purse unchanged, when it holds too little.
    /// </summary>
    internal static bool Spend(int[] purse, int price)
    {
        int total = Total(purse);
        if (price < 0 || total < price)
            return false;
        var left = Fewest(total - price);
        Array.Copy(left, purse, purse.Length);
        return true;
    }

    /// <summary>Whether a purse is one a save may hold: five counts from 0 to <see cref="MarketPlans.MaxCoins"/>.</summary>
    internal static bool Valid(int[]? purse) =>
        purse?.Length == MarketPlans.Coins.Length && purse.All(n => n is >= 0 and <= MarketPlans.MaxCoins);
}
