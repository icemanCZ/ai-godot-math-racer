using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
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
/// The garden maze for two (<c>docs/MAZE_PLAN.md</c>): the garden stands beside a road on a level deck with no tree, no
/// other character and no wild animal in it; a car drives with its own physics up the apron through its way in and is
/// stopped by its closed gate; in the game for one the gardener has no marker and begins no garden, only a word and the
/// blinking button of the game for two; with the screen divided his marker is red; the three gardens of the card are
/// driven as two children would, the gates taking turns: a car waits at its gate, the other stands on a wrong plate
/// (the gate stays shut) and on the right one (it opens and pays), and both in the courtyard open the chest, which
/// stamps the card and pays; the gates stay open while a car is still inside; the third stamp brings the goat kid and
/// the free garden; a save in the middle of a garden keeps no garden; making the screen whole and driving away end a
/// garden; the card is saved, a save from before the maze loads with none and the damaged saves are turned down.
/// </summary>
public partial class MazeChecks : Node
{
    private const float Step = .05f;

    private static readonly Color Yellow = new("ffeb3b");
    private static readonly Color Red = new(MazePlans.Red);

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public MazeChecks(Game game, World world, Vehicle car)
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
            await DriveIn();
            Run();
            GD.Print("MAZE_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    /// <summary>
    /// The car drives with its own physics from the road through the first car's way in, up the apron onto the level
    /// deck, and on towards its first gate, which is shut: it stops before it.
    /// </summary>
    private async Task DriveIn()
    {
        var garden = world.MazeGarden!;
        var site = garden.Site;
        float lane = (MazePlans.OuterFrom + MazePlans.OuterTo) / 2;
        var start = site.Local(lane, 0);
        car.SetPose(world.Ground.At(start.X, start.Z, .3f), site.Heading(new Vector2(0, 1)));
        float lowest = float.MaxValue;
        var gate = MazePlans.Gates[0];
        // In through the way in, then along the first row to the gate, and on as if it were open.
        var goals = new[]
        {
            new Vector2(lane, MazePlans.Near + 3.5f),
            new Vector2(gate.Middle.X + 2, MazePlans.Near + 4),
            new Vector2(gate.Middle.X, gate.Z + 6),
        };
        int leg = 0;
        for (int frame = 0; frame < 1500 && leg < goals.Length; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            var here = site.ToLocal(car.Position);
            if (here.DistanceTo(goals[leg]) < 2.5f)
            {
                leg++;
                continue;
            }
            var target = site.Local(goals[leg]) - car.Position;
            float error = Mathf.AngleDifference(car.Heading, Mathf.Atan2(-target.X, -target.Z));
            float steer = Mathf.Clamp(-error * 2.5f, -1, 1);
            Input.ActionRelease("left");
            Input.ActionRelease("right");
            Input.ActionPress(steer < 0 ? "left" : "right", Mathf.Abs(steer));
            Input.ActionPress("accelerate", .5f);
            if (here.Y > MazePlans.Near + 1)
                lowest = Mathf.Min(lowest, car.Position.Y - garden.WorldAt(here).Y);
            if (leg == goals.Length - 1 && frame > 1300)
                break;
        }
        Input.ActionRelease("accelerate");
        Input.ActionRelease("left");
        Input.ActionRelease("right");
        var end = site.ToLocal(car.Position);
        Check(
            leg == goals.Length - 1 && end.Y > MazePlans.Near + 1 && end.X > 0,
            $"a car drives from the road up the apron through its way in into the garden ({end.X:0.0}, {end.Y:0.0})"
        );
        Check(lowest > -.3f, $"and stays on the level deck, never sinking into it ({lowest:0.00} m)");
        Check(end.Y < gate.Z - .5f, $"its shut gate stops it ({end.Y:0.0} before {gate.Z:0.0})");
    }

    private void Run()
    {
        string path = DiagnosticArtifacts.PathFor("maze-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"maze-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The garden, the gardener and the kid ----
        var garden = world.MazeGarden;
        var site = world.MazePlace;
        var gardener = world.MazeGardener;
        Check(garden != null && site != null && gardener != null, "the valley has the garden maze");
        Check(world.ActorId(gardener!) == World.MazeGardenerId, $"the gardener has the ID {World.MazeGardenerId}");
        Check(gardener!.Role is MazeRole, "the gardener has the role for two");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the garden lies beside a road");
        Check(
            world.InteractionActors.All(actor => actor == gardener || !world.InMazeZone(actor.Position)),
            "no other character stands in the garden"
        );
        int trees = 0;
        for (float x = -MazePlans.HalfWidth; x <= MazePlans.HalfWidth; x += 2)
        for (float y = MazePlans.Near - 6; y <= MazePlans.Far; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the garden or between it and the road");
        float highest = float.MinValue,
            lowest = float.MaxValue;
        string uncovered = "";
        for (float x = -MazePlans.DeckHalf + .25f; x < MazePlans.DeckHalf; x += 1)
        for (float y = MazePlans.DeckNear + .25f; y < MazePlans.DeckFar; y += 1)
        {
            var top = garden!.WorldAt(new Vector2(x, y));
            highest = Mathf.Max(highest, top.Y);
            lowest = Mathf.Min(lowest, top.Y);
            if (
                world.Ground.Height(top.X, top.Z) >= top.Y
                || world.DeckTop(top.X, top.Z) is not { } deck
                || Mathf.Abs(deck - top.Y) > .001f
            )
                uncovered = $" at {x:0.0} {y:0.0}";
        }
        Check(highest - lowest < .001f, $"the garden is level, with no hills ({highest - lowest:0.000} m)");
        Check(uncovered == "", $"the ground never shows through the deck, and the cars are told its top{uncovered}");
        var bodies = garden!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .ToList();
        foreach (int side in new[] { -1, 1 })
        {
            var way = new Vector2(side * (MazePlans.OuterFrom + MazePlans.OuterTo) / 2, MazePlans.Near);
            Check(bodies.All(body => body.DistanceTo(way) > 2.5f), $"the way in at {side * way.X:0.0} is open");
        }
        foreach (var gate in MazePlans.Gates)
        foreach (var plate in gate.Plates)
            Check(
                bodies.All(body => body.DistanceTo(plate) > 1.5f || Mathf.Abs(body.Y - plate.Y) > 3),
                $"nothing solid stands on the plate at {plate.X:0.0} {plate.Y:0.0}"
            );
        var kid = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.GoatKid);
        Check(kid != null && !kid.IsOwned && kid.Collector == gardener, "the goat kid Mekulka waits by the gardener");
        Check(game.MazeStamps.All(stamped => !stamped), "no garden has its stamp yet");

        // ---- How the checks drive ----
        Vector2 Here(Vehicle driven) => site.ToLocal(driven.Position);
        void Pose(Vehicle driven, Vector2 p, Vector2 direction) =>
            driven.SetPose(garden.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        void AtGardener()
        {
            var p = site.Talk - site.Inward * 3;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        Vehicle CarOf(bool first) => first ? car : game.SecondCar!;
        // The car of a gate waits before it.
        void WaitAt(int gate)
        {
            var plan = MazePlans.Gates[gate];
            Pose(CarOf(plan.First), plan.Middle - new Vector2(0, 2.5f), new Vector2(0, 1));
            Stand(.2f);
        }
        // The other car stands on a plate of the gate, long enough for it to count.
        void StandOn(int gate, int plate)
        {
            var plan = MazePlans.Gates[gate];
            Pose(CarOf(!plan.First), plan.Plates[plate], new Vector2(0, 1));
            Stand(MazePlans.StandTime + .4f);
        }
        void Courtyard()
        {
            Pose(car, new Vector2(6, MazePlans.Courtyard + 5), new Vector2(0, 1));
            Pose(game.SecondCar!, new Vector2(-6, MazePlans.Courtyard + 5), new Vector2(0, 1));
            Stand(.3f);
        }
        // Drives a whole garden: every gate in turn with its right plate, then both cars into the courtyard.
        void Through(MazeRun run)
        {
            for (int gate = 0; gate < run.Count; gate++)
            {
                WaitAt(gate);
                StandOn(gate, run.Tasks[gate].Right);
                Check(run.IsOpen(gate), $"gate {gate} of the garden {run.Kind} opens with its right plate");
            }
            Courtyard();
        }

        // ---- The game for one ----
        Check(garden.GateBlocks(0) && !garden.GateOpen(0), "with no garden under way the gates are shut");
        AtGardener();
        Check(!gardener.Guided, "in the game for one the gardener has no marker");
        Stand(.5f);
        int inside = world.Wildlife.Animals.Count(animal => animal.Visible && world.InMazeZone(animal.Position));
        Check(inside == 0, $"no wild animal stands in the garden or under its deck ({inside})");
        int blinks = game.SplitButtonBlinks;
        game.OpenMazeGardener(gardener);
        Check(
            game.State == GameState.Exploring && !Has("MazeStart0"),
            "in the game for one the gardener opens no panel and begins no garden"
        );
        Check(game.SplitButtonBlinks == blinks + 1, "and the button of the game for two blinks");

        // ---- Two cars ----
        game.ToggleSplitScreen();
        Check(game.SplitActive && game.SecondCar != null, "the screen is divided");
        AtGardener();
        Check(gardener.Guided && !gardener.GuidedThere, "in the game for two the gardener shows his marker");
        Check(gardener.MarkerColor == Red, "and it is red");
        var others = world
            .InteractionActors.Where(actor => actor != gardener && actor.Guided && !actor.GuidedThere)
            .ToList();
        Check(
            others.All(actor => actor.MarkerColor == Yellow || actor.Role.ForTwo),
            $"the other markers keep their colours ({others.Count})"
        );
        MazeRun Begin(int which)
        {
            AtGardener();
            game.OpenMazeGardener(gardener);
            string button = which == (int)MazeGardenKind.Free ? "MazeFree" : $"MazeStart{which}";
            Check(game.State == GameState.MazeStatus && Has(button), $"the gardener offers the garden {which}");
            game.BeginMazeGarden(which);
            var run = game.MazeRunNow;
            Check(run != null && (int)run.Kind == which && run.Opened == 0, $"the garden {which} begins");
            Check(game.State == GameState.Exploring, "and both cars drive");
            Check(!gardener.Guided, "the red marker goes while a garden is on");
            Check(
                Here(car).DistanceTo(MazePlans.FirstStart) < 1
                    && Here(game.SecondCar!).DistanceTo(MazePlans.SecondStart) < 1,
                "both cars stand before their ways in"
            );
            return run!;
        }

        // ---- The first garden, step by step ----
        var first = Begin((int)MazeGardenKind.Same);
        Check(first.Count == 2, "the garden Stejné číslo has one gate on each path");
        Check(
            !garden.GateOpen(0) && !garden.GateOpen(1) && garden.GateOpen(2) && garden.GateOpen(5),
            "its two gates are shut and the others stand open"
        );
        Stand(.2f);
        var task = first.Tasks[0];
        Check(
            game.MazeHudShown && game.MazeHudNote == MazeTexts.Note(true, task.Target),
            $"the panel at the top says whose gate waits ({game.MazeHudNote})"
        );
        Check(garden.BoardText(0) == MazeTexts.Board(task.Target), "the board over the gate shows its number and dots");
        Check(
            garden.FaceText(0, task.Right).StartsWith(task.Target.ToString()) && garden.FaceText(2, 0) == "",
            "its plates show the numbers, and the plates of the gates not used are bare"
        );
        WaitAt(0);
        int coins = game.Coins;
        int wrong = (task.Right + 1) % 3;
        StandOn(0, wrong);
        Check(!garden.GateOpen(0) && garden.GateBlocks(0), "a wrong plate keeps the gate shut");
        Check(game.MazeHudNote == MazeTexts.Wrong, "and the gardener says so");
        Check(game.Coins == coins, "a wrong plate pays nothing");
        StandOn(0, task.Right);
        Check(garden.GateOpen(0) && !garden.GateBlocks(0), "the right plate opens the first car's gate");
        Check(game.Coins == coins + MazePlans.GateCoins, $"a gate opened pays ({game.Coins - coins})");
        Check(!game.SecondLeads, "the lead stays with the first car while a garden is on");
        Stand(.2f);
        Check(
            first.Current == 1
                && garden.BoardText(0) == ""
                && garden.BoardText(1) == MazeTexts.Board(first.Tasks[1].Target),
            "now the second car's gate waits, with its number on its board"
        );
        StandOn(1, (first.Tasks[1].Right + 2) % 3);
        Check(!garden.GateOpen(1), "the first car's wrong plate keeps the second car's gate shut");
        StandOn(1, first.Tasks[1].Right);
        Check(garden.GateOpen(1), "and its right plate opens it");
        Pose(car, new Vector2(6, MazePlans.Courtyard + 5), new Vector2(0, 1));
        Stand(.3f);
        Check(game.MazeRunNow == first && !garden.ChestOpen, "one car in the courtyard does not open the chest");
        coins = game.Coins;
        Courtyard();
        Check(game.MazeRunNow == null && garden.ChestOpen, "both cars in the courtyard open the chest");
        Stand(2);
        Check(garden.ChestOpen && garden.LidOpen > .99f, "and it stays open, its lid up, while they are there");
        Check(game.MazeStamps[0] && !game.MazeStamps[1], "the first garden has its stamp");
        Check(game.Coins == coins + MazePlans.StampCoins, $"the chest pays ({game.Coins - coins})");
        Check(garden.GateOpen(4) && garden.GateOpen(0), "the gates stand open while the cars are inside");
        Pose(car, new Vector2(30, 0), new Vector2(0, -1));
        Pose(game.SecondCar!, new Vector2(-30, 0), new Vector2(0, -1));
        Stand(.2f);
        Check(
            !garden.GateOpen(0) && garden.GateBlocks(4) && !garden.ChestOpen,
            "and shut once both are out, the chest too"
        );
        Check(gardener.Guided && gardener.MarkerColor == Red, "the red marker is back after the garden");

        // ---- A save in the middle of a garden ----
        var second = Begin((int)MazeGardenKind.Plus);
        Check(second.Count == 4, "the garden Plus has two gates on each path");
        WaitAt(0);
        StandOn(0, second.Tasks[0].Right);
        {
            var saved = game.CaptureProgress();
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), "a save in the middle of a garden is accepted");
        }
        RoundTrip("in the middle of a garden");
        Check(game.MazeRunNow == null && !game.SplitActive, "it loads with no garden, for one");
        Check(game.MazeStamps[0] && !game.MazeStamps[1], "and with the card as it was");

        // ---- The screen made whole in the middle of a garden ----
        game.ToggleSplitScreen();
        Begin((int)MazeGardenKind.Plus);
        game.ToggleSplitScreen();
        game._Process(.1f);
        Check(!game.SplitActive && game.MazeRunNow == null, "making the screen whole ends the garden");
        Check(!gardener.Guided, "and the red marker goes");
        game.ToggleSplitScreen();
        AtGardener();
        Check(gardener.Guided && gardener.MarkerColor == Red, "dividing the screen again brings the red marker back");

        // ---- Both cars drive away ----
        Begin((int)MazeGardenKind.Plus);
        Pose(car, new Vector2(MazePlans.HalfWidth + 15, MazePlans.Mid), new Vector2(1, 0));
        Pose(game.SecondCar!, new Vector2(-MazePlans.HalfWidth - 15, MazePlans.Mid), new Vector2(-1, 0));
        Stand(.5f);
        Check(game.MazeRunNow == null, "two cars that drive away from the garden end it");
        Check(game.MazeHudNote == MazeTexts.Abandoned, $"and the panel at the top says so ({game.MazeHudNote})");

        // ---- The rest of the card ----
        second = Begin((int)MazeGardenKind.Plus);
        Through(second);
        Check(game.MazeStamps[1] && !kid!.IsOwned, "the second garden has its stamp");
        var third = Begin((int)MazeGardenKind.PlusMinus);
        Check(third.Count == 6, "the garden Plus a mínus has three gates on each path");
        coins = game.Coins;
        Through(third);
        Check(game.MazeStamps.All(stamped => stamped), "the third garden fills the card");
        Check(
            game.Coins >= coins + 6 * MazePlans.GateCoins + MazePlans.StampCoins,
            $"the gates and the chest pay ({game.Coins - coins})"
        );
        Check(kid!.IsOwned && garden.Stamps == MazePlans.Gardens, "the full card brings the goat kid Mekulka");
        Check(!gardener.Guided, "with a full card the gardener shows no marker");

        // ---- A garden driven again, and the free garden ----
        coins = game.Coins;
        Through(Begin((int)MazeGardenKind.Same));
        Check(game.Coins == coins + 2 * MazePlans.GateCoins + MazePlans.AgainCoins, "a garden driven again pays less");
        var free = Begin((int)MazeGardenKind.Free);
        Check(free.Count == 6, "the free garden has three gates on each path");
        Through(free);
        Check(game.MazeFreeRounds == 1, "the free garden is counted");

        // ---- Saves ----
        game.ToggleSplitScreen();
        Check(!game.SplitActive, "the screen is whole again");
        RoundTrip("a full card");
        Check(game.MazeStamps.All(stamped => stamped) && kid.IsOwned, "the card loads, with the goat kid");
        Rejected(data => data.Maze = null!, "no section of the garden maze");
        Rejected(data => data.Maze.Stamps = new bool[2], "a card of two gardens");
        Rejected(data => data.Maze.Stamps = new[] { false, true, false }, "a stamp without the one before it");
        Rejected(data => data.Maze.Free = -1, "fewer than no free gardens");
        Rejected(
            data =>
            {
                data.Maze.Stamps = new[] { true, false, false };
                data.Maze.Free = 1;
                data.Maze.Earned = new bool[MazePlans.Gardens];
            },
            "a free garden before the card is full"
        );
        Rejected(
            data =>
            {
                data.State = GameState.MazeStatus;
                data.Nearby = World.ShepherdId;
            },
            "the gardener's panel at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.FootballStatus;
                data.Nearby = World.MazeGardenerId;
            },
            "the referee's panel at the gardener"
        );
        // A save from before the maze: the section is not in the file, and no garden was driven.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Maze");
            string file = DiagnosticArtifacts.PathFor("maze-checks/before-the-maze.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Maze.Free: 0 } && read.Maze.Stamps.All(stamped => !stamped),
                "a save from before the maze loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.MazeStamps.All(stamped => !stamped) && garden.Stamps == 0 && !kid.IsOwned,
                "and no garden has its stamp"
            );
        }
    }

    private bool Trunk(MazeSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
