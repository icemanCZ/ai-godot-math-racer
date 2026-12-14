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
/// The rules of the dance meadow (<c>docs/DANCE_PLAN.md</c>) without a scene, run by <see cref="UnitChecks"/>: which side
/// is left in the mirrored frame of a site and in the world, the cards of the steps, the tasks of every lesson on many
/// seeds (every strip stays on the floor, every way of the pup can be walked), lessons driven through by a car that
/// stops on pads, passes balloons, goes through the mirror and dances strips, the pup's strip and the free dances, and the
/// saves the rule of the dance meadow refuses.
/// </summary>
internal static class DanceUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        LeftIsTheHeart(check);
        TasksCanBeDone(check);
        BalloonLesson(check);
        ShoesLesson(check);
        RowLesson(check);
        MirrorLesson(check);
        StepsLesson(check);
        FaceLesson(check);
        ProgramLesson(check);
        BallMistakes(check);
        SavesRefused(check);
    }

    private static void LeftIsTheHeart(Action<bool, string> check)
    {
        var up = DancePlans.StartDirection;
        check(Sides.SideOf(up, new Vector2(1, 0)) == DanceSide.Heart, "Sides: +X of the frame is left (the heart)");
        check(Sides.SideOf(up, new Vector2(-1, 0)) == DanceSide.Pencil, "Sides: −X of the frame is right (the pencil)");
        bool world = true;
        for (int i = 0; i < 12; i++)
        {
            float yaw = i * Mathf.Tau / 12 + .1f;
            var inward = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
            var site = new DanceSite(Vector3.Zero, inward, yaw);
            world &= site.Across.DistanceTo(Sides.LeftInWorld(inward)) < 1e-4f;
            // A car put facing inward has its left (−X of the car) along the frame's +X.
            float heading = site.Heading(up);
            var carLeft = new Basis(Vector3.Up, heading) * Vector3.Left;
            world &= carLeft.DistanceTo(site.Across) < 1e-4f;
        }
        check(world, "Sides: the frame's +X is the left of the world and of a car that drives inward");
        check(
            DancePlans.TileAt(DancePlans.TileOf(0, 0)).X > DancePlans.TileAt(DancePlans.TileOf(4, 0)).X,
            "DancePlans: column 0 of the floor is the left one seen from the gate"
        );
        check(
            DancePlans.Next(DancePlans.TileOf(2, 0), Sides.Turn(0, DanceCard.Heart)) == DancePlans.TileOf(1, 0)
                && DancePlans.Next(DancePlans.TileOf(2, 0), Sides.Turn(0, DanceCard.Pencil)) == DancePlans.TileOf(3, 0),
            "Sides: a heart card steps to the left column, a pencil card to the right one"
        );
        check(
            Sides.CardOf(up, new Vector2(1, 1)) == DanceCard.Heart
                && Sides.CardOf(up, new Vector2(-1, 1)) == DanceCard.Pencil
                && Sides.CardOf(up, new Vector2(.1f, 1)) == DanceCard.Forward
                && Sides.CardOf(up, new Vector2(0, -1)) == null,
            "Sides: a way to the left is a heart card, to the right a pencil card, straight on forward, back none"
        );
        check(
            Sides.Beside(DancePlans.FaceTile, 2, DanceSide.Heart) == DancePlans.Next(DancePlans.FaceTile, 1),
            "Sides: the dancer facing the car has her heart hand on the car's pencil side"
        );
        check(
            Sides.SeatOf(1, true) == 0 && Sides.SeatOf(1, false) == DancePlans.Seats - 1 && Sides.SeatOf(3, false) == 2,
            "Sides: the first guest from the heart sits at the left end, from the pencil at the right end"
        );
        check(
            DancePlans.BoardAt(0).X > DancePlans.BoardAt(5).X && DancePlans.SeatAt(0).X > DancePlans.SeatAt(4).X,
            "DancePlans: boards and seats are counted from the left"
        );
        check(
            DancePlans.RackAt(0).X > 0 && DancePlans.DancerSpot.X < 0 && DancePlans.ConeAt(0).X < 0,
            "DancePlans: the shop and racks on the left, the dancer and the balloons on the right"
        );
    }

    private static void TasksCanBeDone(Action<bool, string> check)
    {
        foreach (var kind in Enum.GetValues<DanceLessonKind>())
        {
            bool holds = true;
            for (int seed = 1; seed <= 200; seed++)
            {
                var tasks = DanceRules.Tasks(kind, seed);
                holds &= kind == DanceLessonKind.Free ? tasks.Length == 0 : tasks.Length > 0;
                foreach (var task in tasks)
                    holds &= task.Kind switch
                    {
                        DanceTaskKind.Balloon => task.Cone is >= 0 and < DancePlans.Cones
                            && task.Side != DanceSide.None,
                        DanceTaskKind.Sort => DancePlans.RackFor(task.Thing) is >= 0 and < DancePlans.Racks,
                        DanceTaskKind.Story => task.Board is >= 0 and < DancePlans.StoryPictures,
                        DanceTaskKind.Number or DanceTaskKind.MirrorNumber => task.Numbers.Length == DancePlans.Boards
                            && task.Numbers[task.Board] == -1
                            && Enumerable
                                .Range(0, DancePlans.Boards)
                                .All(b => task.Numbers[b] == -1 || task.Numbers[b] == task.Number - task.Board + b)
                            && (!task.Mirrored || DancePlans.Turnable(task.Number)),
                        DanceTaskKind.Seat => task.Seat == Sides.SeatOf(task.Ordinal, task.FromLeft)
                            && task.Seat is >= 0 and < DancePlans.Seats,
                        DanceTaskKind.Steps => StripHolds(task),
                        DanceTaskKind.Program => Sides.Walk(task.StartTile, task.StartFacing, task.Cards, task.Pots)
                                is { End: DanceWalkEnd.Walked } walk
                            && walk.Last == task.GoalTile
                            && !task.Pots.Contains(task.GoalTile)
                            && task.Cards.Length <= DancePlans.LessonCards,
                        _ => true,
                    };
                if (kind == DanceLessonKind.Sides)
                    holds &= tasks.Take(2).Select(t => t.Side).Distinct().Count() == 2;
                if (kind == DanceLessonKind.Shoes)
                    holds &= Enumerable
                        .Range(0, DancePlans.Racks)
                        .All(r => tasks.Any(t => DancePlans.RackFor(t.Thing) == r));
                if (kind is DanceLessonKind.Face)
                    holds &= tasks.Select(t => t.Side).Distinct().Count() == 2;
            }
            check(holds, $"DanceRules: every task of the lesson {kind} can be done on seeds 1 to 200");
        }
    }

    /// <summary>A strip stays on the floor, passes no tile twice and starts straight on.</summary>
    private static bool StripHolds(DanceTask task)
    {
        var way = Sides.Way(task.StartTile, task.StartFacing, task.Cards);
        return way.All(tile => tile >= 0)
            && way.Distinct().Count() == way.Length
            && task.Cards.Length > 0
            && task.Cards[0] == DanceCard.Forward
            && task.StartTile / DancePlans.Columns == 0;
    }

    private static void BalloonLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Sides, 4);
        var lesson = new DanceLesson(DanceLessonKind.Sides, tasks);
        var car = new Driver(lesson).Start();
        var first = tasks[0];
        var cone = DancePlans.ConeAt(first.Cone);
        // Keeping the balloon on the wrong side: the car is put back before it.
        float wrongX = cone.X + (first.Side == DanceSide.Heart ? 3 : -3);
        car.Put(new Vector2(wrongX, cone.Y - 5), DancePlans.StartDirection).DriveTo(new Vector2(wrongX, cone.Y + 3));
        check(
            car.Saw(DanceEventKind.BalloonWrong) && lesson.Mistakes == 1 && !lesson.Released(first.Cone),
            "DanceLesson: a balloon kept on the other side is a mistake and the car is put back"
        );
        car.Events.Clear();
        int done = 0;
        foreach (var task in tasks)
        {
            var at = DancePlans.ConeAt(task.Cone);
            // The car drives inward: the heart (left) is +X, so the cone is on its left when the car passes at −X.
            float x = at.X + (task.Side == DanceSide.Heart ? -3 : 3);
            car.Put(new Vector2(x, at.Y - 5), DancePlans.StartDirection).DriveTo(new Vector2(x, at.Y + 3));
            done += lesson.Released(task.Cone) ? 1 : 0;
        }
        check(
            done == tasks.Length && lesson.Over && car.Saw(DanceEventKind.Finished) && lesson.Earned,
            "DanceLesson: every balloon passed on the side said flies away and the lesson is done"
        );
    }

    private static void ShoesLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Shoes, 9);
        var lesson = new DanceLesson(DanceLessonKind.Shoes, tasks);
        var car = new Driver(lesson).Start();
        car.Visit(new DanceSpot(DanceSpotKind.Rack, 0));
        check(car.Saw(DanceEventKind.NoCargo), "DanceLesson: a rack before the counter asks for the counter first");
        car.Visit(new DanceSpot(DanceSpotKind.Counter));
        check(
            car.Saw(DanceEventKind.Loaded) && lesson.Cargo?.Thing == tasks[0].Thing,
            "DanceLesson: the counter loads the first thing"
        );
        int wrong = Enumerable.Range(0, DancePlans.Racks).First(r => r != DancePlans.RackFor(tasks[0].Thing));
        car.Events.Clear();
        car.Visit(new DanceSpot(DanceSpotKind.Rack, wrong));
        check(
            car.Saw(DanceEventKind.RackWrong) && lesson.Mistakes == 1 && lesson.Cargo != null,
            "DanceLesson: a wrong rack is a mistake and the thing stays on the trailer"
        );
        foreach (var task in tasks)
        {
            if (lesson.Cargo == null)
                car.Visit(new DanceSpot(DanceSpotKind.Counter));
            car.Visit(new DanceSpot(DanceSpotKind.Rack, DancePlans.RackFor(task.Thing)));
        }
        check(
            lesson.Over && lesson.Racks.Sum() == tasks.Length && lesson.Racks[2] == 2,
            "DanceLesson: left things go to the heart, right ones to the pencil, the sock and the cap to the basket"
        );
    }

    private static void RowLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Row, 11);
        var lesson = new DanceLesson(DanceLessonKind.Row, tasks);
        var car = new Driver(lesson).Start();
        car.Visit(new DanceSpot(DanceSpotKind.Board, 2));
        check(car.Saw(DanceEventKind.StoryWrong), "DanceLesson: the story is not read from its third picture");
        // Standing across the board does not take it.
        car.Events.Clear();
        car.Visit(new DanceSpot(DanceSpotKind.Board, 0), new Vector2(1, 0));
        check(car.Saw(DanceEventKind.TurnToFace) && !lesson.Read(0), "DanceLesson: a board is read only facing it");
        foreach (var task in tasks)
        {
            var spot = task.Kind switch
            {
                DanceTaskKind.Seat => new DanceSpot(DanceSpotKind.Seat, task.Seat),
                _ => new DanceSpot(DanceSpotKind.Board, task.Board),
            };
            car.Visit(spot);
        }
        check(
            lesson.Over && Enumerable.Range(0, DancePlans.StoryPictures).All(lesson.Read) && lesson.Mistakes == 1,
            "DanceLesson: the story read from the left, the numbers put and the ribbons given finish the row"
        );
    }

    private static void MirrorLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Mirror, 5);
        var lesson = new DanceLesson(DanceLessonKind.Mirror, tasks);
        var car = new Driver(lesson).Start();
        var shoe = tasks[0].Thing;
        car.Visit(new DanceSpot(DanceSpotKind.Talk));
        check(car.Saw(DanceEventKind.NotMirrored), "DanceLesson: the same shoe as the dancer's is not her pair");
        float x = (DancePlans.MirrorFrom + DancePlans.MirrorTo) / 2;
        car.Put(new Vector2(x, DancePlans.MirrorAlong - 6), DancePlans.StartDirection);
        car.DriveTo(new Vector2(x, DancePlans.MirrorAlong + 4));
        check(
            car.Saw(DanceEventKind.MirrorPassed) && lesson.Cargo?.Thing == DancePlans.Mirrored(shoe),
            "DanceLesson: the mirror turns a left shoe into a right one"
        );
        car.DriveTo(new Vector2(x, DancePlans.MirrorAlong - 6));
        check(
            lesson.Cargo?.Thing == DancePlans.Mirrored(shoe),
            "DanceLesson: driving back through the mirror toward the gate turns nothing"
        );
        car.Visit(new DanceSpot(DanceSpotKind.Talk));
        check(car.Saw(DanceEventKind.Delivered) && lesson.Done == 1, "DanceLesson: the turned shoe is her pair");
        foreach (var task in tasks.Skip(1))
        {
            if (task.Kind == DanceTaskKind.MirrorWing || task.Mirrored || task.Kind == DanceTaskKind.MirrorShoe)
            {
                car.Put(new Vector2(x, DancePlans.MirrorAlong - 6), DancePlans.StartDirection);
                car.DriveTo(new Vector2(x, DancePlans.MirrorAlong + 4));
            }
            car.Visit(
                task.Kind switch
                {
                    DanceTaskKind.MirrorWing => new DanceSpot(DanceSpotKind.Stage),
                    DanceTaskKind.MirrorShoe => new DanceSpot(DanceSpotKind.Talk),
                    _ => new DanceSpot(DanceSpotKind.Board, task.Board),
                }
            );
        }
        check(
            lesson.Over && lesson.Butterfly,
            "DanceLesson: the wing, the numbers and the last shoe finish the mirror"
        );
    }

    private static void StepsLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Steps, 13);
        var lesson = new DanceLesson(DanceLessonKind.Steps, tasks);
        var car = new Driver(lesson).Start();
        var task = tasks[0];
        // A wrong first step: the strip begins straight on, so a step to the side is wrong.
        var start = car.At;
        car.DriveTo(start + DancePlans.DirectionOf(Sides.Turn(0, DanceCard.Pencil)) * 4.6f);
        check(
            car.Saw(DanceEventKind.StepWrong) && lesson.StepsDone == 0 && car.At == DancePlans.TileAt(task.StartTile),
            "DanceLesson: a step to the side where the card says straight on is wrong and the car goes back"
        );
        foreach (var strip in tasks)
            car.Dance(strip.Cards);
        check(
            lesson.Over && car.Events.Count(e => e.Kind == DanceEventKind.StepRight) == tasks.Sum(t => t.Cards.Length),
            "DanceLesson: the strips of 3, 5 and 7 cards are danced card by card"
        );
    }

    private static void FaceLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Face, 17);
        var lesson = new DanceLesson(DanceLessonKind.Face, tasks);
        var car = new Driver(lesson).Start();
        check(lesson.Dancer is { Facing: 0 }, "DanceLesson: in the first hands the dancer has her back to the car");
        foreach (var task in tasks.Take(2))
            car.DriveTo(DancePlans.TileAt(lesson.FaceTiles(task).Right)).Stand(1.5f);
        var facing = tasks[2];
        check(lesson.DancerFacesCar && lesson.Dancer is { Facing: 2 }, "DanceLesson: then she looks at the car");
        check(
            lesson.FaceTiles(facing).Right == Sides.Beside(DancePlans.FaceTile, 2, facing.Side),
            "DanceLesson: facing the car, her hand of a side is on the car's other side"
        );
        for (int i = 0; i < DancePlans.FaceHelp; i++)
            car.DriveTo(DancePlans.TileAt(lesson.FaceTiles(facing).Wrong)).Stand(1.5f);
        check(
            car.Saw(DanceEventKind.TurnedBack) && !lesson.DancerFacesCar,
            "DanceLesson: after three wrong hands she turns her back to help"
        );
        foreach (var task in tasks.Skip(2))
            car.DriveTo(DancePlans.TileAt(lesson.FaceTiles(lesson.Task!).Right)).Stand(1.5f);
        check(lesson.Over, "DanceLesson: the hands and the steps face to face finish the lesson");
    }

    private static void ProgramLesson(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Program, 21);
        var lesson = new DanceLesson(DanceLessonKind.Program, tasks);
        var car = new Driver(lesson).Start();
        check(lesson.StripOpen && car.Saw(DanceEventKind.ProgramOpen), "DanceLesson: the pup's task opens the strip");
        // A strip that runs off the floor or misses the flower: the pup bumps and the strip opens again.
        var first = tasks[0];
        var wrong = Enumerable.Repeat(DanceCard.Forward, DancePlans.Rows + 1).ToArray();
        foreach (var card in wrong.Take(DancePlans.LessonCards))
            lesson.AddCard(card);
        car.Take(lesson.Go());
        car.Stand(10);
        check(
            car.Saw(DanceEventKind.Bumped) && lesson.StripOpen && lesson.Done == 0,
            "DanceLesson: a strip that misses the flower opens again"
        );
        while (lesson.Strip.Count > 0)
            lesson.RemoveCard();
        foreach (var task in tasks)
        {
            foreach (var card in task.Cards)
                lesson.AddCard(card);
            car.Take(lesson.Go());
            car.Stand(10);
        }
        check(
            lesson.Over && car.Events.Count(e => e.Kind == DanceEventKind.Walked) == tasks.Length && lesson.Earned,
            "DanceLesson: the strips of the solutions walk the pup to every flower"
        );
        check(first.Cards.Length == 2, "DanceRules: the first way of the pup has two cards");
        var free = new DanceLesson(DanceLessonKind.Free, Array.Empty<DanceTask>(), new[] { DanceCard.Heart });
        var dancer = new Driver(free).Start();
        free.AddCard(DanceCard.Forward);
        dancer.Take(free.Go());
        dancer.Stand(6);
        check(
            dancer.Saw(DanceEventKind.Danced) && free.Strip.Count == 2 && free.StripOpen && !free.Over,
            "DanceLesson: the free dances keep the strip from the save and dance it again and again"
        );
    }

    private static void BallMistakes(Action<bool, string> check)
    {
        var tasks = DanceRules.Tasks(DanceLessonKind.Ball, 23);
        var lesson = new DanceLesson(DanceLessonKind.Ball, tasks);
        var car = new Driver(lesson).Start();
        int wrong = Enumerable.Range(0, DancePlans.Seats).First(s => s != tasks[0].Seat);
        for (int i = 0; i <= DancePlans.BallMistakes; i++)
            car.Visit(new DanceSpot(DanceSpotKind.Seat, wrong));
        check(
            lesson.Mistakes == DancePlans.BallMistakes + 1 && !lesson.Earned,
            "DanceLesson: the ball with three mistakes earns no stamp"
        );
    }

    private static void SavesRefused(Action<bool, string> check)
    {
        static SaveData With(Action<DanceSave> change)
        {
            var data = new SaveData();
            change(data.Dance);
            return data;
        }
        check(!OutlandRules.HasInvalidDance(new SaveData()), "OutlandRules: a save without the dance meadow is fine");
        check(
            OutlandRules.HasInvalidDance(With(d => d.Stamps[3] = true)),
            "OutlandRules: a stamp of the dance card without the one before it is refused"
        );
        check(
            OutlandRules.HasInvalidDance(With(d => d.Program = new[] { 0, 1 })),
            "OutlandRules: a free dance before the card is full is refused"
        );
        check(
            !OutlandRules.HasInvalidDance(
                With(d =>
                {
                    Array.Fill(d.Stamps, true);
                    d.Program = new[] { 0, 1, 2, 2, 1 };
                })
            ),
            "OutlandRules: a full card with a free dance is fine"
        );
        check(
            OutlandRules.HasInvalidDance(
                With(d =>
                {
                    Array.Fill(d.Stamps, true);
                    d.Program = new[] { 0, 3 };
                })
            ),
            "OutlandRules: a card of an unknown kind is refused"
        );
        check(
            OutlandRules.HasInvalidDance(
                With(d =>
                {
                    Array.Fill(d.Stamps, true);
                    d.Program = new int[DancePlans.FreeCards + 1];
                })
            ),
            "OutlandRules: a free dance longer than the strip is refused"
        );
        check(
            OutlandRules.HasInvalidDance(With(d => d.Stamps = new bool[3])),
            "OutlandRules: a card of three stamps is refused"
        );
        var away = new SaveData { State = GameState.DanceStatus, Nearby = World.DancerId - 1 };
        check(OutlandRules.HasInvalidDance(away), "OutlandRules: the dancer's panel away from her is refused");
        var talking = new SaveData { State = GameState.Challenge, Nearby = World.DancerId };
        check(OutlandRules.HasInvalidDance(talking), "OutlandRules: a question of the dancer is refused");
    }

    /// <summary>A car without a scene: it is put, driven at walking pace in steps of a quarter second and stopped.</summary>
    private sealed class Driver
    {
        private const float Step = .25f;
        private readonly DanceLesson lesson;
        private int resets;

        internal readonly List<DanceEvent> Events = new();

        internal Vector2 At { get; private set; }

        internal Vector2 Look { get; private set; } = DancePlans.StartDirection;

        internal Driver(DanceLesson lesson) => this.lesson = lesson;

        internal Driver Start()
        {
            Put(DancePlans.Start, DancePlans.StartDirection);
            Take(lesson.Begin());
            return this;
        }

        internal bool Saw(DanceEventKind kind) => Events.Any(e => e.Kind == kind);

        /// <summary>Events of the lesson as the game takes them: a reset puts the car where the lesson says.</summary>
        internal void Take(IReadOnlyList<DanceEvent> events)
        {
            bool reset = false;
            foreach (var happened in events)
            {
                Events.Add(happened);
                reset |= happened.Kind == DanceEventKind.Reset;
            }
            if (!reset)
                return;
            resets++;
            Put(lesson.Pose.Point, lesson.Pose.Direction);
        }

        internal Driver Put(Vector2 point, Vector2 look)
        {
            At = point;
            Look = look;
            lesson.Teleported(point);
            return this;
        }

        private void Tick() => Take(lesson.Tick(At, Look, Step).ToArray());

        /// <summary>Drives straight to a point at 6 m/s; a reset of the lesson on the way stops it.</summary>
        internal Driver DriveTo(Vector2 to)
        {
            int before = resets;
            if ((to - At).Length() > 1e-3f)
                Look = (to - At).Normalized();
            while ((to - At).Length() > 1e-3f && resets == before)
            {
                At = At.MoveToward(to, 6 * Step);
                Tick();
            }
            return this;
        }

        internal Driver Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                Tick();
            return this;
        }

        /// <summary>Drives onto a pad from 6 m before it, looking along <paramref name="look"/>, and stands there.</summary>
        internal Driver Visit(DanceSpot spot, Vector2? look = null)
        {
            var way = look ?? DancePlans.StartDirection;
            var pad = DancePlans.PadOf(spot);
            Put(pad - way * 6, way);
            DriveTo(pad);
            Look = way;
            return Stand(1.5f);
        }

        /// <summary>Dances a strip from where the lesson put the car: each card a way of 4.6 m in its direction.</summary>
        internal Driver Dance(IEnumerable<DanceCard> cards)
        {
            int facing = lesson.StepFacing;
            foreach (var card in cards)
            {
                facing = Sides.Turn(facing, card);
                DriveTo(At + DancePlans.DirectionOf(facing) * 4.6f);
            }
            return this;
        }
    }
}
