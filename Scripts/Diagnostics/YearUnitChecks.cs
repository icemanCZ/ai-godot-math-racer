using System;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Saves;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The rules of the year of the valley (<see cref="Year"/>) without a scene, run by <see cref="UnitChecks"/>: the
/// seasons turn in their order, the summer keeps the weather the valley always had, the autumn rains most, the winter
/// snows and freezes the mud, and the saves the rule of the season refuses.
/// </summary>
internal static class YearUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var year = new Year();
        check(year.Season == ValleySeason.Summer, "Year: a new game begins in the summer");
        var seen = Enumerable.Range(0, 4).Select(_ => year.Turn()).ToArray();
        check(
            seen.SequenceEqual(
                new[] { ValleySeason.Autumn, ValleySeason.Winter, ValleySeason.Spring, ValleySeason.Summer }
            ),
            "Year: the summer turns to the autumn, the winter, the spring and the summer again"
        );
        year.Set((ValleySeason)9);
        check(year.Season == ValleySeason.Summer, "Year: a number that is no season changes nothing");
        check(
            Enumerable.Range(-1, 6).Count(Year.IsKnown) == 4 && Year.Order.Distinct().Count() == 4,
            "Year: four seasons, each once in the order"
        );

        // The summer keeps the odds and the spells the valley had before the year turned.
        bool same = true;
        for (float roll = 0; roll < 1; roll += .01f)
            same &=
                Year.Roll(ValleySeason.Summer, roll)
                == (
                    roll < .15f ? WeatherKind.Storm
                    : roll < .60f ? WeatherKind.Rain
                    : WeatherKind.Wind
                );
        check(
            same
                && Year.Spell(ValleySeason.Summer, true) == (240, 420)
                && Year.Spell(ValleySeason.Summer, false) == (35, 60),
            "Year: the summer's weather is the weather the valley always had"
        );
        check(
            Wet(ValleySeason.Autumn) > Wet(ValleySeason.Summer) + .2f
                && Year.Spell(ValleySeason.Autumn, true).Max < Year.Spell(ValleySeason.Summer, true).Min
                && Year.Spell(ValleySeason.Autumn, false).Min > Year.Spell(ValleySeason.Summer, false).Max,
            "Year: the autumn rains more often and longer, with short clear spells between"
        );
        check(
            Year.Welcome(ValleySeason.Autumn) == WeatherKind.Rain
                && Year.Welcome(ValleySeason.Winter) == WeatherKind.Rain
                && Year.Welcome(ValleySeason.Spring) == WeatherKind.Clear
                && Year.Welcome(ValleySeason.Summer) == WeatherKind.Clear,
            "Year: the autumn begins with rain, the winter with snowfall, the spring and the summer with sunshine"
        );
        check(Year.Snows(ValleySeason.Winter) && Year.Order.Count(Year.Snows) == 1, "Year: only the winter snows");
        check(
            Year.Mud(ValleySeason.Autumn) == 1
                && Year.Mud(ValleySeason.Winter) == 0
                && Year.Mud(ValleySeason.Spring) > Year.Mud(ValleySeason.Summer)
                && Year.Damp(ValleySeason.Autumn) > 0
                && Year.Damp(ValleySeason.Summer) == 0
                && Year.Drying(ValleySeason.Autumn) < Year.Drying(ValleySeason.Summer),
            "Year: wet ground is mud, most in the autumn, which stays damp, and none in the frozen winter"
        );
        check(
            Year.SnowRate(ValleySeason.Winter, 1) > Year.SnowRate(ValleySeason.Winter, 0)
                && Year.SnowRate(ValleySeason.Spring, 1) > Year.SnowRate(ValleySeason.Spring, 0)
                && 1 / Year.SnowRate(ValleySeason.Winter, 1) < 20,
            "Year: the snow lies down within twenty seconds of snowfall and melts faster in the rain"
        );

        // The trees: a broadleaf crown goes bare and its fruit falls; bark, needles and bushes stay.
        check(
            TreeSeasons.Part("canopy", "64aa70", true, false) == TreeSeasons.Crown
                && TreeSeasons.Part("leaf", "e66a65", true, false) == TreeSeasons.Falling
                && TreeSeasons.Part("detail", "64aa70", true, false) == TreeSeasons.Falling
                && TreeSeasons.Part("canopy", "d77eaa", true, false) == TreeSeasons.Crown,
            "TreeSeasons: the crowns of broadleaf trees and their leaves, fruit and blossom follow the year"
        );
        check(
            TreeSeasons.Part("wood", "93674f", true, false) == TreeSeasons.Lasting
                && TreeSeasons.Part("detail", "b58b64", true, false) == TreeSeasons.Lasting
                && TreeSeasons.Part("canopy", "559b71", false, false) == TreeSeasons.Lasting
                && TreeSeasons.Needles("349579")
                && TreeSeasons.Part("canopy", "349579", true, true) == TreeSeasons.Lasting,
            "TreeSeasons: the bark, the bushes and the conifers' needles stay the year round"
        );

        // The season in the save.
        var data = new SaveData();
        check(data.Day.Season == -1 && !SaveRules.HasInvalidYear(data), "Year: a save without a season loads");
        bool all = true;
        foreach (var season in Year.Order)
        {
            data.Day.Season = (int)season;
            all &= !SaveRules.HasInvalidYear(data);
        }
        check(all, "Year: a save of each season loads");
        data.Day.Season = 4;
        check(SaveRules.HasInvalidYear(data), "Year: a season that does not exist is refused");
        data.Day.Season = -2;
        check(SaveRules.HasInvalidYear(data), "Year: a negative season is refused");
    }

    /// <summary>How much of the rolls of a season bring rain or a storm.</summary>
    private static float Wet(ValleySeason season) =>
        Enumerable.Range(0, 100).Count(i => Year.Roll(season, i / 100f) is WeatherKind.Rain or WeatherKind.Storm)
        / 100f;
}
