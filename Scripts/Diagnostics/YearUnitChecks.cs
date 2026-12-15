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
                && 1 / Year.SnowRate(ValleySeason.Winter, 1) < 30
                && 1 / Year.SnowRate(ValleySeason.Spring, 0) > 120,
            "Year: the snow lies down within half a minute of snowfall, and the thaw takes minutes, fewer in the rain"
        );
        Looks(check);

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

        // How deep the snow and the mud lie: the field the shader draws and the car feels.
        float low = 1,
            high = 0,
            snowLow = 1,
            snowHigh = 0,
            mudLow = 1,
            mudHigh = 0;
        bool repeats = true;
        for (int x = -300; x < 300; x += 7)
        for (int z = -300; z < 300; z += 11)
        {
            float hash = GroundDepth.Hash(x, z);
            low = MathF.Min(low, hash);
            high = MathF.Max(high, hash);
            repeats &= hash == GroundDepth.Hash(x, z);
            float snow = GroundDepth.SnowField(x * .9f, z * .9f),
                mud = GroundDepth.MudField(x * .9f, z * .9f);
            (snowLow, snowHigh) = (MathF.Min(snowLow, snow), MathF.Max(snowHigh, snow));
            (mudLow, mudHigh) = (MathF.Min(mudLow, mud), MathF.Max(mudHigh, mud));
        }
        check(
            repeats && low >= 0 && low < .02f && high < 1 && high > .98f,
            "GroundDepth: the hash of the grid is the same each time and spread from 0 to 1"
        );
        check(
            snowLow >= .25f && snowLow < .3f && snowHigh > .97f && snowHigh <= 1,
            $"GroundDepth: the snow lies thin in places and in deep drifts in others ({snowLow:0.00} to {snowHigh:0.00})"
        );
        check(
            mudLow == 0 && mudHigh > .97f && mudHigh <= 1,
            $"GroundDepth: the mud gathers in holes and leaves firm ground between ({mudLow:0.00} to {mudHigh:0.00})"
        );
        check(
            Footing.Bare.Drag == 0
                && !Footing.Bare.SnowRuts
                && !Footing.Bare.MudRuts
                && GroundDepth.Under(5, 5, 0, 0, GroundDepth.Surface.Ground) == Footing.Bare,
            "Footing: dry bare ground holds nothing back and leaves plain marks"
        );
        var drift = new Footing(1, 0, false);
        var thin = new Footing(.25f, 0, false);
        var road = GroundDepth.Under(5, 5, 1, 0, GroundDepth.Surface.Road);
        check(
            drift.Drag >= .45f && thin.Drag < .02f && road.Drag == 0 && road.SnowRuts && thin.SnowRuts,
            "Footing: a deep drift holds the car back, thin snow and a ploughed road do not, and all of them take ruts"
        );
        var hole = new Footing(0, 1, false);
        var summer = new Footing(0, Year.Mud(ValleySeason.Summer), false);
        var muddyRoad = GroundDepth.Under(5, 5, 0, 1, GroundDepth.Surface.Road);
        check(
            hole.Drag >= .4f
                && hole.MudRuts
                && summer.Drag == 0
                && muddyRoad.Drag < .25f
                && GroundDepth.Under(5, 5, 1, 1, GroundDepth.Surface.Paved).Drag == 0,
            "Footing: a hole of deep mud holds the car back and takes ruts; the summer's mud, a road and a yard hardly"
        );
        check(
            new Footing(1, 1, false).SnowRuts && !new Footing(1, 1, false).MudRuts,
            "Footing: where snow lies on mud the ruts are in the snow"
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

    /// <summary>
    /// The look of the year (<see cref="YearLook"/>): each season ends as the next one begins, nothing jumps within a
    /// season, the spring waits for the thaw, the autumn's leaves turn before they fall, and the flowers and the heaps
    /// grow only in their own season.
    /// </summary>
    private static void Looks(Action<bool, string> check)
    {
        var snows = new[] { 0f, .5f, 1f };
        check(
            Year.Order.All(season =>
                snows.All(snow =>
                    YearLook.Of(season, 1, snow).Distance(YearLook.Of(Year.Next(season), 0, snow)) < .001f
                )
            ),
            "YearLook: each season ends looking as the next one begins"
        );
        float jump = 0;
        foreach (var season in Year.Order)
        foreach (float snow in snows)
            for (float stage = 0; stage < 1; stage += .01f)
                jump = Math.Max(
                    jump,
                    YearLook.Of(season, stage, snow).Distance(YearLook.Of(season, stage + .01f, snow))
                );
        check(
            jump < .11f,
            $"YearLook: no part of the look moves by more than a tenth in a hundredth of a day ({jump:0.000})"
        );
        float melt = 0;
        for (float snow = 1; snow > 0; snow -= .01f)
            melt = Math.Max(
                melt,
                YearLook.Of(ValleySeason.Spring, .4f, snow).Distance(YearLook.Of(ValleySeason.Spring, .4f, snow - .01f))
            );
        var snowy = YearLook.Of(ValleySeason.Spring, .4f, 1);
        var thawed = YearLook.Of(ValleySeason.Spring, .4f, 0);
        check(
            snowy is { Spring: 0, Flowers: 0, Winter: 1, Bare: 1 }
                && thawed is { Spring: 1, Flowers: 1, Winter: 0, Bare: 0 }
                && melt < .1f,
            $"YearLook: the spring blossoms and its flowers come up only as the snow melts, bit by bit ({melt:0.000})"
        );
        var early = YearLook.Of(ValleySeason.Autumn, .15f, 0);
        var late = YearLook.Of(ValleySeason.Autumn, .95f, 0);
        check(
            early is { Autumn: > .5f, Bare: < .01f, Heaps: < .01f } && late is { Bare: > .6f, Heaps: > .95f },
            "YearLook: the autumn's leaves turn first, then fall, thin the crowns and heap up"
        );
        check(
            YearLook.Of(ValleySeason.Spring, .99f, 0) is { Spring: < .05f, Flowers: < .05f }
                && YearLook.Of(ValleySeason.Winter, .5f, 0) is { Winter: 1, Bare: 1, LeafFall: 0 },
            "YearLook: the blossom falls and the flowers wither late in the spring; the winter is frosty and bare"
        );
        check(
            Year.Order.All(season =>
                season == ValleySeason.Summer
                || YearLook.Of(season, YearLook.Called(season), 0)
                    is { Spring: 1 }
                        or { Autumn: 1, Heaps: > .5f }
                        or { Winter: 1 }
            ),
            "YearLook: a season the witch calls comes at its middle, the most itself"
        );
        var spring = YearLook.Of(ValleySeason.Spring, .4f, 0);
        var autumn = YearLook.Of(ValleySeason.Autumn, .9f, 0);
        check(
            default(YearLook).Toward(spring, 1, ValleySeason.Winter).Flowers == 0
                && default(YearLook).Toward(spring, 1, ValleySeason.Spring).Flowers == 1
                && default(YearLook).Toward(autumn, 1, ValleySeason.Winter).Heaps == 0
                && default(YearLook).Toward(autumn, .1f, ValleySeason.Autumn).Heaps is > .09f and < .11f,
            "YearLook: the flowers come up only in the spring and the heaps grow only in the autumn, a step at a time"
        );
        check(
            YearLook.Of(ValleySeason.Winter, .02f, 0).Ice < .01f
                && YearLook.Of(ValleySeason.Winter, .5f, 0).Ice == 1
                && YearLook.Of(ValleySeason.Spring, .4f, 1).Ice == 1
                && YearLook.Of(ValleySeason.Spring, .4f, 0).Ice == 0
                && YearLook.Of(ValleySeason.Summer, .5f, 0).Ice == 0
                && YearLook.Of(ValleySeason.Autumn, .99f, 0).Ice == 0,
            "YearLook: the river freezes over early in the winter and thaws in the spring once the deep snow is gone"
        );
    }
}
