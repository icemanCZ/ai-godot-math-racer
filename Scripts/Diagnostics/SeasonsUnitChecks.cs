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
/// The rules of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>) without a scene, run by <see cref="UnitChecks"/>: the
/// quarters round the tree in the year's order, the gates and the way of the year, the week as a wheel, what belongs
/// where (things, animals, clothes), the tasks of every lesson on many seeds, every lesson driven through by a car that
/// stops in quarters and on pads, rides the ring and taps the panels, the great year's mistakes, and the saves the rule
/// of the wheel of the year refuses.
/// </summary>
internal static class SeasonsUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Wheel(check);
        Week(check);
        Belongings(check);
        TasksAreSound(check);
        foreach (var kind in Enum.GetValues<SeasonsLessonKind>())
            for (int seed = 1; seed <= 6; seed++)
                LessonDone(check, kind, seed);
        Mistakes(check);
        SavesRefused(check);
    }

    private static void Wheel(Action<bool, string> check)
    {
        check(
            SeasonsPlans.QuarterOf(SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(Season.Spring))) == Season.Spring
                && SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(Season.Spring)).Y < SeasonsPlans.Middle.Y,
            "SeasonsPlans: the spring is the quarter by the gate"
        );
        check(
            SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(Season.Summer)).X > 0
                && SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(Season.Winter)).X < 0,
            "SeasonsPlans: from the gate the year turns to the left (+X): the summer is left, the winter right"
        );
        bool order = true;
        foreach (var season in SeasonsPlans.Seasons)
        {
            order &= SeasonsPlans.After(SeasonsPlans.Before(season)) == season;
            order &= SeasonsPlans.QuarterOf(SeasonsPlans.TreePad(season)) == season;
            order &= SeasonsPlans.QuarterOf(SeasonsPlans.KitPad(season)) == season;
            order &= SeasonsPlans.QuarterOf(SeasonsPlans.OnRing(season).Point) == season;
            var (at, way) = SeasonsPlans.OnRing(season);
            order &= Calendar.WithTheYear(at, way) && !Calendar.WithTheYear(at, -way);
        }
        check(order, "SeasonsPlans: each quarter holds its tree pad, Hajánek's pad and its part of the ring");
        check(
            SeasonsPlans.QuarterOf(SeasonsPlans.PondPad) == Season.Winter
                && SeasonsPlans.QuarterOf(SeasonsPlans.FeederPad) == Season.Winter
                && SeasonsPlans.QuarterOf(SeasonsPlans.Krmelec) == Season.Winter
                && Enumerable
                    .Range(0, SeasonsPlans.Heaps)
                    .All(h => SeasonsPlans.QuarterOf(SeasonsPlans.HeapAt(h)) == Season.Autumn),
            "SeasonsPlans: the pond and the feeder are in the winter quarter, the leaf heaps in the autumn one"
        );
        // A car driven round the ring with the year goes through the four gates in order.
        var gates = new List<Season>();
        float start = SeasonsPlans.AngleOf(Season.Spring);
        var before = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, start);
        for (int i = 1; i <= 80; i++)
        {
            var after = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, start + i * Mathf.Tau / 80);
            if (Calendar.Crossed(before, after, out var season) > 0)
                gates.Add(season);
            before = after;
        }
        check(
            gates.SequenceEqual(new[] { Season.Spring, Season.Summer, Season.Autumn, Season.Winter }),
            "Calendar: once round the ring with the year goes through the gates after spring, summer, autumn and winter"
        );
        var back = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, SeasonsPlans.GateAngle(Season.Spring) + .1f);
        var front = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, SeasonsPlans.GateAngle(Season.Spring) - .1f);
        check(
            Calendar.Crossed(back, front, out _) == -1
                && Calendar.Crossed(SeasonsPlans.OnCircle(5, 3.9f), SeasonsPlans.OnCircle(5, 3.7f), out _) == 0,
            "Calendar: against the arrows is −1, and a car inside the gardens goes through no gate"
        );
        check(
            Calendar.InOrder(new[] { Season.Spring, Season.Summer })
                && !Calendar.InOrder(new[] { Season.Summer }),
            "Calendar: the looks of the tree begin with the spring"
        );
        var pads = SeasonsPlans.AllSpots().Select(SeasonsPlans.PadOf).ToArray();
        bool apart = true;
        for (int i = 0; i < pads.Length; i++)
        for (int j = i + 1; j < pads.Length; j++)
            apart &= pads[i].DistanceTo(pads[j]) > 2 * SeasonsPlans.PadRadius;
        check(apart, "SeasonsPlans: no two pads of the yard overlap");
        check(
            pads.All(pad => SeasonsPlans.InYard(pad, -SeasonsPlans.PadRadius)),
            "SeasonsPlans: every pad lies inside the fence"
        );
    }

    private static void Week(Action<bool, string> check)
    {
        check(
            Calendar.Tomorrow(6) == 0 && Calendar.Yesterday(0) == 6 && Calendar.Tomorrow(2) == 3,
            "Calendar: after Sunday comes Monday, before Monday was Sunday"
        );
        check(
            Calendar.DaysUntil(2, 5) == 3 && Calendar.DaysUntil(5, 2) == 4 && Calendar.DaysUntil(3, 3) == 7,
            "Calendar: from Wednesday to Saturday is three days, a week to the same day is seven"
        );
        check(
            SeasonsPlans.DayPad(0).X > SeasonsPlans.DayPad(6).X,
            "SeasonsPlans: Monday is on the left seen from the gate, Sunday on the right"
        );
        check(
            Enumerable.Range(0, 7).Count(SeasonsPlans.SchoolDay) == 5
                && !SeasonsPlans.SchoolDay(5)
                && !SeasonsPlans.SchoolDay(6),
            "SeasonsPlans: five school days and a weekend"
        );
    }

    private static void Belongings(Action<bool, string> check)
    {
        check(
            SeasonsPlans.Seasons.All(season => SeasonsPlans.Things.Count(t => SeasonsPlans.SeasonOf(t) == season) == 3),
            "SeasonsPlans: three things of the basket belong to each season"
        );
        check(
            SeasonsPlans.SeasonOf(YearThing.Snowman) == Season.Winter
                && SeasonsPlans.SeasonOf(YearThing.IceCream) == Season.Summer
                && SeasonsPlans.SeasonOf(YearThing.Pumpkin) == Season.Autumn
                && SeasonsPlans.SeasonOf(YearThing.Snowdrop) == Season.Spring,
            "SeasonsPlans: the snowman is winter, ice cream summer, the pumpkin autumn, snowdrops spring"
        );
        check(
            Enum.GetValues<WinterPlace>().All(place => SeasonsPlans.Animals.Any(a => SeasonsPlans.PlaceOf(a) == place))
                && Enum.GetValues<WinterPlace>()
                    .All(place => SeasonsPlans.PlaceAt(SeasonsPlans.SpotOf(place)) == place),
            "SeasonsPlans: every winter place has an animal and a pad of its own"
        );
        bool dressed = true;
        foreach (var weather in Enum.GetValues<DressWeather>())
        {
            dressed &= SeasonsPlans.SlotsFor(weather)
                .All(
                    slot =>
                        SeasonsPlans.AllClothes.Any(c => SeasonsPlans.SlotOf(c) == slot && SeasonsPlans.Fits(c, weather))
                );
            dressed &=
                SeasonsPlans.AllClothes.Count(c => SeasonsPlans.Fits(c, weather)) <= SeasonsPlans.ClothesLoad + 1;
        }
        check(dressed, "SeasonsPlans: every weather can be dressed for, each place on Hajánek by a piece that fits");
        check(
            SeasonsPlans.Fits(Clothes.WinterJacket, DressWeather.Frost)
                && !SeasonsPlans.Fits(Clothes.Sandals, DressWeather.Frost)
                && !SeasonsPlans.Fits(Clothes.WinterJacket, DressWeather.Sun)
                && SeasonsPlans.Fits(Clothes.Umbrella, DressWeather.Rain),
            "SeasonsPlans: a winter jacket for the frost, no sandals in the snow, an umbrella for the rain"
        );
    }

    private static void TasksAreSound(Action<bool, string> check)
    {
        bool sound = true;
        string what = "";
        for (int seed = 1; seed <= 200 && sound; seed++)
            foreach (var kind in Enum.GetValues<SeasonsLessonKind>())
            {
                var tasks = SeasonsRules.Tasks(kind, seed);
                bool ok = tasks.Length > 0 && Same(tasks, SeasonsRules.Tasks(kind, seed));
                for (int i = 0; i < tasks.Length; i++)
                {
                    var t = tasks[i];
                    ok &= t.Kind switch
                    {
                        SeasonsTaskKind.Order => t.Shuffled.Length == 4
                            && t.Shuffled.Distinct().Count() == 4
                            && !Calendar.InOrder(t.Shuffled),
                        SeasonsTaskKind.Missing => t.Gap is >= 0 and < 4,
                        SeasonsTaskKind.Day => t.Day is >= 0 and < 7 && t.FromDay is >= -1 and < 7,
                        SeasonsTaskKind.Basket => i == 0
                            || tasks[i - 1].Kind != SeasonsTaskKind.Basket
                            || SeasonsPlans.SeasonOf(tasks[i - 1].Thing) != SeasonsPlans.SeasonOf(t.Thing),
                        _ => true,
                    };
                }
                if (kind == SeasonsLessonKind.Animals)
                    ok &= Enum.GetValues<WinterPlace>()
                        .All(
                            place =>
                                tasks.Any(t => t.Kind == SeasonsTaskKind.Animal && SeasonsPlans.PlaceOf(t.Animal) == place)
                        );
                if (kind == SeasonsLessonKind.Gardens)
                    ok &= SeasonsPlans.Seasons.All(
                        season => tasks.Any(t => t.Kind == SeasonsTaskKind.Visit && t.Season == season)
                    );
                if (!ok)
                {
                    sound = false;
                    what = $"{kind} on seed {seed}";
                }
            }
        check(
            sound,
            $"SeasonsRules: the tasks of every lesson on 200 seeds can be done and repeat with their seed {what}"
        );
    }

    /// <summary>Two lists of tasks are the same, the rows in them too (a record compares its arrays by reference).</summary>
    private static bool Same(SeasonsTask[] a, SeasonsTask[] b) =>
        a.Length == b.Length
        && a.Zip(b)
            .All(pair =>
                pair.First with
                {
                    Shuffled = pair.Second.Shuffled,
                }
                    == pair.Second
                && pair.First.Shuffled.SequenceEqual(pair.Second.Shuffled)
            );

    private static void LessonDone(Action<bool, string> check, SeasonsLessonKind kind, int seed)
    {
        var lesson = new SeasonsLesson(kind, SeasonsRules.Tasks(kind, seed));
        var car = new Driver(lesson).Start();
        for (int guard = 0; guard < 60 && !lesson.Over && lesson.Task is { } task; guard++)
            car.Solve(task);
        check(
            lesson.Over && car.Saw(SeasonsEventKind.Finished) && lesson.Mistakes == 0 && lesson.Earned,
            $"SeasonsLesson: {kind} on seed {seed} is done without a mistake ({lesson.Done} of {lesson.Goal}, "
                + $"{lesson.Mistakes} mistakes, at {lesson.Task?.Kind})"
        );
    }

    private static void Mistakes(Action<bool, string> check)
    {
        {
            var tasks = SeasonsRules.Tasks(SeasonsLessonKind.Gardens, 3);
            var lesson = new SeasonsLesson(SeasonsLessonKind.Gardens, tasks);
            var car = new Driver(lesson).Start();
            while (lesson.Task is { Kind: SeasonsTaskKind.Visit } visit)
                car.StopIn(visit.Season);
            var basket = lesson.Task!;
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
            check(lesson.Cargo is { Kind: SeasonsCargo.Thing }, "SeasonsLesson: the basket loads its thing");
            var wrong = SeasonsPlans.After(SeasonsPlans.SeasonOf(basket.Thing));
            car.StopIn(wrong);
            check(
                car.Saw(SeasonsEventKind.ThingWrong) && lesson.Mistakes == 1 && lesson.Cargo != null,
                "SeasonsLesson: a thing taken to another season is a mistake and stays on the trailer"
            );
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
            check(car.Saw(SeasonsEventKind.Full), "SeasonsLesson: the basket loads nothing on a full trailer");
        }
        {
            var tasks = SeasonsRules.Tasks(SeasonsLessonKind.Wheel, 5);
            var lesson = new SeasonsLesson(SeasonsLessonKind.Wheel, tasks);
            var car = new Driver(lesson).Start();
            while (lesson.Task is { Kind: SeasonsTaskKind.Next or SeasonsTaskKind.Before } t)
                car.StopIn(t.Wanted);
            check(lesson.Task?.Kind == SeasonsTaskKind.Round, "SeasonsLesson: the round comes after the neighbours");
            float a = SeasonsPlans.AngleOf(lesson.Task!.From);
            car.Ride(a, a + 2.2f);
            int gates = lesson.Gates;
            car.Ride(a + 2.2f, a + .3f);
            check(
                gates >= 1 && lesson.Gates == 0 && car.Saw(SeasonsEventKind.WrongWay),
                "SeasonsLesson: driving against the arrows starts the round again"
            );
        }
        {
            var tasks = SeasonsRules.Tasks(SeasonsLessonKind.Tree, 2);
            var lesson = new SeasonsLesson(SeasonsLessonKind.Tree, tasks);
            var car = new Driver(lesson).Start();
            while (lesson.Task is { Kind: SeasonsTaskKind.TreeJob } job)
                car.Solve(job);
            check(lesson.Phase == SeasonsPhase.Order, "SeasonsLesson: the row of the tree's looks opens its panel");
            lesson.TapLook(Season.Autumn);
            check(lesson.Mistakes == 1 && lesson.Tapped.Count == 0, "SeasonsLesson: a look out of order is a mistake");
        }
        {
            var tasks = SeasonsRules.Tasks(SeasonsLessonKind.Dress, 4);
            var lesson = new SeasonsLesson(SeasonsLessonKind.Dress, tasks);
            var car = new Driver(lesson).Start();
            var first = lesson.Task!;
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
            var misfit = SeasonsPlans.AllClothes.First(c => !SeasonsPlans.Fits(c, first.Dress));
            var fit = SeasonsPlans.AllClothes.First(c => SeasonsPlans.Fits(c, first.Dress));
            lesson.ToggleClothes(misfit);
            lesson.ToggleClothes(fit);
            lesson.LoadClothes();
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Kit, (int)first.Season));
            check(
                lesson.Worn.Contains(fit)
                    && !lesson.Worn.Contains(misfit)
                    && lesson.Cargo?.Worn.Contains(misfit) == true
                    && lesson.Mistakes == 1,
                "SeasonsLesson: Hajánek puts on what fits and what does not stays on the trailer"
            );
        }
        {
            var tasks = SeasonsRules.Tasks(SeasonsLessonKind.Year, 9);
            var lesson = new SeasonsLesson(SeasonsLessonKind.Year, tasks);
            var car = new Driver(lesson).Start();
            var thing = lesson.Task!.Thing;
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
            for (int i = 0; i <= SeasonsPlans.YearMistakes; i++)
                car.StopIn(SeasonsPlans.After(SeasonsPlans.SeasonOf(thing)));
            for (int guard = 0; guard < 60 && !lesson.Over && lesson.Task is { } task; guard++)
                car.Solve(task);
            check(
                lesson.Over && lesson.Mistakes == SeasonsPlans.YearMistakes + 1 && !lesson.Earned,
                "SeasonsLesson: the great year with three mistakes earns no stamp"
            );
        }
        {
            var lesson = new SeasonsLesson(SeasonsLessonKind.Week, SeasonsRules.Tasks(SeasonsLessonKind.Week, 1));
            var car = new Driver(lesson).Start();
            while (lesson.Task is { Kind: SeasonsTaskKind.Day } day)
                car.Solve(day);
            car.Visit(new SeasonsSpot(SeasonsSpotKind.Day, 5));
            check(
                car.Saw(SeasonsEventKind.SchoolWrong) && !lesson.HasBag(5),
                "SeasonsLesson: the schoolbag is not taken to Saturday"
            );
            var away = new SeasonsLesson(SeasonsLessonKind.Week, SeasonsRules.Tasks(SeasonsLessonKind.Week, 1));
            var gone = new Driver(away).Start();
            gone.Put(new Vector2(0, -20), SeasonsPlans.StartDirection).Stand(2);
            check(
                away.Over && gone.Saw(SeasonsEventKind.Abandoned),
                "SeasonsLesson: a car that leaves the yard ends the lesson"
            );
        }
    }

    private static void SavesRefused(Action<bool, string> check)
    {
        static SaveData With(Action<SeasonsSave> change)
        {
            var data = new SaveData();
            change(data.Seasons);
            return data;
        }
        check(
            !OutlandRules.HasInvalidSeasons(new SaveData()),
            "OutlandRules: a save without the wheel of the year is fine"
        );
        check(
            OutlandRules.HasInvalidSeasons(With(s => s.Stamps[2] = true)),
            "OutlandRules: a stamp of the calendar without the one before it is refused"
        );
        check(
            OutlandRules.HasInvalidSeasons(With(s => s.Valley = (int)ValleySeason.Winter)),
            "OutlandRules: a season of the valley before the calendar is full is refused"
        );
        check(
            !OutlandRules.HasInvalidSeasons(
                With(s =>
                {
                    Array.Fill(s.Stamps, true);
                    s.Valley = (int)ValleySeason.Autumn;
                })
            ),
            "OutlandRules: a full calendar with an autumn valley is fine"
        );
        check(
            OutlandRules.HasInvalidSeasons(
                With(s =>
                {
                    Array.Fill(s.Stamps, true);
                    s.Valley = 4;
                })
            ),
            "OutlandRules: a season of the valley that does not exist is refused"
        );
        check(
            OutlandRules.HasInvalidSeasons(With(s => s.Stamps = new bool[3])),
            "OutlandRules: a calendar of three stamps is refused"
        );
        var away = new SaveData { State = GameState.SeasonsStatus, Nearby = World.DormouseId - 1 };
        check(OutlandRules.HasInvalidSeasons(away), "OutlandRules: the dormouse's panel away from her is refused");
        var talking = new SaveData { State = GameState.Challenge, Nearby = World.DormouseId };
        check(OutlandRules.HasInvalidSeasons(talking), "OutlandRules: a question of the dormouse is refused");
    }

    /// <summary>A car without a scene: it is put, driven at 6 m/s in steps of a quarter second and stopped.</summary>
    internal sealed class Driver
    {
        private const float Step = .25f;
        private readonly SeasonsLesson lesson;
        private int resets;

        internal readonly List<SeasonsEvent> Events = new();

        internal Vector2 At { get; private set; }

        internal Driver(SeasonsLesson lesson) => this.lesson = lesson;

        internal Driver Start()
        {
            Put(SeasonsPlans.Start, SeasonsPlans.StartDirection);
            Take(lesson.Begin());
            return this;
        }

        internal bool Saw(SeasonsEventKind kind) => Events.Any(e => e.Kind == kind);

        /// <summary>Events of the lesson as the game takes them: a reset puts the car where the lesson says.</summary>
        internal void Take(IReadOnlyList<SeasonsEvent> events)
        {
            bool reset = false;
            foreach (var happened in events)
            {
                Events.Add(happened);
                reset |= happened.Kind == SeasonsEventKind.Reset;
            }
            if (!reset)
                return;
            resets++;
            Put(lesson.Pose.Point, lesson.Pose.Direction);
        }

        internal Driver Put(Vector2 point, Vector2 look)
        {
            At = point;
            lesson.Teleported(point);
            return this;
        }

        private void Tick() => Take(lesson.Tick(At, Step).ToArray());

        /// <summary>Drives straight to a point at 6 m/s; a reset of the lesson on the way stops it.</summary>
        internal Driver DriveTo(Vector2 to)
        {
            int before = resets;
            while ((to - At).Length() > 1e-3f && resets == before && !lesson.Over)
            {
                At = At.MoveToward(to, 6 * Step);
                Tick();
            }
            return this;
        }

        internal Driver Stand(float seconds)
        {
            for (float t = 0; t < seconds && !lesson.Over; t += Step)
                Tick();
            return this;
        }

        /// <summary>Drives onto a point from 6 m before it, toward the far side of the yard, and stands there.</summary>
        internal Driver StopAt(Vector2 point)
        {
            Put(point - SeasonsPlans.StartDirection * 6, SeasonsPlans.StartDirection);
            DriveTo(point);
            return Stand(1.5f);
        }

        internal Driver Visit(SeasonsSpot spot) => StopAt(SeasonsPlans.PadOf(spot));

        /// <summary>Stops in a quarter between its pads, in the garden at the middle of the quarter.</summary>
        internal Driver StopIn(Season season) =>
            StopAt(SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(season) + .35f));

        /// <summary>Rides the ring from one angle to another at its middle radius.</summary>
        internal Driver Ride(float from, float to)
        {
            Put(SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, from), Vector2.Zero);
            int steps = Mathf.CeilToInt(Mathf.Abs(to - from) * SeasonsPlans.RingRadius / (6 * Step));
            int before = resets;
            for (int i = 1; i <= steps && resets == before && !lesson.Over; i++)
            {
                At = SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, Mathf.Lerp(from, to, i / (float)steps));
                Tick();
            }
            return this;
        }

        /// <summary>Does a task as a child who knows the answer would.</summary>
        internal void Solve(SeasonsTask task)
        {
            switch (task.Kind)
            {
                case SeasonsTaskKind.Visit:
                case SeasonsTaskKind.Next:
                case SeasonsTaskKind.Before:
                case SeasonsTaskKind.Missing:
                case SeasonsTaskKind.Spring:
                    StopIn(task.Wanted);
                    break;
                case SeasonsTaskKind.Thermometer:
                    StopIn(task.Wanted);
                    break;
                case SeasonsTaskKind.Basket:
                    if (lesson.Cargo == null)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                    StopIn(task.Wanted);
                    break;
                case SeasonsTaskKind.Round:
                {
                    float a = SeasonsPlans.AngleOf(task.From);
                    Ride(a, a + Mathf.Tau + .3f);
                    break;
                }
                case SeasonsTaskKind.TreeJob:
                    switch (task.Season)
                    {
                        case Season.Summer:
                            Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)Season.Summer));
                            Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                            break;
                        case Season.Autumn:
                            for (int h = 0; h < SeasonsPlans.Heaps; h++)
                            {
                                Put(
                                    SeasonsPlans.HeapAt(h) - SeasonsPlans.StartDirection * 6,
                                    SeasonsPlans.StartDirection
                                );
                                DriveTo(SeasonsPlans.HeapAt(h));
                            }
                            Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)Season.Autumn));
                            break;
                        default:
                            Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                            Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)task.Season));
                            break;
                    }
                    break;
                case SeasonsTaskKind.Order:
                    if (!lesson.PanelOpen)
                        lesson.OpenPanel();
                    foreach (var season in SeasonsPlans.Seasons)
                        Take(lesson.TapLook(season).ToArray());
                    break;
                case SeasonsTaskKind.Animal:
                    if (lesson.Cargo == null)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                    Visit(SeasonsPlans.SpotOf(SeasonsPlans.PlaceOf(task.Animal)));
                    break;
                case SeasonsTaskKind.Sky:
                    Visit(new SeasonsSpot(SeasonsSpotKind.Board, (int)task.Sky));
                    break;
                case SeasonsTaskKind.Kite:
                    Ride(SeasonsPlans.AngleOf(Season.Autumn) - .76f, SeasonsPlans.AngleOf(Season.Autumn) + .76f);
                    break;
                case SeasonsTaskKind.Dress:
                {
                    Visit(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
                    var slots = SeasonsPlans.SlotsFor(task.Dress);
                    foreach (var slot in slots)
                    {
                        var piece = SeasonsPlans.AllClothes.First(c =>
                            SeasonsPlans.SlotOf(c) == slot && SeasonsPlans.Fits(c, task.Dress)
                        );
                        Take(lesson.ToggleClothes(piece).ToArray());
                    }
                    Take(lesson.LoadClothes().ToArray());
                    Visit(new SeasonsSpot(SeasonsSpotKind.Kit, (int)task.Season));
                    break;
                }
                case SeasonsTaskKind.Day:
                    if (task.Ask == DayAsk.Walk)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Day, task.Day));
                    else
                    {
                        // From the house of the day the task starts at, along the street to the house wanted.
                        DriveTo(SeasonsPlans.DayPad(task.FromDay) + new Vector2(0, -3.2f));
                        DriveTo(SeasonsPlans.DayPad(task.Day) + new Vector2(0, -3.2f));
                        DriveTo(SeasonsPlans.DayPad(task.Day));
                        Stand(1.5f);
                    }
                    break;
                default:
                    for (int day = 0; day < 5 && !lesson.Over; day++)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Day, day));
                    break;
            }
        }
    }
}
