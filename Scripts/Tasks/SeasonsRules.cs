using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The tasks of the lessons of the calendar of the year (<c>docs/SEASONS_PLAN.md</c>), drawn from a seed: the things of
/// the year's basket (one of each season, then two more), the seasons asked after and before, the strips with a gap, the
/// tree's jobs and its looks to put in order, the animals going to their winter places, the weathers of the board, the
/// weathers Hajánek dresses for, and the days of the week's street. A task never repeats the one before it, and every
/// season comes in the lessons that are about them.
/// </summary>
internal static class SeasonsRules
{
    internal static SeasonsTask[] Tasks(SeasonsLessonKind kind, int seed)
    {
        var random = new Random(seed);
        T[] Shuffled<T>(IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToArray();
        Season AnySeason() => (Season)random.Next(4);
        YearThing ThingOf(Season season) => (YearThing)((int)season * 3 + random.Next(3));
        switch (kind)
        {
            case SeasonsLessonKind.Gardens:
            {
                var tour = SeasonsPlans.Seasons.Select(season => new SeasonsTask(SeasonsTaskKind.Visit)
                {
                    Season = season,
                    Gold = true,
                });
                // One thing of each season, in a drawn order, then two more of two other seasons.
                var first = Shuffled(SeasonsPlans.Seasons).Select(ThingOf).ToList();
                var rest = Shuffled(SeasonsPlans.Things.Where(thing => !first.Contains(thing)));
                var extra = new List<YearThing>();
                foreach (var thing in rest)
                {
                    var before = extra.Count > 0 ? extra[^1] : first[^1];
                    if (extra.Count < 2 && SeasonsPlans.SeasonOf(thing) != SeasonsPlans.SeasonOf(before))
                        extra.Add(thing);
                }
                return tour.Concat(
                        first
                            .Concat(extra)
                            .Select(
                                (thing, i) => new SeasonsTask(SeasonsTaskKind.Basket) { Thing = thing, Gold = i < 2 }
                            )
                    )
                    .ToArray();
            }
            case SeasonsLessonKind.Wheel:
            {
                var starts = Shuffled(SeasonsPlans.Seasons);
                var tasks = new List<SeasonsTask>
                {
                    new(SeasonsTaskKind.Next) { From = starts[0], Gold = true },
                    new(SeasonsTaskKind.Next) { From = starts[1] },
                    new(SeasonsTaskKind.Next) { From = starts[2] },
                    new(SeasonsTaskKind.Before) { From = starts[3] },
                    new(SeasonsTaskKind.Before) { From = starts[0] == starts[3] ? starts[1] : starts[0] },
                    new(SeasonsTaskKind.Round) { From = starts[1] },
                };
                var gaps = Shuffled(Enumerable.Range(0, 4)).Take(2).ToArray();
                foreach (int gap in gaps)
                    tasks.Add(new(SeasonsTaskKind.Missing) { First = AnySeason(), Gap = gap });
                return tasks.ToArray();
            }
            case SeasonsLessonKind.Tree:
            {
                var looks = SeasonsPlans.Seasons.ToArray();
                // The panel never shows them already in order.
                while (SeasonsPlans.SameOrder(looks, SeasonsPlans.Seasons))
                    looks = Shuffled(SeasonsPlans.Seasons);
                return SeasonsPlans
                    .Seasons.Select(season => new SeasonsTask(SeasonsTaskKind.TreeJob) { Season = season, Gold = true })
                    .Append(new SeasonsTask(SeasonsTaskKind.Order) { Shuffled = looks })
                    .ToArray();
            }
            case SeasonsLessonKind.Animals:
            {
                // Six of the seven, each place at least once, the first two shown.
                var animals = Shuffled(SeasonsPlans.Animals).ToList();
                var left = animals[^1];
                bool alone =
                    SeasonsPlans.Animals.Count(a => SeasonsPlans.PlaceOf(a) == SeasonsPlans.PlaceOf(left)) == 1;
                if (alone)
                {
                    // Leave out one whose place another shares.
                    int i = animals.FindIndex(a =>
                        SeasonsPlans.Animals.Count(b => SeasonsPlans.PlaceOf(b) == SeasonsPlans.PlaceOf(a)) > 1
                    );
                    (animals[i], animals[^1]) = (animals[^1], animals[i]);
                }
                return animals
                    .Take(6)
                    .Select((animal, i) => new SeasonsTask(SeasonsTaskKind.Animal) { Animal = animal, Gold = i < 2 })
                    .Append(new SeasonsTask(SeasonsTaskKind.Spring) { Season = Season.Spring })
                    .ToArray();
            }
            case SeasonsLessonKind.Weather:
            {
                var skies = Shuffled(new[] { SkyWeather.Sun, SkyWeather.Rain, SkyWeather.Wind, SkyWeather.Storm })
                    .Take(3)
                    .Append(SkyWeather.Snow);
                bool warm = random.Next(2) == 0;
                return skies
                    .Select((sky, i) => new SeasonsTask(SeasonsTaskKind.Sky) { Sky = sky, Gold = i == 0 })
                    .Append(new SeasonsTask(SeasonsTaskKind.Thermometer) { Warm = warm })
                    .Append(new SeasonsTask(SeasonsTaskKind.Thermometer) { Warm = !warm })
                    .Append(new SeasonsTask(SeasonsTaskKind.Kite) { Season = Season.Autumn })
                    .ToArray();
            }
            case SeasonsLessonKind.Dress:
            {
                // A cold weather and a warm one first, then the other two.
                var cold = Shuffled(new[] { DressWeather.Frost, DressWeather.Rain });
                var warm = Shuffled(new[] { DressWeather.Sun, DressWeather.Wind });
                return new[] { cold[0], warm[0], cold[1], warm[1] }
                    .Select(
                        (weather, i) =>
                            new SeasonsTask(SeasonsTaskKind.Dress)
                            {
                                Dress = weather,
                                Season = SeasonsPlans.QuarterOf(weather),
                                Gold = i == 0,
                            }
                    )
                    .ToArray();
            }
            case SeasonsLessonKind.Week:
            {
                var tasks = Enumerable
                    .Range(0, SeasonsPlans.Days)
                    .Select(day => new SeasonsTask(SeasonsTaskKind.Day)
                    {
                        Ask = DayAsk.Walk,
                        Day = day,
                        FromDay = day == 0 ? -1 : day - 1,
                        Gold = true,
                    })
                    .ToList();
                int today = random.Next(0, 5);
                tasks.Add(Day(DayAsk.Tomorrow, today, Calendar.Tomorrow(today)));
                int other = (today + 2 + random.Next(3)) % 6;
                tasks.Add(Day(DayAsk.Yesterday, other == 0 ? 3 : other, Calendar.Yesterday(other == 0 ? 3 : other)));
                int counted = random.Next(0, 3);
                tasks.Add(Day(DayAsk.Count, counted, 5));
                tasks.Add(Day(DayAsk.AfterSunday, 6, 0));
                int last = random.Next(1, 4);
                tasks.Add(Day(DayAsk.Tomorrow, last, Calendar.Tomorrow(last)));
                tasks.Add(new SeasonsTask(SeasonsTaskKind.School));
                return tasks.ToArray();
            }
            default:
            {
                // The great year: round the year once, from the spring, a task in each season, then the week.
                var spring = ThingOf(Season.Spring);
                var animal = SeasonsPlans.Animals[random.Next(SeasonsPlans.Animals.Length)];
                var sky = new[] { SkyWeather.Sun, SkyWeather.Rain, SkyWeather.Wind }[random.Next(3)];
                int today = random.Next(0, 6);
                return new[]
                {
                    new SeasonsTask(SeasonsTaskKind.Basket) { Thing = spring },
                    new SeasonsTask(SeasonsTaskKind.Dress) { Dress = DressWeather.Sun, Season = Season.Summer },
                    new SeasonsTask(SeasonsTaskKind.Animal) { Animal = animal },
                    new SeasonsTask(SeasonsTaskKind.Sky) { Sky = sky },
                    new SeasonsTask(SeasonsTaskKind.TreeJob) { Season = Season.Winter },
                    new SeasonsTask(SeasonsTaskKind.Next) { From = Season.Winter },
                    Day(DayAsk.Tomorrow, today, Calendar.Tomorrow(today)),
                };
            }
        }
    }

    private static SeasonsTask Day(DayAsk ask, int from, int day) =>
        new(SeasonsTaskKind.Day)
        {
            Ask = ask,
            FromDay = from,
            Day = day,
        };
}
