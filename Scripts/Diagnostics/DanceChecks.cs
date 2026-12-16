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
using MathRacer.Ui;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The centipede's dance meadow (<c>docs/DANCE_PLAN.md</c>): the yard stands beside a road with its fence clear of trees
/// and of other characters and nothing solid on its pads or its floor; the card opens its lessons one after another and
/// each is driven as a child would drive it, through the game's own entry points: a balloon passed on the wrong side, a
/// shoe on the wrong rack, a step to the wrong side, a wrong hand of the dancer who faces the car, and the strip of the
/// pup tapped in her panel; the heart flag rides on the car's left and the pencil flag on its right; eight stamps bring
/// the pup and the flag and open the free dances, whose strip is saved; a car that drives away ends a lesson; a save from
/// before the dance meadow loads with an empty card; the damaged saves are turned down.
/// </summary>
public partial class DanceChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public DanceChecks(Game game, World world, Vehicle car)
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
            GD.Print("DANCE_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("dance-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"dance-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The yard, its dancer and the pup ----
        var yard = world.DanceYard;
        var site = world.DancePlace;
        var dancer = world.Dancer;
        Check(yard != null && site != null && dancer != null, "the valley has the dance meadow");
        Check(world.ActorId(dancer!) == World.DancerId, $"the dancer has the ID {World.DancerId}");
        Check(dancer!.Role is DanceRole, "the dancer has the dancer's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the yard opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == dancer || !world.InDanceZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        for (float x = -DancePlans.FenceAcross + 2; x < DancePlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < DancePlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the yard or before its gate");
        var pads = DancePlans
            .AllSpots()
            .Select(DancePlans.PadOf)
            .Concat(Enumerable.Range(0, DancePlans.Tiles).Select(DancePlans.TileAt))
            .Append(DancePlans.Start)
            .Append(DancePlans.Watch)
            .ToArray();
        var blocking = yard!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => pads.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a pad or a tile ({blocking.Count})");
        var pup = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.CentipedeLet);
        Check(pup != null && !pup.IsOwned && pup.Collector == dancer, "the pup waits by the dancer");
        Check(game.DanceStamps.All(stamp => !stamp), "the card has no stamp yet");
        Check(!yard.FlagShown, "no flag yet");

        // ---- How the checks drive ----
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        Vector2 Here() => site.ToLocal(car.Position);
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        void Go(Vector2 to, float speed = 5)
        {
            var from = Here();
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            var lesson = game.DanceLessonNow;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
                // The lesson put the car back: the drive stops there.
                if (lesson != null && Here().DistanceTo(from + direction * t) > 1)
                    return;
            }
        }
        // Stops at a pad, driven onto it from before it, looking inward.
        void Visit(DanceSpot spot)
        {
            var pad = DancePlans.PadOf(spot);
            Pose(pad - DancePlans.StartDirection * 7, DancePlans.StartDirection);
            game._Process(Step);
            Go(pad);
            Stand(1.5f);
        }
        float mirrorX = DancePlans.MirrorMiddle;
        void ThroughMirror()
        {
            Pose(new Vector2(mirrorX, DancePlans.MirrorAlong - 7), DancePlans.StartDirection);
            game._Process(Step);
            Go(new Vector2(mirrorX, DancePlans.MirrorAlong + 4));
        }
        DanceLesson Now() => game.DanceLessonNow!;
        void AtDancer()
        {
            Pose(DancePlans.TalkPad, DancePlans.StartDirection);
            game._Process(.1f);
        }
        void Open()
        {
            AtDancer();
            game.OpenDancer(dancer);
            Check(game.State == GameState.DanceStatus && Has("DanceCard"), "the dancer shows the card");
        }
        DanceLesson Begin(int lesson)
        {
            Open();
            Check(Has($"DanceStart{lesson}") || lesson == 8 && Has("DanceFree"), $"lesson {lesson + 1} can begin");
            game.BeginDanceLesson(lesson);
            var begun = game.DanceLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            if (lesson < (int)DanceLessonKind.Program)
                Check(game.State == GameState.Exploring && game.Trailer.Attached, "with the trailer hitched");
            return begun!;
        }
        void Stamped(int lesson, string what)
        {
            Check(game.DanceLessonNow == null, $"{what}: the lesson is over");
            Check(game.DanceStamps[lesson], $"{what} gives the stamp {lesson + 1}");
            Check(yard.Stamps == lesson + 1, $"the yard shows {lesson + 1} stamps");
        }
        // Dances a strip of cards from where the lesson put the car.
        void Dance(DanceCard[] cards)
        {
            int facing = Now().StepFacing;
            foreach (var card in cards)
            {
                facing = Sides.Turn(facing, card);
                Go(Here() + DancePlans.DirectionOf(facing) * 4.6f);
            }
        }
        // The pup's strip, tapped in the dancer's panel, and the green "go".
        void Program(DanceCard[] cards)
        {
            Check(game.State == GameState.DanceStatus && Has("DanceStripCards"), "the dancer's panel is the strip");
            foreach (var card in cards)
                game.AddDanceCard((int)card);
            Check(game.DanceLessonNow?.Strip.SequenceEqual(cards) == true, "the cards tapped in are on the strip");
            game.GoDance();
            Check(game.State == GameState.Exploring, "the panel shuts while the pup walks");
            Stand(DancePlans.PupStep * (cards.Length + 2));
        }
        // The right way of a task, driven as a child who knows the answer.
        void Solve(DanceTask task)
        {
            var lesson = Now();
            switch (task.Kind)
            {
                case DanceTaskKind.Balloon:
                {
                    var cone = DancePlans.ConeAt(task.Cone);
                    float x = cone.X + (task.Side == DanceSide.Heart ? -3 : 3);
                    Pose(new Vector2(x, cone.Y - 5), DancePlans.StartDirection);
                    game._Process(Step);
                    Go(new Vector2(x, cone.Y + 3));
                    break;
                }
                case DanceTaskKind.Sort:
                    if (lesson.Cargo == null)
                        Visit(new DanceSpot(DanceSpotKind.Counter));
                    Visit(new DanceSpot(DanceSpotKind.Rack, DancePlans.RackFor(task.Thing)));
                    break;
                case DanceTaskKind.Story or DanceTaskKind.Number:
                    Visit(new DanceSpot(DanceSpotKind.Board, task.Board));
                    break;
                case DanceTaskKind.MirrorNumber:
                    if (task.Mirrored)
                        ThroughMirror();
                    Visit(new DanceSpot(DanceSpotKind.Board, task.Board));
                    break;
                case DanceTaskKind.Seat:
                    Visit(new DanceSpot(DanceSpotKind.Seat, task.Seat));
                    break;
                case DanceTaskKind.MirrorShoe:
                    ThroughMirror();
                    Visit(new DanceSpot(DanceSpotKind.Talk));
                    break;
                case DanceTaskKind.MirrorWing:
                    ThroughMirror();
                    Visit(new DanceSpot(DanceSpotKind.Stage));
                    break;
                case DanceTaskKind.Steps:
                    Dance(task.Cards);
                    break;
                case DanceTaskKind.Hand or DanceTaskKind.Step:
                    Go(DancePlans.TileAt(lesson.FaceTiles(task).Right));
                    Stand(1.5f);
                    break;
                case DanceTaskKind.Program:
                    if (!lesson.StripOpen)
                    {
                        AtDancer();
                        game.OpenDancer(dancer);
                    }
                    Program(task.Cards);
                    break;
            }
        }
        void Through(DanceLesson lesson)
        {
            for (int guard = 0; guard < 40 && game.DanceLessonNow == lesson && lesson.Task is { } task; guard++)
                Solve(task);
        }

        // ---- 1. The heart and the pencil ----
        var sides = Begin(0);
        Stand(Step);
        var flags = game.DanceFlagsNow;
        Check(flags is { Shown: true }, "the car wears the two flags");
        var forward = -car.GlobalBasis.Z;
        var left = Sides.LeftInWorld(forward);
        var heart = flags!.FindChild("HeartFlag", true, false) as Node3D;
        var pencil = flags.FindChild("PencilFlag", true, false) as Node3D;
        Check(
            heart != null
                && pencil != null
                && (heart.GlobalPosition - car.GlobalPosition).Dot(left) > .3f
                && (pencil.GlobalPosition - car.GlobalPosition).Dot(left) < -.3f,
            "the heart flag is on the car's left and the pencil flag on its right"
        );
        Check(game.DanceHudShown && game.DanceHudWanted == DancePictureKind.Side, "the corner panel shows the side");
        {
            var first = sides.Task!;
            var cone = DancePlans.ConeAt(first.Cone);
            float wrongX = cone.X + (first.Side == DanceSide.Heart ? 3 : -3);
            Pose(new Vector2(wrongX, cone.Y - 5), DancePlans.StartDirection);
            game._Process(Step);
            Go(new Vector2(wrongX, cone.Y + 3));
            Check(sides.Mistakes == 1 && !sides.Released(first.Cone), "a balloon on the wrong side is a mistake");
            Check(Here().DistanceTo(cone + new Vector2(0, -6)) < 1, "and the car is put back before it");
        }
        Through(sides);
        Stamped(0, "the balloons");
        Check(!game.DanceFlagsNow!.Shown, "the flags come off after the lesson");

        // ---- 2. The left and the right shoe ----
        var shoes = Begin(1);
        Visit(new DanceSpot(DanceSpotKind.Counter));
        Check(shoes.Cargo is { } shoe && game.Trailer.Cargo != null, "the counter loads a shoe onto the trailer");
        int wrongRack = Enumerable.Range(0, DancePlans.Racks).First(r => r != shoes.RightRack);
        Visit(new DanceSpot(DanceSpotKind.Rack, wrongRack));
        Check(shoes.Mistakes == 1 && shoes.Cargo != null, "a wrong rack keeps the shoe on the trailer");
        Through(shoes);
        Stamped(1, "the shoes");

        // ---- 3. In a row ----
        Through(Begin(2));
        Stamped(2, "the row");

        // ---- 4. The magic mirror ----
        var mirror = Begin(3);
        Stand(Step);
        Check(yard.MirrorShown, "the mirror shines in its lesson");
        Through(mirror);
        Stamped(3, "the mirror");

        // ---- 5. Dance steps ----
        var steps = Begin(4);
        Check(Here().DistanceTo(DancePlans.TileAt(steps.Task!.StartTile)) < 1, "the car waits on the start tile");
        Go(Here() + DancePlans.DirectionOf(Sides.Turn(0, DanceCard.Pencil)) * 4.6f);
        Check(
            steps.Mistakes == 1 && steps.StepsDone == 0,
            "a step to the side where the card says straight on is wrong"
        );
        Through(steps);
        Stamped(4, "the dance steps");

        // ---- 6. Face to face ----
        var face = Begin(5);
        Through(face);
        Stamped(5, "face to face");
        Check(
            dancer.GlobalPosition.DistanceTo(site.Talk with { Y = dancer.GlobalPosition.Y }) < 1,
            "the dancer goes back by the gate"
        );

        // ---- 7. The pup ----
        var program = Begin(6);
        Check(game.State == GameState.DanceStatus && program.StripOpen, "the pup's lesson opens the strip");
        game.AddDanceCard((int)DanceCard.Forward);
        game.RemoveDanceCard();
        Check(program.Strip.Count == 0, "a card is taken back");
        game.CloseDancePanel();
        Check(game.DanceLessonNow == program && !program.StripOpen, "a shut strip waits for the next talk");
        Through(program);
        Stamped(6, "the pup");

        // ---- 8. The great ball ----
        Through(Begin(7));
        Stamped(7, "the ball");
        Check(game.DanceStamps.All(stamp => stamp) && yard.FlagShown, "the full card raises the flag");
        Check(pup!.IsOwned, "the full card brings the pup Cupitko");
        RoundTrip("a full card");

        // ---- The free dances ----
        var free = Begin(8);
        Check(game.State == GameState.DanceStatus && Has("DanceStripCards"), "the free dances open the strip");
        Program(new[] { DanceCard.Forward, DanceCard.Heart, DanceCard.Forward });
        Check(game.DanceLessonNow == free && free.StripOpen, "after the dance the strip opens again");
        game.CloseDancePanel();
        Check(game.DanceLessonNow == null, "shutting the strip ends the free dances");
        Check(game.DanceProgram.Length == 3, "the free dance is kept");
        RoundTrip("a full card with a free dance");
        Check(game.DanceProgram.Length == 3, "the free dance is saved");

        // ---- A lesson left ----
        Begin(0);
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.DanceLessonNow == null, "a car that drives away from the yard ends the lesson");
        Check(game.DanceHudNote == DanceTexts.Abandoned, "and the corner panel says so");
        Check(game.Trailer.Cargo == null, "and the trailer carries nothing of the dance meadow");

        // ---- Saves ----
        Rejected(data => data.Dance = null!, "no section of the dance meadow");
        Rejected(data => data.Dance.Program = null!, "no free dance");
        Rejected(data => data.Dance.Stamps = new bool[7], "stamps of seven lessons");
        Rejected(
            data =>
            {
                data.Dance.Stamps = new[] { true, true, false, false, false, false, false, false };
                data.Dance.Program = new[] { 1 };
                data.Dance.Earned = new bool[DancePlans.Lessons];
            },
            "a free dance without a full card"
        );
        Rejected(data => data.Dance.Program = new[] { 0, 5 }, "a card of an unknown kind");
        Rejected(
            data =>
            {
                data.State = GameState.DanceStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.DancerId;
            },
            "the captain's panel at the dancer"
        );
        // A save from before the dance meadow: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Dance");
            string file = DiagnosticArtifacts.PathFor("dance-checks/before-the-dance.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Dance.Stamps.Length: DancePlans.Lessons, Dance.Program.Length: 0 }
                    && read.Dance.Stamps.All(stamp => !stamp),
                "a save from before the dance meadow loads"
            );
            game.RestoreProgress(read!);
            Check(game.DanceStamps.All(stamp => !stamp) && !yard.FlagShown, "and the card is empty, with no flag");
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the yard's frame. The trees planned where the yard now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the yard is built.
    /// </summary>
    private bool Trunk(DanceSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
