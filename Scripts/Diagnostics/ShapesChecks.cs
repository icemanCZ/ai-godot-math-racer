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
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The giraffe's shape yard (<c>docs/SHAPES_PLAN.md</c>): the yard stands beside a road with its fence clear of trees
/// and of other characters and nothing solid on its pads; the card opens its lessons one after another and each is
/// driven as a child would drive it: the store with a wrong shelf, the ramp with a cone that cannot knock the skittles,
/// the prints and the holes with a solid that does not fit and a hole where no hedgehog waits, the places round the
/// solid in the middle with a wrong cell, the turns at the golden circles (the left of the car is checked in the world,
/// not in the yard's frame) and left and right on the board, the rows of the posts, the towers of a plan with one cube
/// too many and a cell where none is to stand, and the house, which gives its stamp only with at most two mistakes and
/// then sends the car to the hedgehogs; eight stamps bring the calf and the flag; the free building is kept in the save;
/// a car that drives away ends a lesson; a save from before the yard loads with an empty card; the damaged saves are
/// turned down.
/// </summary>
public partial class ShapesChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public ShapesChecks(Game game, World world, Vehicle car)
    {
        this.game = game;
        this.world = world;
        this.car = car;
    }

    private static void Check(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    private bool Has(string name) => game.FindChildren(name, "", true, false).Any(node => !node.IsQueuedForDeletion());

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Run();
            GD.Print("SHAPES_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private void Run()
    {
        string path = DiagnosticArtifacts.PathFor("shapes-checks/progress.json");
        void RoundTrip(string what)
        {
            var saved = game.CaptureProgress();
            Check(SaveStore.Write(saved, path), "save written");
            foreach (var rule in SaveRules.All.Where(rule => rule.Invalid(saved)))
                GD.Print($"BROKEN RULE: {rule.Name}");
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), $"save accepted: {what}");
            var loaded = SaveStore.Read(path);
            Check(loaded != null, $"save read back: {what}");
            game.RestoreProgress(loaded!);
            Check(
                JsonSerializer.Serialize(saved) == JsonSerializer.Serialize(game.CaptureProgress()),
                $"the card restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"shapes-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The yard, its giraffe and the calf ----
        var yard = world.ShapeYard;
        var site = world.ShapePlace;
        var giraffe = world.Crane;
        Check(yard != null && site != null && giraffe != null, "the valley has the shape yard");
        Check(world.ActorId(giraffe!) == World.CraneId, $"the giraffe has the ID {World.CraneId}");
        Check(giraffe!.Role is CraneRole, "the giraffe has the crane driver's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the yard opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == giraffe || !world.InShapeYardZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        for (float x = -ShapePlans.FenceAcross + 2; x < ShapePlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < ShapePlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the yard or before its gate");
        var pads = Enumerable
            .Range(0, ShapePlans.Shelves)
            .Select(ShapePlans.ShelfPad)
            .Concat(Enumerable.Range(0, ShapePlans.Cells).Select(ShapePlans.CellPad))
            .Concat(Enumerable.Range(0, ShapePlans.Posts).Select(ShapePlans.PostPad))
            .Concat(Enum.GetValues<ShapeHole>().Select(ShapePlans.HolePad))
            .Concat(ShapePlans.Circles)
            .Append(ShapePlans.RampPad)
            .Append(ShapePlans.PrintPad)
            .Append(ShapePlans.Start)
            .ToArray();
        var blocking = yard!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => pads.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a pad, a cell or a circle ({blocking.Count})");
        var calf = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.GiraffeCalf);
        Check(calf != null && !calf.IsOwned && calf.Collector == giraffe, "the calf waits by the giraffe");
        Check(game.ShapeStamps.All(stamp => !stamp), "the card has no stamp yet");
        Check(!yard.HouseBuilt && !yard.FlagShown, "no house and no flag yet");

        // ---- How the checks drive ----
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        Vector2 Here() => site.ToLocal(car.Position);
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Drives in a line to a point of the yard; the lesson sees a drive, so the stop that follows counts.
        void Go(Vector2 to, float speed = 5)
        {
            var from = Here();
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
            }
        }
        // Stops at a pad: driven away a little first when the car stands on it, so that the stop is a new one.
        void Visit(Vector2 pad)
        {
            if (Here().DistanceTo(pad) < 5)
                Go(pad + (pad.X > 0 ? new Vector2(-8, 0) : new Vector2(8, 0)));
            Go(pad);
            Stand(1.5f);
        }
        ShapeLesson Now() => game.ShapeLessonNow!;
        // A solid of a shelf on the trailer.
        void Load(ShapeSolid solid)
        {
            Visit(ShapePlans.ShelfPad(ShapePlans.ShelfOf(solid)));
            Check(Now().Cargo.Count == 1 && Now().Cargo[^1].Solid == solid, $"the trailer carries {solid}");
        }
        // Little cubes of a bin until the trailer has <paramref name="count"/> of them; the car drives off at once.
        void Cubes(int count, ShapeColor color = ShapeColor.Red)
        {
            var pad = ShapePlans.ShelfPad(ShapePlans.FirstBin + Array.IndexOf(ShapePlans.BinColors, color));
            if (Here().DistanceTo(pad) < 5)
                Go(pad + new Vector2(-8, 0));
            Go(pad);
            for (int i = 0; i < 40 && Now().Cargo.Count(piece => piece.Solid == ShapeSolid.Cube) < count; i++)
                game._Process(Step);
            Check(
                Now().Cargo.Count >= count && Now().Cargo.All(piece => piece.Solid == ShapeSolid.Cube),
                $"the trailer carries {count} little cubes"
            );
            Go(pad + new Vector2(-8, 0));
        }
        void AtGiraffe()
        {
            var p = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        void Open()
        {
            AtGiraffe();
            game.OpenCrane(giraffe);
            Check(game.State == GameState.ShapesStatus && Has("ShapesCard"), "the giraffe shows the card");
        }
        ShapeLesson Begin(int lesson)
        {
            Open();
            Check(Has($"ShapesStart{lesson}") || lesson == 8 && Has("ShapesFree"), $"lesson {lesson + 1} can begin");
            game.BeginShapeLesson(lesson);
            var begun = game.ShapeLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(Here().DistanceTo(ShapePlans.Start) < 1, "the car waits inside the gate");
            Check(game.State == GameState.Exploring && game.Trailer.Attached, "with the trailer hitched");
            return begun!;
        }
        void Stamped(int lesson, string what)
        {
            Check(game.ShapeLessonNow == null, $"{what}: the lesson is over");
            Check(game.ShapeStamps[lesson], $"{what} gives the stamp {lesson + 1}");
        }

        // ---- 1. The store ----
        Open();
        Check(Has("ShapesStart0") && !Has("ShapesStart1") && !Has("ShapesFree"), "only the first lesson is open");
        int coins = game.Coins;
        var lesson = Begin(0);
        Stand(.5f);
        Check(Now().Gold && yard.Glowing.Contains(new ShapeSpot(ShapeSpotKind.Shelf, 0)), "the first shelf glows");
        Check(game.ShapesHudShown && game.ShapesHudWanted == Ui.ShapePictureKind.Solid, "the corner shows the solid");
        Visit(ShapePlans.ShelfPad(3));
        Check(lesson.Mistakes == 1 && lesson.Done == 0, "a stop at a wrong shelf is a mistake and asks again");
        while (game.ShapeLessonNow == lesson)
            Visit(ShapePlans.ShelfPad(ShapePlans.ShelfOf(lesson.Task!.Solid)));
        Stamped(0, "the store");
        Check(
            game.Coins == coins + ShapePlans.StampCoins + (2 * ShapePlans.Solids.Length - 1) * ShapePlans.TaskCoins,
            $"the store pays its stamp and the shelves found at once ({game.Coins - coins})"
        );
        Check(yard.Stamps == 1, "the yard shows one stamp");

        // ---- 2. What rolls ----
        lesson = Begin(1);
        Visit(ShapePlans.RampPad);
        Check(lesson.Done == 0, "the ramp with an empty trailer does nothing");
        Load(ShapeSolid.Ball);
        Visit(ShapePlans.RampPad);
        Check(lesson.Done == 1 && lesson.Cargo.Count == 0, "the ball let go on the ramp is tried");
        Check(yard.Ramp.Rolls > 0, "and the ramp rolls it");
        Load(ShapeSolid.Ball);
        Visit(ShapePlans.RampPad);
        Check(
            lesson.Done == 1 && lesson.Mistakes == 0,
            "another solid than the one asked tries nothing and is no mistake"
        );
        foreach (var solid in new[] { ShapeSolid.Cube, ShapeSolid.Cylinder, ShapeSolid.Cone })
        {
            Load(solid);
            Visit(ShapePlans.RampPad);
        }
        Check(lesson.Done == 4 && lesson.Task?.Kind == ShapeTaskKind.Knock, "four solids are tried");
        Load(ShapeSolid.Cone);
        Visit(ShapePlans.RampPad);
        Check(lesson.Done == 4, "a cone does not knock the skittles down");
        while (game.ShapeLessonNow == lesson)
        {
            Load(ShapeSolid.Ball);
            Visit(ShapePlans.RampPad);
        }
        Stamped(1, "the skittles knocked down three times");

        // ---- 3. Prints and holes ----
        lesson = Begin(2);
        while (lesson.Task is { Kind: ShapeTaskKind.Print } print)
        {
            Load(print.Solid);
            Visit(ShapePlans.PrintPad);
        }
        Check(lesson.Prints.Count == 4 && lesson.Done == 4, "four solids leave their prints");
        var hole = lesson.Task!.Hole;
        Check(yard.Glowing.Contains(new ShapeSpot(ShapeSpotKind.Hole, (int)hole)), "the hole with the hedgehog glows");
        var other = (ShapeHole)(((int)hole + 1) % 4);
        Visit(ShapePlans.HolePad(other));
        Check(lesson.Mistakes == 0 && lesson.Done == 4, "a hole where no hedgehog waits is no mistake");
        var misfit = ShapePlans.Solids.First(solid => !ShapePlans.Fits(solid, hole));
        Load(misfit);
        Visit(ShapePlans.HolePad(hole));
        Check(lesson.Mistakes == 1 && lesson.Cargo.Count == 1, $"{misfit} does not go through the {hole} hole");
        while (game.ShapeLessonNow == lesson)
        {
            Load(ShapePlans.PrintedBy(lesson.Task!.Hole));
            Visit(ShapePlans.HolePad(lesson.Task!.Hole));
        }
        Stamped(2, "four solids through their holes");

        // ---- 4. Places round the solid in the middle ----
        lesson = Begin(3);
        var anchor = lesson.Board[ShapePlans.Middle].ToArray();
        Check(
            anchor.Length == 1 && anchor[0].Solid is ShapeSolid.Cylinder or ShapeSolid.Block,
            "a solid stands in the middle"
        );
        bool wrongTried = false;
        while (game.ShapeLessonNow == lesson)
        {
            var task = lesson.Task!;
            Load(task.Solid);
            int cell = ShapePlans.CellsOf(task.Relation)[0];
            if (!task.Gold && !wrongTried)
            {
                Visit(ShapePlans.CellPad(0));
                Check(lesson.Mistakes == 1 && lesson.Cargo.Count == 1, "a corner of the board is a wrong place");
                wrongTried = true;
            }
            int done = lesson.Done;
            Visit(ShapePlans.CellPad(cell));
            Check(lesson.Done == done + 1 || game.ShapeLessonNow == null, $"{task.Solid} stands {task.Relation}");
            var stack = lesson.Board[cell];
            if (task.Relation == ShapeRelation.Under)
                Check(stack[0].Solid == task.Solid && stack[1] == anchor[0], "under: the solid carries the middle one");
            else if (task.Relation == ShapeRelation.On)
                Check(stack[^1].Solid == task.Solid && stack[^2].Solid == anchor[0].Solid, "on: it stands on top");
            else
                Check(stack[^1].Solid == task.Solid, "and it stands on its cell");
        }
        Stamped(3, "six places");

        // ---- 5. Left and right ----
        lesson = Begin(4);
        int attempt = 0;
        bool wrongTurn = false;
        while (lesson.Task is { Kind: ShapeTaskKind.Turn } turn)
        {
            var center = ShapePlans.Circles[turn.Circle];
            // The car comes up into the circle from the gate's side and leaves it ahead or to one side: the first time
            // straight on, the third time the other way.
            attempt++;
            bool through = attempt == 1;
            bool left = attempt == 3 ? !turn.Left : turn.Left;
            Pose(center - new Vector2(0, 7), new Vector2(0, 1));
            Stand(1);
            Check(yard.GlowingCircle == turn.Circle, $"the circle {turn.Circle} glows");
            int done = lesson.Done,
                mistakes = lesson.Mistakes;
            Go(center);
            var exit = through ? center + new Vector2(0, 8) : center + new Vector2(left ? 8 : -8, .5f);
            Go(exit);
            Stand(.5f);
            if (through)
            {
                Check(lesson.Done == done && lesson.Mistakes == mistakes, "a drive straight through is neither");
                continue;
            }
            var heading = (yard.WorldAt(center) - yard.WorldAt(center - new Vector2(0, 7))).Normalized();
            float side = Vector3.Up.Cross(heading).Dot(yard.WorldAt(exit) - yard.WorldAt(center));
            string way = left ? "left" : "right";
            Check(side > 0 == left, $"a turn to the {way} leaves on the driver's {way}");
            if (left == turn.Left)
                Check(lesson.Done == done + 1, $"the turn to the {way} asked counts");
            else
            {
                Check(lesson.Done == done && lesson.Mistakes == mistakes + 1, "a turn the other way is a mistake");
                wrongTurn = true;
            }
        }
        Check(lesson.Done == 6 && wrongTurn, "six turns, one of them the wrong way first");
        while (game.ShapeLessonNow == lesson)
        {
            var task = lesson.Task!;
            Load(task.Solid);
            Visit(ShapePlans.CellPad(ShapePlans.CellsOf(task.Relation)[0]));
        }
        Stamped(4, "left and right");
        // Left on the board is the left of a car that comes in at the gate.
        {
            var leftCell = yard.WorldAt(ShapePlans.CellPad(ShapePlans.CellsOf(ShapeRelation.Left)[0]));
            var middle = yard.WorldAt(ShapePlans.CellPad(ShapePlans.Middle));
            Check(
                Vector3.Up.Cross(site.Inward).Dot(leftCell - middle) > 0,
                "the left cell is on the left seen from the gate"
            );
        }

        // ---- 6. Patterns ----
        lesson = Begin(5);
        Stand(.5f);
        bool wrongPost = false;
        while (game.ShapeLessonNow == lesson)
        {
            var task = lesson.Task!;
            var wanted = lesson.PostWanted!.Value;
            Check(yard.Glowing.Contains(new ShapeSpot(ShapeSpotKind.Post, task.Post)), $"post {task.Post} glows");
            if (task.ByColor)
                Cubes(1, wanted.Color);
            else
                Load(wanted.Solid);
            if (!wrongPost)
            {
                Visit(ShapePlans.PostPad(task.Post + 1));
                Check(lesson.Mistakes == 0 && lesson.Cargo.Count > 0, "a post that does not glow takes nothing");
                wrongPost = true;
            }
            int done = lesson.Done;
            Visit(ShapePlans.PostPad(task.Post));
            Check(lesson.Done == done + 1 || game.ShapeLessonNow == null, $"the row goes on at post {task.Post}");
        }
        Stamped(5, "five rows carried on");

        // ---- 7. Towers by a plan ----
        lesson = Begin(6);
        bool tooMany = false,
            notHere = false;
        while (game.ShapeLessonNow == lesson)
        {
            var task = lesson.Task!;
            var heights = task.Heights;
            if (!notHere)
            {
                int empty = Enumerable.Range(0, ShapePlans.Cells).First(cell => heights[cell] == 0);
                Visit(ShapePlans.CellPad(empty));
                Check(lesson.Board.Count == 0 && lesson.Mistakes == 0, "a cell where no tower stands takes nothing");
                notHere = true;
            }
            for (int cell = 0; cell < ShapePlans.Cells && game.ShapeLessonNow == lesson && lesson.Task == task; cell++)
            {
                int h = heights[cell];
                if (h == 0)
                    continue;
                // The first tower of the second plan is stood on too long: one cube too many.
                bool over = !tooMany && lesson.Index == 1;
                Cubes(over ? h + 1 : h);
                var pad = ShapePlans.CellPad(cell);
                Go(pad);
                if (over)
                {
                    Stand(ShapePlans.StopHold + (h + 1) * ShapePlans.CubeEvery + 1);
                    Check(lesson.Board.Height(cell) == h, "a cube too many goes back on the trailer");
                    tooMany = true;
                }
                else
                    for (int i = 0; i < 40 && lesson.Board.Height(cell) < h && lesson.Task == task; i++)
                        game._Process(Step);
                Go(pad + new Vector2(0, -12));
            }
            Stand(3);
        }
        Check(tooMany, "one tower got a cube too many");
        Stamped(6, "three plans and two pictures");

        // ---- 8. The house for the hedgehogs ----
        var target = ShapePlans.HouseTarget();
        void Build(ShapeLesson house, int mistakes)
        {
            for (int i = 0; i < mistakes; i++)
            {
                Load(ShapeSolid.Ball);
                Visit(ShapePlans.CellPad(ShapePlans.CellAt(1, i % 3)));
            }
            Check(house.Mistakes == mistakes, $"{mistakes} wrong pieces are {mistakes} mistakes");
            foreach (int cell in new[] { ShapePlans.CellAt(1, 0), ShapePlans.CellAt(1, 1), ShapePlans.CellAt(1, 2) })
            foreach (var piece in target[cell])
            {
                Load(piece.Solid);
                Visit(ShapePlans.CellPad(cell));
            }
        }
        lesson = Begin(7);
        Build(lesson, ShapePlans.HouseMistakes + 1);
        Check(game.ShapeLessonNow == null && !game.ShapeStamps[7], "a house with three mistakes gives no stamp");
        Check(!yard.HouseBuilt && !calf!.IsOwned, "and no house stands at the plot");
        lesson = Begin(7);
        coins = game.Coins;
        Build(lesson, ShapePlans.HouseMistakes);
        Check(
            lesson.Visiting && yard.HouseBuilt,
            "a house with two mistakes stands and the car takes it to the hedgehogs"
        );
        Check(
            game.ShapeArrowsTo is { } arrows
                && new Vector2(arrows.X - site.House.X, arrows.Z - site.House.Z).Length() < 1,
            "golden arrows lead to the plot"
        );
        Pose(new(0, -20), new(0, -1));
        Stand(2);
        Check(game.ShapeLessonNow == lesson, "leaving the yard for the hedgehogs does not end the lesson");
        var plot = site.House + site.Across * 4;
        car.SetPose(world.Ground.At(plot.X, plot.Z, .15f), car.Heading);
        Stand(1.5f);
        Stamped(7, "the house visited");
        Check(game.Coins >= coins + ShapePlans.HouseCoins, "the house pays its coins");
        Check(calf!.IsOwned && yard.FlagShown && yard.Stamps == 8, "the full card brings the calf and the flag");

        // ---- Free building ----
        Open();
        Check(Has("ShapesFree"), "a full card offers the free building");
        lesson = Begin(8);
        Load(ShapeSolid.Cube);
        Visit(ShapePlans.CellPad(0));
        Load(ShapeSolid.Cone);
        Visit(ShapePlans.CellPad(0));
        Load(ShapeSolid.Ball);
        Visit(ShapePlans.RampPad);
        Check(lesson.Board.Height(0) == 2 && lesson.Cargo.Count == 0, "the free building stands and the ball rolls");
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.ShapeLessonNow == null && game.FreeBoard.Height(0) == 2, "driving away keeps the free building");
        RoundTrip("a full card with a free building");
        Check(
            game.FreeBoard[0].Select(piece => piece.Solid).SequenceEqual(new[] { ShapeSolid.Cube, ShapeSolid.Cone }),
            "the free building loads"
        );

        // ---- A lesson left ----
        lesson = Begin(0);
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.ShapeLessonNow == null, "a car that drives away from the yard ends the lesson");
        Check(game.ShapesHudNote == ShapeTexts.Abandoned, "and the corner panel says so");
        Check(game.Trailer.Cargo == null, "and the trailer carries nothing of the yard");

        // ---- Saves ----
        Rejected(data => data.Shapes = null!, "no section of the shape yard");
        Rejected(data => data.Shapes.Stamps = null!, "no stamps");
        Rejected(data => data.Shapes.Board = null!, "no board");
        Rejected(data => data.Shapes.Stamps = new bool[7], "stamps of seven lessons");
        Rejected(
            data => data.Shapes.Stamps = new[] { true, false, true, false, false, false, false, false },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(
            data =>
            {
                data.Shapes.Stamps = new[] { true, true, true, false, false, false, false, false };
                data.Shapes.Earned = new bool[ShapePlans.Lessons];
            },
            "a free building without a full card"
        );
        Rejected(data => data.Shapes.Board = new int[8][], "a board of eight cells");
        Rejected(data => data.Shapes.Board[1] = new[] { 0, 0, 0, 0, 0, 0 }, "a tower of six pieces");
        Rejected(data => data.Shapes.Board[1] = new[] { 7 }, "a piece that is none");
        Rejected(
            data =>
            {
                data.State = GameState.ShapesStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.CraneId;
            },
            "the captain's panel at the giraffe"
        );
        // A save from before the yard: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Shapes");
            string file = DiagnosticArtifacts.PathFor("shapes-checks/before-the-yard.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Shapes.Stamps.Length: ShapePlans.Lessons, Shapes.Board.Length: ShapePlans.Cells }
                    && read.Shapes.Stamps.All(stamp => !stamp)
                    && read.Shapes.Board.All(cell => cell.Length == 0),
                "a save from before the yard loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.ShapeStamps.All(stamp => !stamp) && !yard.FlagShown && !yard.HouseBuilt && game.FreeBoard.Empty,
                "and the card is empty, with no house, no flag and no building"
            );
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the yard's frame. The trees planned where the yard now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the yard is built.
    /// </summary>
    private bool Trunk(ShapeYardSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
