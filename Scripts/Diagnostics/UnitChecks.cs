using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// <c>--unit-checks</c>: the checks that need no valley, so that they run in a second or two before any world is
/// generated. The committed saves of every version load and round trip, damaged saves are refused, every kind of question
/// has exactly the answers it should, and the actor IDs do not overlap. What needs the game running stays in the other
/// suites.
/// </summary>
internal static class UnitChecks
{
    private static int passed;
    private static int failed;
    private static int files;

    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            passed++;
            return;
        }
        failed++;
        GD.Print("FAIL: " + message);
    }

    /// <summary>Runs every check and returns the exit code.</summary>
    internal static int Run()
    {
        try
        {
            CommittedSaves();
            DamagedSaves();
            Questions();
            ActorRanges();
            CollectionTitles();
            FlatMathMatchesGodot();
            FlatRandomMatchesGodot();
            CompanionPathFollowsTheWay();
            ShapeRules();
            DuoRulesHold();
            FootballRulesHold();
            MazeRulesHold();
            MarketUnitChecks.Run(Check);
            DanceUnitChecks.Run(Check);
            SeasonsUnitChecks.Run(Check);
            MusicUnitChecks.Run(Check);
            IceCreamUnitChecks.Run(Check);
            YearUnitChecks.Run(Check);
            ParentUnitChecks.Run(Check);
            SideUnitChecks.Run(Check);
            StampCardUnitChecks.Run(Check);
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            return 1;
        }
        GD.Print($"UNIT_CHECKS checks={passed + failed} failed={failed}");
        if (failed == 0)
            GD.Print("UNIT_CHECKS_PASSED");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>
    /// The rules and the ball of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>) without a scene: who scores at
    /// each end (an own goal too), which goal is wider, who wins and which results a save may hold; a still ball stays
    /// still, a car that drives into it sends it off ahead of itself and the grass stops it again, a board and a post send
    /// it back, a ball beside the goal is no goal and one between the posts is, and a goal waits for its question.
    /// </summary>
    private static void FootballRulesHold()
    {
        const float L = FootballPlans.HalfLength,
            M = FootballPlans.Mid;
        Check(
            FootballRules.FirstScores(-1) && !FootballRules.FirstScores(1),
            "FootballRules: the first car scores in the orange goal at -X, the second in the blue one, own goals too"
        );
        Check(
            FootballRules.GoalHalf(1, 2, 0) == FootballPlans.WideHalf
                && FootballRules.GoalHalf(-1, 2, 0) == FootballPlans.GoalHalf
                && FootballRules.GoalHalf(1, 3, 2) == FootballPlans.GoalHalf,
            "FootballRules: only the goal of a car two goals ahead is wider"
        );
        Check(
            FootballRules.Winner(5, 3) == true
                && FootballRules.Winner(2, 5) == false
                && FootballRules.Winner(4, 4) == null,
            "FootballRules: five goals win"
        );
        Check(
            FootballRules.ValidResult(5, 0) && !FootballRules.ValidResult(5, 5) && !FootballRules.ValidResult(4, 3),
            "FootballRules: a saved result has one side at five"
        );
        var none = Array.Empty<FootballCar>();
        var ball = new FootballBall();
        ball.Place(FootballPlans.Centre);
        for (int i = 0; i < 60; i++)
            ball.Step(1 / 60f, none, FootballPlans.GoalHalf, FootballPlans.GoalHalf);
        Check(ball.Position == FootballPlans.Centre, "FootballBall: a ball alone stays where it lies");
        // A car drives at 8 m/s along -X into the ball from its +X side.
        ball.Place(FootballPlans.Centre);
        var car = FootballPlans.Centre + new Vector2(FootballPlans.CarHalfLength + FootballPlans.BallRadius + .3f, 0);
        for (int i = 0; i < 30; i++)
        {
            car += new Vector2(-8 / 60f, 0);
            ball.Step(1 / 60f, new[] { new FootballCar(car, new Vector2(-1, 0), new Vector2(-8, 0)) }, 4, 4);
        }
        Check(
            ball.Velocity.X < -8 && ball.Position.X < car.X - FootballPlans.CarHalfLength && ball.LastTouch == 0,
            $"FootballBall: a car pushes the ball ahead of itself, faster than it drives (speed {ball.Velocity.X:0.0})"
        );
        for (int i = 0; i < 60 * 30; i++)
            ball.Step(1 / 60f, none, 4, 4);
        Check(ball.Velocity == Vector2.Zero, "FootballBall: the grass stops a rolling ball");
        ball.Place(new Vector2(0, FootballPlans.Far - 2));
        Roll(ball, new Vector2(0, 10), 20);
        Check(
            ball.Position.Y <= FootballPlans.Far - FootballPlans.BallRadius + .001f && ball.Velocity.Y < 0,
            "FootballBall: the far board sends the ball back"
        );
        ball.Place(new Vector2(L - 3, M + 7));
        int end = Roll(ball, new Vector2(12, 0), 60);
        Check(end == 0 && ball.Velocity.X < 0, "FootballBall: a ball beside the goal bounces off the end board");
        ball.Place(new Vector2(-L + 3, M + 1));
        end = Roll(ball, new Vector2(-12, 0), 60);
        Check(
            end == -1 && ball.InGoal == -1 && ball.Position.X <= -L - FootballPlans.BallRadius,
            "FootballBall: a ball between the posts is a goal once it is over the line"
        );
        ball.Place(new Vector2(L - 3, M + FootballPlans.GoalHalf + .1f));
        Roll(ball, new Vector2(12, 0), 30);
        Check(ball.InGoal == 0 && ball.Velocity.X <= 0, "FootballBall: the post sends the ball back");
        ball.Place(new Vector2(L - 3, M + FootballPlans.GoalHalf + .4f));
        end = Roll(ball, new Vector2(12, 0), 60, FootballPlans.WideHalf);
        Check(end == 1, "FootballBall: the wider goal lets in a ball the usual one does not");
        var match = new FootballMatch();
        match.Begin();
        Check(match.Hold > 0 && match.First == 0, "FootballMatch: a match begins with a kick-off");
        Check(!match.Count(true), "FootballMatch: no point without a goal");
    }

    /// <summary>Rolls a ball sent off at <paramref name="speed"/> for some steps; returns the goal it went into, if any.</summary>
    /// <summary>
    /// The rules of the garden maze for two (<c>docs/MAZE_PLAN.md</c>) without a scene: every garden's tasks on many
    /// seeds have one right plate of three and the others make other numbers to ten; the gates take turns between the
    /// paths and each gate's plates lie on the other path where that car comes before it needs its own next gate; a car
    /// that drives over a plate opens nothing, a wrong plate keeps the gate shut, the right one opens it, and the chest
    /// opens only with every gate open and both cars in the courtyard.
    /// </summary>
    private static void MazeRulesHold()
    {
        foreach (var kind in Enum.GetValues<MazeGardenKind>())
        {
            bool holds = true,
                apart = true;
            for (int seed = 1; seed <= 400; seed++)
            {
                var tasks = MazeRules.Tasks(kind, seed);
                holds &= tasks.Length == MazePlans.GatesOf(kind) && tasks.All(task => MazeRules.Holds(kind, task));
                for (int i = 1; i < tasks.Length; i++)
                    apart &= tasks[i].Target != tasks[i - 1].Target;
            }
            Check(holds, $"MazeRules: every gate of the garden {kind} has one right plate of three, all to ten");
            Check(apart, $"MazeRules: no two gates in a row of the garden {kind} ask the same number");
        }
        var gates = MazePlans.Gates;
        bool turns = true,
            reached = true;
        for (int i = 0; i < gates.Length; i++)
        {
            turns &= gates[i].First == (i % 2 == 0);
            // The car of the plates passed its own gate before this one (none for the first gate) and not the one after.
            bool plateCarFirst = !gates[i].First;
            float after = i == 0 ? MazePlans.Near : gates[i - 1].Z;
            float before = i + 1 < gates.Length ? gates[i + 1].Z : MazePlans.Far;
            foreach (var plate in gates[i].Plates)
                reached &=
                    Mathf.Sign(plate.X) == (plateCarFirst ? 1 : -1)
                    && plate.Y - MazePlans.PlateHalf > after
                    && plate.Y + MazePlans.PlateHalf < before;
        }
        Check(turns, "MazePlans: the gates take turns, the first car's gate first");
        Check(reached, "MazePlans: each gate's plates lie on the other path, before that car needs its next gate");
        var task = new MazeTask(5, new[] { MazeFace.Number(4), MazeFace.Number(5), MazeFace.Number(6) }, 1);
        var run = new MazeRun(MazeGardenKind.Same, new[] { task, task with { Target = 4, Right = 0 } });
        var waiting = gates[0].Middle - new Vector2(0, 3);
        var wrong = gates[0].Plates[0];
        var right = gates[0].Plates[1];
        var events = run.Tick(waiting, wrong + new Vector2(0, -3), .1f);
        Check(
            events.Count == 1 && events[0] is { Kind: MazeEventKind.Waiting, Gate: 0, First: true },
            "MazeRun: the first car waits at its closed gate"
        );
        // Driving over the plates opens nothing.
        for (float t = 0; t < 1; t += .05f)
            events.AddRange(run.Tick(waiting, wrong + new Vector2(0, -3 + t * 12), .05f));
        Check(run.Opened == 0 && events.Count == 1, "MazeRun: a car driving over the plates opens nothing");
        events.Clear();
        for (int i = 0; i < 20; i++)
            events.AddRange(run.Tick(waiting, wrong, .05f));
        Check(
            run.Opened == 0 && events.Count == 1 && events[0].Kind == MazeEventKind.Wrong,
            "MazeRun: a car standing on a wrong plate keeps the gate shut, said once"
        );
        events.Clear();
        run.Teleported();
        for (int i = 0; i < 20; i++)
            events.AddRange(run.Tick(waiting, right, .05f));
        Check(
            run.Opened == 1 && run.IsOpen(0) && !run.IsOpen(1) && run.IsOpen(2) && run.Current == 1,
            "MazeRun: the right plate opens the gate, and the next gate is the second car's; unused gates stand open"
        );
        var courtyard = new Vector2(5, MazePlans.Courtyard + 5);
        events.Clear();
        for (int i = 0; i < 20; i++)
            events.AddRange(run.Tick(courtyard, new Vector2(-5, courtyard.Y), .05f));
        Check(!run.Over, "MazeRun: no chest while a gate is shut");
        run.Teleported();
        for (int i = 0; i < 20; i++)
            events.AddRange(run.Tick(gates[1].Plates[0], new Vector2(-5, courtyard.Y), .05f));
        Check(run.Opened == 2, "MazeRun: the first car opens the second car's gate");
        run.Teleported();
        events.Clear();
        events.AddRange(run.Tick(courtyard, new Vector2(-5, courtyard.Y), .05f));
        Check(
            run.Over && events.Any(happened => happened.Kind == MazeEventKind.Finished),
            "MazeRun: both cars in the courtyard with every gate open open the chest"
        );
    }

    private static int Roll(FootballBall ball, Vector2 speed, int steps, float half = FootballPlans.GoalHalf)
    {
        // A car standing right behind the ball gives it its speed, then goes.
        var behind =
            ball.Position - speed.Normalized() * (FootballPlans.CarHalfLength + FootballPlans.BallRadius - .05f);
        ball.Step(1 / 60f, new[] { new FootballCar(behind, speed.Normalized(), speed) }, half, half);
        int end = 0;
        for (int i = 0; i < steps && end == 0; i++)
            end = ball.Step(1 / 60f, Array.Empty<FootballCar>(), half, half);
        return end;
    }

    /// <summary>
    /// The rules of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>) without a scene: which pairs answer a round, what
    /// the other car needs once one has chosen, how far apart the cars hold the log, and that the rounds of every lesson
    /// can be answered on the leaves of both grids on many seeds; the leaves of a grid do not touch.
    /// </summary>
    private static void DuoRulesHold()
    {
        Check(DuoRules.Right(DuoLessonKind.Same, new(4), 4, 4), "DuoRules: the same number twice answers");
        Check(!DuoRules.Right(DuoLessonKind.Same, new(4), 4, 5), "DuoRules: another number does not");
        Check(DuoRules.Right(DuoLessonKind.Five, new(5), 2, 3), "DuoRules: two and three make five");
        Check(!DuoRules.Right(DuoLessonKind.Ten, new(10), 2, 3), "DuoRules: two and three do not make ten");
        Check(DuoRules.Right(DuoLessonKind.More, new(2), 3, 5), "DuoRules: Tak has two more than Tik");
        Check(DuoRules.Right(DuoLessonKind.More, new(-1), 4, 3), "DuoRules: Tak has one less than Tik");
        Check(DuoRules.Needed(DuoLessonKind.Five, new(5), true, 2) == 3, "DuoRules: Tik has two, Tak needs three");
        Check(DuoRules.Needed(DuoLessonKind.Five, new(3), true, 4) == null, "DuoRules: four is too much for three");
        Check(DuoRules.Needed(DuoLessonKind.More, new(2), false, 5) == 3, "DuoRules: Tak has five, Tik needs three");
        Check(DuoRules.Needed(DuoLessonKind.More, new(3), true, 9) == null, "DuoRules: no leaf has twelve");
        Check(
            DuoRules.Holds(DuoPlans.LogMin, false)
                && DuoRules.Holds(DuoPlans.LogMax, false)
                && !DuoRules.Holds(DuoPlans.LogMin - .1f, false)
                && !DuoRules.Holds(DuoPlans.LogMax + .1f, false),
            "DuoRules: the log holds between its two distances"
        );
        Check(
            DuoRules.Holds(DuoPlans.LogMax + 2, true) && !DuoRules.Holds(DuoPlans.LogMax + 2, false),
            "DuoRules: after three drops the cars may be farther apart"
        );
        bool answerable = true;
        foreach (
            var kind in new[]
            {
                DuoLessonKind.Together,
                DuoLessonKind.Same,
                DuoLessonKind.Five,
                DuoLessonKind.Ten,
                DuoLessonKind.More,
            }
        )
            for (int seed = 0; seed < 200; seed++)
            {
                var tasks = DuoPlans.Tasks(kind, seed);
                answerable &=
                    tasks.Count == DuoPlans.Goal(kind)
                    && tasks.All(task =>
                        Enumerable
                            .Range(0, DuoPlans.Numbers)
                            .Any(tik =>
                                Enumerable.Range(0, DuoPlans.Numbers).Any(tak => DuoRules.Right(kind, task, tik, tak))
                            )
                    );
            }
        Check(answerable, "DuoPlans: every round of every lesson can be answered on many seeds");
        bool apart = true;
        foreach (bool tik in new[] { true, false })
            for (int a = 0; a < DuoPlans.Numbers; a++)
            {
                apart &=
                    DuoPlans.LeafAt(tik, DuoPlans.Leaf(tik, a)) == a
                    && DuoPlans.LeafAt(!tik, DuoPlans.Leaf(tik, a)) == null;
                for (int b = a + 1; b < DuoPlans.Numbers; b++)
                    apart &= DuoPlans.Leaf(tik, a).DistanceTo(DuoPlans.Leaf(tik, b)) > 2 * DuoPlans.OnLeaf;
            }
        Check(apart, "DuoPlans: each leaf is found where it lies, in its own grid only, and no two touch");
    }

    /// <summary>
    /// The rules of the shape yard (<c>docs/SHAPES_PLAN.md</c>) without a scene: the board stacks, puts under and takes
    /// back, its towers match a plan, the house is built piece by piece, a board survives its codes and a broken one is
    /// refused; every hole lets its own solid through, every lesson but the free building has its tasks on every seed and
    /// what goes under the solid in the middle is a cube.
    /// </summary>
    private static void ShapeRules()
    {
        var board = new ShapeBoard();
        var cube = ShapePlans.ShelfPiece(ShapeSolid.Cube);
        var ball = ShapePlans.ShelfPiece(ShapeSolid.Ball);
        board.Put(ShapePlans.Middle, ball);
        board.PutUnder(ShapePlans.Middle, cube);
        Check(
            board[ShapePlans.Middle].SequenceEqual(new[] { cube, ball }),
            "ShapeBoard: a piece put under carries the rest"
        );
        Check(
            board.Take(ShapePlans.Middle) == ball && board.Height(ShapePlans.Middle) == 1,
            "ShapeBoard: the top is taken"
        );
        for (int i = 0; i < ShapePlans.MaxStack; i++)
            board.Put(0, cube);
        Check(!board.Put(0, cube), "ShapeBoard: a tower stops at five");
        var heights = new int[ShapePlans.Cells];
        heights[0] = ShapePlans.MaxStack;
        heights[ShapePlans.Middle] = 1;
        Check(board.Matches(heights), "ShapeBoard: the towers match their plan");
        var copy = ShapeBoard.FromCodes(board.ToCodes());
        Check(
            copy.ToCodes().SelectMany(c => c).SequenceEqual(board.ToCodes().SelectMany(c => c)),
            "ShapeBoard: codes round trip"
        );
        Check(ShapeBoard.ValidCodes(board.ToCodes()), "ShapeBoard: its codes are valid");
        Check(!ShapeBoard.ValidCodes(new int[8][]), "ShapeBoard: eight cells are refused");
        Check(
            ShapePiece.FromCode(7) == null && ShapePiece.FromCode(-1) == null,
            "ShapePiece: a code of no piece is none"
        );
        var house = new ShapeBoard();
        var target = ShapePlans.HouseTarget();
        for (int cell = 0; cell < ShapePlans.Cells; cell++)
            foreach (var piece in target[cell])
            {
                Check(
                    house.NextOf(target, cell, piece) && !house.NextOf(target, cell, ball),
                    $"House: {piece.Solid} next"
                );
                house.Put(cell, piece);
            }
        Check(house.Is(target), "House: built piece by piece it is the house");
        foreach (var hole in Enum.GetValues<ShapeHole>())
            Check(
                ShapePlans.Fits(ShapePlans.PrintedBy(hole), hole),
                $"Holes: the {hole} hole lets its own solid through"
            );
        foreach (var relation in Enum.GetValues<ShapeRelation>())
            Check(ShapePlans.CellsOf(relation).Length > 0, $"Places: {relation} has its cells");
        foreach (int seed in new[] { 1, 42, 7421, 99991 })
        foreach (var kind in Enum.GetValues<ShapeLessonKind>().Where(kind => kind != ShapeLessonKind.Free))
        {
            var tasks = ShapePlans.Tasks(kind, seed);
            Check(tasks.Length > 0, $"Lessons: {kind} has its tasks on seed {seed}");
            Check(
                tasks
                    .Where(task => task.Relation == ShapeRelation.Under && task.Kind == ShapeTaskKind.Place)
                    .All(task => task.Solid == ShapeSolid.Cube),
                $"Lessons: under the solid in the middle goes a cube on seed {seed}"
            );
        }
    }

    /// <summary>
    /// The companions walk along the way the car drove, not in a fixed place behind it: right after a sharp turn a pet
    /// far back is still on the old straight, a car that reverses takes its way back, and a car that has not driven
    /// leaves a straight way out of its rear.
    /// </summary>
    private static void CompanionPathFollowsTheWay()
    {
        var path = new CompanionPath();
        var empty = path.Sample(Vector3.Zero, Vector3.Back, 6, out var straight);
        Check(
            empty.IsEqualApprox(new Vector3(0, 0, 6)) && straight.IsEqualApprox(Vector3.Forward),
            "CompanionPath: with no way yet a pet walks straight behind the car"
        );

        // Northwards (-Z) for 30 m, then a quarter circle of radius 6 to the east (+X).
        var car = Vector3.Zero;
        for (float z = 30; z >= 0; z -= .25f)
            path.Record(car = new Vector3(0, 0, z), Vector3.Back);
        var center = new Vector3(6, 0, 0);
        for (float angle = 0; angle <= Mathf.Pi / 2 + .001f; angle += .02f)
        {
            car = center + new Vector3(-Mathf.Cos(angle), 0, -Mathf.Sin(angle)) * 6;
            path.Record(car, new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)));
        }
        var back = Vector3.Left;
        float arc = Mathf.Pi * 3;
        var far = path.Sample(car, back, arc + 10, out var farForward);
        Check(
            Mathf.Abs(far.X) < .05f && Mathf.Abs(far.Z - 10) < .3f && farForward.Dot(Vector3.Forward) > .99f,
            $"CompanionPath: a pet far back is still on the straight before the turn ({far}, {farForward})"
        );
        var near = path.Sample(car, back, 2, out var nearForward);
        Check(
            near.X > 3 && near.Z < -5 && nearForward.Dot(Vector3.Right) > .9f,
            $"CompanionPath: a pet close behind has already come round the bend ({near}, {nearForward})"
        );

        // A car that drives 20 m north and backs up 3 m takes back the way it reversed over, so the way still leaves
        // its rear instead of running through the car to where it was.
        path.Clear();
        for (float z = 0; z >= -20; z -= .25f)
            path.Record(new Vector3(0, 0, z), Vector3.Back);
        for (float z = -19.8f; z <= -17; z += .2f)
            path.Record(new Vector3(0, 0, z), Vector3.Back);
        var backed = new Vector3(0, 0, -17);
        var behind = path.Sample(backed, Vector3.Back, 1, out _);
        Check(
            Mathf.Abs(behind.Z - (-16)) < .05f,
            $"CompanionPath: after reversing the way still goes out of the car's rear ({behind})"
        );

        var jump = backed + new Vector3(100, 0, 0);
        path.Record(jump, Vector3.Back);
        var jumped = path.Sample(jump, Vector3.Back, 5, out _);
        Check(jumped.IsEqualApprox(jump + Vector3.Back * 5), "CompanionPath: a jump of the car forgets the old way");
    }

    /// <summary>
    /// The world searches, the grass and the road surface compute in plain floats (<see cref="FlatMath"/>) what they
    /// used to compute with Godot's vectors, and the valley must come out the same, bit for bit: on random input every
    /// form gives exactly what the Godot method gives.
    /// </summary>
    private static void FlatMathMatchesGodot()
    {
        var random = new Random(7);
        float Next() =>
            random.Next(8) switch
            {
                0 => (float)(random.NextDouble() * 2 - 1) * 1e-3f,
                1 => random.Next(-600, 600),
                2 => (float)random.NextDouble() * 1e5f - 5e4f,
                _ => (float)(random.NextDouble() * 1400 - 700),
            };
        static bool Same(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
        var wrong = new int[12];
        for (int i = 0; i < 200_000; i++)
        {
            float a = Next(),
                b = Next(),
                c = Next(),
                d = Next(),
                e = Next(),
                f = Next();
            float weight = (float)random.NextDouble() * 1.2f - .1f;
            float low = Math.Min(c, d),
                high = Math.Max(c, d);
            if (!Same(FlatMath.Length(a, b), new Vector2(a, b).Length()))
                wrong[0]++;
            if (!Same(FlatMath.Lerp(a, b, weight), Mathf.Lerp(a, b, weight)))
                wrong[1]++;
            if (!Same(FlatMath.Clamp(a, low, high), Mathf.Clamp(a, low, high)))
                wrong[2]++;
            var p = new Vector2(a, b);
            var from = new Vector2(c, d);
            var delta = new Vector2(e, f) - from;
            float t = Mathf.Clamp((p - from).Dot(delta) / delta.LengthSquared(), 0, 1);
            if (!Same(FlatMath.SegmentDistance(a, b, c, d, e, f), p.DistanceTo(from + delta * t)))
                wrong[3]++;
            // The forms written out where they are used: squared distance, 3D distance, cross product, transform.
            if (!Same((a - c) * (a - c) + (b - d) * (b - d), p.DistanceSquaredTo(from)))
                wrong[4]++;
            float dx = a - d,
                dy = b - e,
                dz = c - f;
            if (!Same(MathF.Sqrt(dx * dx + dy * dy + dz * dz), new Vector3(a, b, c).DistanceTo(new Vector3(d, e, f))))
                wrong[5]++;
            if (!Same(a * d - b * c, new Vector2(a, b).Cross(new Vector2(c, d))))
                wrong[6]++;
            var transform = new Transform3D(
                new Basis(Vector3.Up, a * .01f).Scaled(new Vector3(1.3f, 1, .7f)),
                new Vector3(b, c, d)
            );
            var point = new Vector3(e, f, a);
            var moved = transform * point;
            var rows = transform.Basis;
            if (
                !Same(rows.Row0.X * e + rows.Row0.Y * f + rows.Row0.Z * a + transform.Origin.X, moved.X)
                || !Same(rows.Row2.X * e + rows.Row2.Y * f + rows.Row2.Z * a + transform.Origin.Z, moved.Z)
            )
                wrong[7]++;
            if (!Same(MathF.Floor(a), Mathf.Floor(a)) || (int)MathF.Floor(a / 16) != Mathf.FloorToInt(a / 16))
                wrong[8]++;
            if (!Same(MathF.Abs(a), Mathf.Abs(a)) || !Same(MathF.Sin(a), Mathf.Sin(a)))
                wrong[9]++;
            if (!Same(Math.Max(a, b), Mathf.Max(a, b)) || !Same(Math.Min(a, b), Mathf.Min(a, b)))
                wrong[10]++;
            var inward = new Vector3(c, d * .01f, e).Normalized();
            var offset = new Vector3(a - f, 0, b - c);
            float along = offset.Dot(inward),
                across = offset.Dot(Vector3.Up.Cross(inward));
            float alongMin = -weight * 20,
                alongMax = weight * 30,
                acrossMax = weight * 15;
            bool inside = along >= alongMin && along <= alongMax && Mathf.Abs(across) <= acrossMax;
            if (
                !Same(FlatMath.Dot(a, b, c, d, e, f), new Vector3(a, b, c).Dot(new Vector3(d, e, f)))
                || FlatMath.InRectangle(a, b, f, c, inward.X, inward.Y, inward.Z, alongMin, alongMax, acrossMax)
                    != inside
            )
                wrong[11]++;
            // The same rectangle test with the point at the edge, where the rounding decides.
            float edgeX = f + inward.X * alongMax,
                edgeZ = c + inward.Z * alongMax;
            var edgeOffset = new Vector3(edgeX - f, 0, edgeZ - c);
            bool edgeInside =
                edgeOffset.Dot(inward) >= alongMin
                && edgeOffset.Dot(inward) <= alongMax
                && Mathf.Abs(edgeOffset.Dot(Vector3.Up.Cross(inward))) <= acrossMax;
            if (
                FlatMath.InRectangle(edgeX, edgeZ, f, c, inward.X, inward.Y, inward.Z, alongMin, alongMax, acrossMax)
                != edgeInside
            )
                wrong[11]++;
        }
        string[] names =
        {
            "Length",
            "Lerp",
            "Clamp",
            "SegmentDistance",
            "squared distance",
            "3D distance",
            "cross product",
            "transform",
            "floor",
            "abs and sin",
            "min and max",
            "site rectangle",
        };
        for (int i = 0; i < names.Length; i++)
            Check(wrong[i] == 0, $"FlatMath: {names[i]} gives what Godot gives ({wrong[i]} differ)");
        FlatBasisMatchesGodot(random);
    }

    /// <summary>The tree drawing's rotations and scalings (<see cref="FlatBasis"/>) give what Godot's give, bit for bit.</summary>
    /// <summary>The grass draws its blades from <see cref="FlatRandom"/>, which must give Godot's numbers.</summary>
    private static void FlatRandomMatchesGodot()
    {
        static bool Same(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
        var random = new Random(7);
        var wrong = new int[3];
        for (int run = 0; run < 2000; run++)
        {
            // Seeds as the grass makes them, and any 64-bit number.
            ulong seed =
                run % 2 == 0
                    ? unchecked((ulong)(random.Next(1, int.MaxValue) + random.Next(-40, 40) * 73856093L))
                    : ((ulong)random.NextInt64() << 1) | (uint)random.Next(2);
            var godot = new RandomNumberGenerator { Seed = seed };
            var flat = new FlatRandom(seed);
            for (int i = 0; i < 200; i++)
            {
                switch (i % 3)
                {
                    case 0:
                        if (!Same(godot.Randf(), flat.Randf()))
                            wrong[0]++;
                        break;
                    case 1:
                        float from = (float)(random.NextDouble() * 20 - 10),
                            to = from + (float)(random.NextDouble() * 10);
                        if (!Same(godot.RandfRange(from, to), flat.RandfRange(from, to)))
                            wrong[1]++;
                        break;
                    default:
                        if (godot.Randi() != flat.Next())
                            wrong[2]++;
                        break;
                }
            }
        }
        string[] names = { "Randf", "RandfRange", "Randi" };
        for (int i = 0; i < names.Length; i++)
            Check(wrong[i] == 0, $"FlatRandom: {names[i]} gives what Godot gives ({wrong[i]} differ)");
    }

    private static void FlatBasisMatchesGodot(Random random)
    {
        float Angle() => (float)(random.NextDouble() * 14 - 7);
        float Size() => (float)(random.NextDouble() * 3);
        Vector3 Axis() =>
            random.Next(4) switch
            {
                0 => Vector3.Up,
                1 => Vector3.Forward,
                _ => new Vector3(Angle(), Angle(), Angle()).Normalized(),
            };
        static bool Same(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
        static bool SameVector(Vector3 a, Vector3 b) => Same(a.X, b.X) && Same(a.Y, b.Y) && Same(a.Z, b.Z);
        static bool SameBasis(Basis a, Basis b) =>
            SameVector(a.Row0, b.Row0) && SameVector(a.Row1, b.Row1) && SameVector(a.Row2, b.Row2);
        var wrong = new int[5];
        for (int i = 0; i < 100_000; i++)
        {
            var axis = Axis();
            float angle = Angle();
            if (!SameBasis(FlatBasis.AxisAngle(axis, angle), new Basis(axis, angle)))
                wrong[0]++;
            var left = new Basis(Axis(), Angle()).Scaled(new Vector3(Size(), Size(), Size()));
            var right = new Basis(Axis(), Angle());
            if (!SameBasis(FlatBasis.Multiply(left, right), left * right))
                wrong[1]++;
            var turn = Axis();
            float by = Angle();
            if (!SameBasis(FlatBasis.Rotated(left, turn, by), left.Rotated(turn, by)))
                wrong[2]++;
            var scale = new Vector3(Size(), Size(), Size());
            if (
                !SameBasis(FlatBasis.ScaledLocal(left, scale), left.ScaledLocal(scale))
                || !SameBasis(FlatBasis.ScaledLocal(Basis.Identity, scale), Basis.Identity.ScaledLocal(scale))
            )
                wrong[3]++;
            var v = new Vector3(Angle(), Angle(), Angle());
            if (!SameVector(FlatBasis.Times(left, v), left * v))
                wrong[4]++;
        }
        string[] names = { "axis and angle", "product", "Rotated", "ScaledLocal", "basis times vector" };
        for (int i = 0; i < names.Length; i++)
            Check(wrong[i] == 0, $"FlatBasis: {names[i]} gives what Godot gives ({wrong[i]} differ)");
    }

    /// <summary>
    /// Every collected item has a name for signs and panels beside the form used after "přivez": the same number, and a
    /// name, so it starts with a capital letter.
    /// </summary>
    private static void CollectionTitles()
    {
        var sets = new (string Set, string[] Names, string[] Titles)[]
        {
            ("animals", Settlement.Village.FarmNames, Settlement.Village.FarmTitles),
            ("flowers", Settlement.Village.FlowerNames, Settlement.Village.FlowerTitles),
            ("gems", Settlement.Village.GemNames, Settlement.Village.GemTitles),
            ("toys", Settlement.Village.ToyNames, Settlement.Village.ToyTitles),
        };
        foreach (var (set, names, titles) in sets)
        {
            Check(names.Length == titles.Length, $"{set}: every name has a title");
            Check(
                titles.All(title => title.Length > 0 && char.IsUpper(title[0])),
                $"{set}: titles are names and start with a capital letter"
            );
        }
    }

    private static string Scratch() => DiagnosticArtifacts.PathFor($"unit-checks/{files++}.json");

    /// <summary>
    /// Every committed save loads, serialises to the same JSON after a round trip, and a save of the current version is
    /// exactly the file that was read (nothing is repaired in it). A save of version 4 loses no field on its way into
    /// the sections: flattened again it is the file.
    /// </summary>
    private static void CommittedSaves()
    {
        string root = ProjectSettings.GlobalizePath("res://Tests/Saves");
        Check(LegacySaves.CoversEverySection(), "every field of every section has the flat field it came from");
        int count = 0;
        foreach (string folder in Directory.GetDirectories(root, "v*").Order())
        foreach (string file in Directory.GetFiles(folder, "*.json").Order())
        {
            string name = Path.GetFileName(folder) + "/" + Path.GetFileNameWithoutExtension(file);
            var data = SaveStore.Read(file);
            Check(data != null, $"{name} loads");
            if (data == null)
                continue;
            count++;
            string json = JsonSerializer.Serialize(data);
            Check(
                JsonSerializer.Serialize(JsonSerializer.Deserialize<SaveData>(json)) == json,
                $"{name} serialises to the same JSON after a round trip"
            );
            var original = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            if (folder.EndsWith("v5"))
                Check(
                    JsonNode.DeepEquals(LegacySaves.WithoutAddedFields(JsonNode.Parse(json)!, original), original),
                    $"{name} is what the game writes"
                );
            if (folder.EndsWith("v4"))
            {
                var flat = LegacySaves.FromCurrent(data, SaveDataV4.LastVersion);
                var moved = new[] { "Seed", "State", "Nearby" }.Concat(LegacySaves.Fields.Select(f => f.Flat));
                var different = moved
                    .Where(key =>
                        !JsonNode.DeepEquals(
                            LegacySaves.WithoutAddedCards(key, flat[key], original[key]),
                            original[key]
                        )
                    )
                    .ToList();
                Check(different.Count == 0, $"{name} loses no field: {string.Join(", ", different)}");
            }
        }
        Check(count >= 117, $"{count} committed saves were read");
        foreach (string folder in new[] { "v4", "v5" })
        {
            var old = SaveStore.Read(Path.Combine(root, folder, "exploring.json"))!;
            Check(
                !old.Quiz.Offered.HasFlag(QuizType.Compare) && old.Quiz.EnabledTypes().HasFlag(QuizType.Compare),
                $"{folder}/exploring: comparing numbers, which the save did not know, is switched on when it loads"
            );
            Check(
                old.Quiz.EnabledTypes().HasFlag(QuizType.Sequence),
                $"{folder}/exploring: rows of numbers, which the save did not know, are switched on when it loads"
            );
            Check(
                old.Quiz.EnabledTypes().HasFlag(QuizType.Claps),
                $"{folder}/exploring: words to clap, which the save did not know, are switched on when it loads"
            );
            Check(
                old.Quiz.EnabledTypes().HasFlag(QuizType.Sides),
                $"{folder}/exploring: left and right, which the save did not know, is switched on when it loads"
            );
            old.Quiz.Offered = QuizType.All;
            old.Quiz.Types = QuizType.Math;
            Check(old.Quiz.EnabledTypes() == QuizType.Math, "a kind of quiz that the player switched off stays off");
        }
    }

    /// <summary>One thing is wrong with an otherwise good save, and the game refuses it.</summary>
    private static void DamagedSaves()
    {
        string exploring = Path.Combine(ProjectSettings.GlobalizePath("res://Tests/Saves"), "v5", "exploring.json");
        JsonObject Base() => JsonNode.Parse(File.ReadAllText(exploring))!.AsObject();
        bool Refused(Action<JsonObject> damage)
        {
            var save = Base();
            damage(save);
            string path = Scratch();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, save.ToJsonString());
            return SaveStore.Read(path) == null;
        }
        Check(!Refused(_ => { }), "the save before it is damaged is accepted");
        Check(Refused(s => s["Seed"] = 0), "a seed of zero");
        Check(Refused(s => s["Version"] = SaveData.CurrentVersion + 1), "a version from the future");
        Check(Refused(s => s["State"] = (int)GameState.Title), "the title screen as the saved state");
        Check(Refused(s => s["State"] = (int)GameState.Paused), "a pause as the saved state");
        Check(Refused(s => s["State"] = 99), "a state that does not exist");
        Check(Refused(s => s["Nearby"] = 999), "a character that does not exist");
        Check(Refused(s => s["Economy"]!["Coins"] = -1), "negative coins");
        Check(Refused(s => s["Economy"] = null), "a missing section");
        Check(Refused(s => s["Quiz"]!["Types"] = 0), "no kind of question switched on");
        Check(Refused(s => s["Vehicle"]!["Position"] = new JsonArray(1, 2)), "a position of two numbers");
        Check(Refused(s => s["Events"]!["Wins"] = new JsonArray(1)), "wins of one course");
        Check(Refused(s => s["Roadside"]!["Animals"] = new JsonArray(true, false)), "two roadside friends");
        Check(Refused(s => s["Village"]!["HouseLevels"] = new JsonArray(0, 0, 0)), "three houses");
        Check(
            Refused(s => s["Buildings"]!["Stages"] = new JsonArray(0, 0, 0, BuildPlans.Trips + 1)),
            "eleven deliveries"
        );
        Check(
            Refused(s => s["Task"]!["Trip"] = JsonNode.Parse("{\"Kind\":\"bogus\",\"Index\":0,\"Loaded\":false}")),
            "a trip of a kind that does not exist"
        );
        Check(
            Refused(s => s["Task"]!["Trip"] = JsonNode.Parse("{\"Kind\":\"build\",\"Index\":9,\"Loaded\":false}")),
            "a trip to a fifth building"
        );
        bool RefusedRow(int start, int step, string options)
        {
            string row =
                $"{{\"$type\":\"sequence\",\"Start\":{start},\"Step\":{step},\"Gaps\":[1,3],\"Options\":{options}}}";
            return Refused(s => s["Quiz"]!["Challenge"] = JsonNode.Parse(row));
        }
        Check(!RefusedRow(2, 2, "[[4,8],[8,4],[5,9]]"), "a sound row of numbers is accepted");
        Check(RefusedRow(4, 2, "[[6,10],[10,6],[7,11]]"), "a row of numbers that goes past ten");
        Check(RefusedRow(2, 3, "[[5,11],[11,5],[6,12]]"), "a row of numbers with a step of three");
        Check(RefusedRow(2, 2, "[[4,8],[4,8],[5,9]]"), "a row of numbers with the right answer twice");
        Check(RefusedRow(2, 2, "[[4,8],[8,4]]"), "a row of numbers with two answers");
        bool RefusedClaps(string picture, string segmented) =>
            Refused(s =>
                s["Quiz"]!["Challenge"] = JsonNode.Parse(
                    $"{{\"$type\":\"claps\",\"PictureId\":\"{picture}\",\"Segmented\":\"{segmented}\"}}"
                )
            );
        Check(!RefusedClaps("cat", "koč-ka"), "a sound word to clap is accepted");
        Check(RefusedClaps("cat", ""), "a word to clap without a word");
        Check(RefusedClaps("", "koč-ka"), "a word to clap without a picture");
        Check(RefusedClaps("cat", "a-b-c-d-e"), "a word to clap with five claps");
        Check(RefusedClaps("cat", "koč--ka"), "a word to clap with an empty syllable");
    }

    /// <summary>
    /// A question has the answers it should: every kind has distinct choices and a right answer, the generators of
    /// one seed give the same questions every time, and a question that checks itself says it is sound.
    /// </summary>
    private static void Questions()
    {
        void Verify(IChallenge question, bool oneAnswer, string kind)
        {
            Check(question.Choices.Distinct().Count() == question.Choices.Count, $"{kind}: the choices are distinct");
            int right = question.Choices.Count(question.Accepts);
            Check(oneAnswer ? right == 1 : right >= 1, $"{kind}: {right} right answers in {question.Expression}");
            Check(
                question is not ReadingChallenge reading || reading.IsValid(),
                $"{kind}: a reading question is sound ({question.Expression})"
            );
            Check(
                question is not SyllableChallenge syllables || syllables.IsValid(),
                $"{kind}: a syllable question is sound ({question.Expression})"
            );
        }
        var math = new ChallengeGenerator(53);
        var letters = new LetterChallengeGenerator(53);
        var syllables = new SyllableChallengeGenerator(53);
        var reading = new ReadingChallengeGenerator(53);
        var compare = new CompareChallengeGenerator(53);
        var sequence = new SequenceChallengeGenerator(53);
        var claps = new ClapChallengeGenerator(53);
        var random = new Random(7);
        var cargo = new[]
        {
            HaulLoad.Stones,
            HaulLoad.Soil,
            HaulLoad.Sand,
            HaulLoad.Logs,
            HaulLoad.Planks,
            HaulLoad.Bricks,
            HaulLoad.Gravel,
        };
        for (int i = 0; i < 300; i++)
        {
            Verify(math.Next(i % 2 == 0), true, "arithmetic");
            Verify(letters.Next(), true, "letters");
            Verify(syllables.Next(), false, "syllables");
            Verify(reading.Next(), true, "reading");
            var comparison = compare.Next();
            Verify(comparison, true, "comparison");
            Check(comparison.IsValid(), "a comparison is sound");
            var row = sequence.Next();
            Verify(row, true, "row of numbers");
            Check(row.IsValid(), $"a row of numbers is sound ({row.Expression})");
            var saved = new SaveData();
            saved.Quiz.Challenge = row;
            var loaded = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(saved))!.Quiz.Challenge;
            Check(
                loaded is SequenceChallenge back
                    && back.IsValid()
                    && back.Expression == row.Expression
                    && back.Choices.Select(back.Label).SequenceEqual(row.Choices.Select(row.Label)),
                "a row of numbers survives a save"
            );
            var clap = claps.Next();
            Verify(clap, true, "word to clap");
            Check(clap.IsValid(), $"a word to clap is sound ({clap.Segmented})");
            var savedClap = new SaveData();
            savedClap.Quiz.Challenge = clap;
            Check(
                JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(savedClap))!.Quiz.Challenge
                    is ClapChallenge clapBack
                    && clapBack == clap,
                "a word to clap survives a save"
            );
            var load = LoadChallenge.Create(random, cargo[i % cargo.Length]);
            Verify(load, true, "loading");
            Check(load.IsValid(), "a loading question is sound");
        }
        var first = new ChallengeGenerator(42);
        var second = new ChallengeGenerator(42);
        bool same = true;
        for (int i = 0; i < 100; i++)
        {
            var a = first.Next(i % 3 == 0);
            var b = second.Next(i % 3 == 0);
            same &= a.Expression == b.Expression && a.Choices.SequenceEqual(b.Choices);
        }
        Check(same, "one seed gives the same arithmetic questions every time");
    }

    /// <summary>The ranges of actor IDs follow one another and do not overlap, in the order the saves rely on.</summary>
    private static void ActorRanges()
    {
        int[] starts =
        {
            ActorIds.FirstResident,
            ActorIds.Farmer,
            ActorIds.Gardener,
            ActorIds.GemCollector,
            ActorIds.Toymaker,
            ActorIds.FirstTrader,
            ActorIds.Witch,
            ActorIds.Sorcerer,
            ActorIds.Bandit,
            ActorIds.Beaver,
            ActorIds.FirstWorks,
            ActorIds.FirstBuilder,
            ActorIds.FirstSource,
            ActorIds.FirstExtraSource,
            ActorIds.FirstPlotResident,
            ActorIds.Glassworks,
        };
        Check(starts.Zip(starts.Skip(1), (a, b) => a < b).All(ok => ok), "the actor ID ranges follow one another");
        Check(
            ActorIds.LastWorks < ActorIds.FirstBuilder
                && ActorIds.LastBuilder < ActorIds.FirstSource
                && ActorIds.LastSource < ActorIds.FirstPlotResident
                && ActorIds.LastPlotResident < ActorIds.Glassworks,
            "the ranges of workers, builders and sources do not overlap"
        );
        Check(
            Enum.GetValues<GameState>().Select(state => (int)state).Distinct().Count()
                == Enum.GetValues<GameState>().Length,
            "no two interaction states have the same number"
        );
    }
}
