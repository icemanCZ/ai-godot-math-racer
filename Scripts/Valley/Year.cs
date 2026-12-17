using System;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The year of the valley (<c>docs/ARCHITECTURE.md</c>, "The year of the valley"): which season it is and how the
/// seasons turn. A season lasts one whole day of the valley and the next one comes with the morning; the witch can call
/// any season at once, and so can the dormouse with a full calendar. The season changes the weather
/// (<see cref="Weather"/>): it rains often in the autumn, it snows instead of raining in the winter, the snow lies and
/// melts in the spring, and the ground is muddy after rain. Scene-free, so the unit checks read its rules; the summer is
/// the valley as it always was.
/// </summary>
internal sealed class Year
{
    /// <summary>The seasons in the order they come round, from the spring.</summary>
    internal static readonly ValleySeason[] Order =
    {
        ValleySeason.Spring,
        ValleySeason.Summer,
        ValleySeason.Autumn,
        ValleySeason.Winter,
    };

    /// <summary>The season now; a new game begins in the summer.</summary>
    internal ValleySeason Season { get; private set; } = ValleySeason.Summer;

    /// <summary>The season that comes after <paramref name="season"/>.</summary>
    internal static ValleySeason Next(ValleySeason season) => Order[(Array.IndexOf(Order, season) + 1) % Order.Length];

    internal static bool IsKnown(int season) => season is >= (int)ValleySeason.Summer and <= (int)ValleySeason.Winter;

    /// <summary>Sets the season; a number that is no season leaves it as it is.</summary>
    internal void Set(ValleySeason season)
    {
        if (IsKnown((int)season))
            Season = season;
    }

    /// <summary>A new morning: the next season comes.</summary>
    internal ValleySeason Turn() => Season = Next(Season);

    /// <summary>
    /// The weather that follows a clear spell in <paramref name="season"/>, for a <paramref name="roll"/> from 0 to 1:
    /// the summer keeps the odds the valley always had, the autumn rains most of the time and the winter snows (its rain
    /// falls as snow, its storm is a blizzard).
    /// </summary>
    internal static WeatherKind Roll(ValleySeason season, float roll) =>
        season switch
        {
            ValleySeason.Autumn => roll < .2f ? WeatherKind.Storm
            : roll < .85f ? WeatherKind.Rain
            : WeatherKind.Wind,
            ValleySeason.Winter => roll < .2f ? WeatherKind.Storm
            : roll < .8f ? WeatherKind.Rain
            : WeatherKind.Wind,
            ValleySeason.Spring => roll < .08f ? WeatherKind.Storm
            : roll < .6f ? WeatherKind.Rain
            : WeatherKind.Wind,
            _ => roll < .15f ? WeatherKind.Storm
            : roll < .60f ? WeatherKind.Rain
            : WeatherKind.Wind,
        };

    /// <summary>
    /// <see cref="Roll(ValleySeason, float)"/>, with rain where it would bring a storm if the parents switched the storms
    /// off (<paramref name="storms"/>).
    /// </summary>
    internal static WeatherKind Roll(ValleySeason season, float roll, bool storms) =>
        Roll(season, roll) is WeatherKind.Storm && !storms ? WeatherKind.Rain : Roll(season, roll);

    /// <summary>
    /// How many seconds a spell of weather lasts at least and at most: the clear spells are short in the autumn, so it
    /// rains a lot, and its rains are long; the summer keeps the spells the valley always had.
    /// </summary>
    internal static (float Min, float Max) Spell(ValleySeason season, bool clear) =>
        clear
            ? season switch
            {
                ValleySeason.Autumn => (50, 100),
                ValleySeason.Winter => (100, 200),
                ValleySeason.Spring => (150, 300),
                _ => (240, 420),
            }
            : season switch
            {
                ValleySeason.Autumn => (70, 120),
                ValleySeason.Winter => (60, 100),
                _ => (35, 60),
            };

    /// <summary>The weather a season begins with: snowfall in the winter, rain in the autumn, a clear sky otherwise.</summary>
    internal static WeatherKind Welcome(ValleySeason season) =>
        season switch
        {
            ValleySeason.Winter or ValleySeason.Autumn => WeatherKind.Rain,
            _ => WeatherKind.Clear,
        };

    /// <summary>Whether what falls from the sky is snow.</summary>
    internal static bool Snows(ValleySeason season) => season == ValleySeason.Winter;

    /// <summary>
    /// How muddy wet ground gets, 0 to 1: most of all in the autumn, less in the spring and the summer, and not at all
    /// in the winter, when it is frozen under the snow.
    /// </summary>
    internal static float Mud(ValleySeason season) =>
        season switch
        {
            ValleySeason.Autumn => 1,
            ValleySeason.Spring => .6f,
            ValleySeason.Winter => 0,
            _ => .35f,
        };

    /// <summary>How wet the ground stays even when it does not rain: the autumn is damp, with puddles all the time.</summary>
    internal static float Damp(ValleySeason season) => season == ValleySeason.Autumn ? .45f : 0;

    /// <summary>How fast wet ground dries a second: slowly in the autumn.</summary>
    internal static float Drying(ValleySeason season) => season == ValleySeason.Autumn ? .01f : .028f;

    /// <summary>
    /// How fast the snow cover grows or shrinks a second, toward 1 in the winter and toward 0 otherwise: it lies down in
    /// well under a minute of a snowfall and slowly under a clear sky, and the thaw takes three minutes of sunshine, less
    /// in the rain, so the grass and the flowers come out of it bit by bit.
    /// </summary>
    internal static float SnowRate(ValleySeason season, float precipitation) =>
        Snows(season) ? .004f + precipitation * .045f : .0055f + precipitation * .025f;
}
