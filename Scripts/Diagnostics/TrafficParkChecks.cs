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
/// The stork warden's traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>): the park stands beside a road with its streets
/// clear of trees and of other characters; the warden's licence opens its lessons one after another; each lesson is
/// driven as a child would drive it, once with a mistake that makes the warden whistle and puts the car back, then to its
/// stamp: the light that turns green once the car waits at its line, the ducks that cross once the car stands, the turns
/// the warden asks for, the full stop at the STOP sign, the slow street of the nursery and the final drive, which gives
/// its stamp only with at most one whistle; all six stamps bring the snail and the flag; a car that drives away ends a
/// lesson, and so does a load; a save from before the park loads with an empty licence; the damaged saves are turned down.
/// </summary>
public partial class TrafficParkChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public TrafficParkChecks(Game game, World world, Vehicle car)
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
            GD.Print("TRAFFIC_PARK_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("traffic-park-checks/progress.json");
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
                $"the licence restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"traffic-park-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The park and its warden ----
        var park = world.TrafficPark;
        var site = world.TrafficParkPlace;
        var warden = world.TrafficWarden;
        Check(park != null && site != null && warden != null, "the valley has the traffic park and its warden");
        Check(world.ActorId(warden!) == World.TrafficWardenId, $"the warden has the ID {World.TrafficWardenId}");
        Check(warden!.Role is TrafficWardenRole, "the warden has the warden's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the park opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == warden || !world.InTrafficParkZone(actor.Position)),
            "no other character stands in the park"
        );
        YardGroundChecks.Run(world, Check);
        int trees = 0;
        foreach (float x in TrafficParkPlans.Columns)
            for (float y = TrafficParkPlans.FenceNear - 3; y <= TrafficParkPlans.Rows[2]; y += 2)
                trees += Trunk(site, new(x, y)) ? 1 : 0;
        foreach (float y in TrafficParkPlans.Rows)
            for (float x = TrafficParkPlans.Columns[0]; x <= TrafficParkPlans.Columns[2]; x += 2)
                trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands on a street of the park or in its gate");
        var snail = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Snail);
        Check(snail != null && !snail.IsOwned && snail.Collector == warden, "the snail waits by the warden");
        Check(game.TrafficStamps.All(stamp => !stamp), "the licence has no stamp yet");

        void Pose(Vector2 p, Vector2 direction) => car.SetPose(park!.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Put down somewhere and left to stand, so that the lesson sees a car that stands.
        void Place(Vector2 p, Vector2 direction)
        {
            Pose(p, direction);
            Stand(1.5f);
        }
        bool StandUntil(Func<bool> done, float seconds)
        {
            for (float t = 0; t < seconds && !done(); t += Step)
                game._Process(Step);
            return done();
        }
        // Drives in a line to a point of the park; false when the warden whistled on the way.
        bool Go(Vector2 to, float speed)
        {
            int whistles = park!.Whistles;
            var from = site.ToLocal(car.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return true;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
                if (park.Whistles != whistles)
                    return false;
                if (game.TrafficLessonNow == null)
                    return true;
            }
            return true;
        }
        void AtWarden()
        {
            Pose(TrafficParkPlans.WardenSpot + new Vector2(4, -2), new Vector2(-1, 0));
            game._Process(.1f);
        }
        void Open()
        {
            AtWarden();
            game.OpenTrafficWarden(warden);
            Check(game.State == GameState.TrafficParkStatus && Has("TrafficLicence"), "the warden shows the licence");
        }
        TrafficLesson Begin(int lesson)
        {
            Open();
            Check(Has($"TrafficStart{lesson}"), $"lesson {lesson + 1} has its green check mark");
            game.BeginTrafficLesson(lesson);
            var begun = game.TrafficLessonNow;
            Check(
                game.State == GameState.Exploring && begun is { } now && (int)now.Rule == lesson,
                $"its check mark begins lesson {lesson + 1}"
            );
            Check(
                site.ToLocal(car.Position).DistanceTo(TrafficParkPlans.Start) < .3f,
                "the car stands in the gate of the park"
            );
            return begun!;
        }
        void Stamped(int lesson, int coinsBefore, int spots)
        {
            Check(game.TrafficLessonNow == null, $"lesson {lesson + 1} is over");
            Check(game.TrafficStamps[lesson], $"lesson {lesson + 1} put its stamp in the licence");
            int coins = spots * TrafficParkPlans.CoinsPerSpot + TrafficParkPlans.StampCoins((TrafficRule)lesson);
            Check(game.Coins == coinsBefore + coins, $"and paid {coins} coins");
            Check(park!.ArrowCount == 0, "the golden arrows are taken away");
        }

        // ---- The licence: only the first lesson is open ----
        AtWarden();
        Check(warden.Guided, "the warden shows his mark");
        Open();
        Check(Has("TrafficStart0") && !Has("TrafficStart1"), "only the first lesson has a green check mark");
        RoundTrip("the warden's licence");
        game.BeginTrafficLesson(1);
        Check(game.TrafficLessonNow == null, "a lesson that is not open does not begin");
        game.FinishInteraction();

        // ---- The light ----
        var lesson = Begin(0);
        Check(!warden.Guided, "the warden's mark goes out while a lesson is under way");
        Check(park!.ArrowsFor == TrafficRule.Light && park.ArrowCount > 10, "golden arrows show the way of the lesson");
        game._Process(Step);
        Check(game.TrafficHudShown, "the corner panel of the lesson shows");
        Check(park.Light.Signal == TrafficSignal.Red, "the light is red as the car comes");
        int coins = game.Coins;
        int whistles = park.Whistles;
        Check(!Go(new(0, 46), 8), "driving through the red light, the warden whistles");
        var light = TrafficParkPlans.Light;
        Check(
            park.Whistles == whistles + 1
                && lesson.Mistakes == 1
                && site.ToLocal(car.Position).DistanceTo(light.Point(3.5f)) < .3f,
            "and the car goes back before the light"
        );
        Check(game.TrafficHudNote == OutlandTexts.TrafficMistake(0), "the corner panel says why");
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Light); pass++)
        {
            Place(new(0, 18), new(0, 1));
            Check(Go(new(0, 30), 8), "the car comes up to the line");
            Check(
                StandUntil(() => park.Light.Signal == TrafficSignal.Green, 6) && park.Light.Lit(0, 2),
                "the light turns green while the car waits at its line"
            );
            Check(Go(new(0, 46), 8), "and the car drives on at green");
        }
        Stamped(0, coins, TrafficParkPlans.Goal(TrafficRule.Light));

        // ---- The zebra crossing ----
        lesson = Begin(1);
        game._Process(Step);
        Check(park.Walkers.AtZebra && lesson.WalkersWaiting, "the ducks wait at the zebra");
        coins = game.Coins;
        Place(new(-19, 17), new(1, 0));
        Check(!Go(new(-1, 17), 7), "driving over the zebra while the ducks wait, the warden whistles");
        Check(lesson.Mistakes == 1, "and the car goes back before the zebra");
        bool crossed = false;
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Crossing); pass++)
        {
            Place(new(-19, 17), new(1, 0));
            Check(Go(new(-17, 17), 6), "the car comes up to the zebra");
            Check(
                StandUntil(
                    () =>
                    {
                        crossed |= park.Walkers.OnStreet;
                        return lesson.WalkersWaving;
                    },
                    10
                ),
                "the ducks cross while the car stands"
            );
            Check(Go(new(-1, 17), 7), "and the car drives on once they are over");
        }
        Check(crossed, "the ducks walked over the street");
        Stamped(1, coins, TrafficParkPlans.Goal(TrafficRule.Crossing));

        // ---- Right and left ----
        lesson = Begin(2);
        Check(park.ArrowCount == 0, "the lesson of turns has no arrows");
        Check(
            lesson.InstructionNode == TrafficParkPlans.GateNode && lesson.Instruction != TrafficMove.Back,
            "the warden says at once where to go at the first crossroads"
        );
        coins = game.Coins;
        var wrong = lesson.Instruction == TrafficMove.Right ? TrafficMove.Left : TrafficMove.Right;
        Check(!Cross(lesson.InstructionNode, lesson.InstructionTravel, wrong), "a wrong turn makes him whistle");
        Check(lesson.Mistakes == 1 && lesson.InstructionNode == TrafficParkPlans.GateNode, "and the word stays");
        for (int turn = 0; turn < 12 && game.TrafficLessonNow != null; turn++)
            Check(
                Cross(lesson.InstructionNode, lesson.InstructionTravel, lesson.Instruction),
                $"turn {turn + 1} goes the way the warden said ({lesson.Instruction})"
            );
        Stamped(2, coins, TrafficParkPlans.Goal(TrafficRule.Turns));

        // ---- STOP ----
        lesson = Begin(3);
        coins = game.Coins;
        Place(new(-22, 57), new(0, -1));
        Check(!Go(new(-22, 34), 6), "driving past STOP without stopping, the warden whistles");
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Stop); pass++)
        {
            Place(new(-22, 57), new(0, -1));
            Check(Go(new(-22, 47), 6), "the car comes up to the STOP line");
            Stand(1.5f);
            Check(Go(new(-22, 34), 6), "and drives on once it stood");
        }
        Stamped(3, coins, TrafficParkPlans.Goal(TrafficRule.Stop));

        // ---- Slowly by the nursery ----
        lesson = Begin(4);
        coins = game.Coins;
        Place(new(22, 36), new(0, 1));
        Check(!Go(new(22, 64), 10), "driving fast by the nursery, the warden whistles");
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Slow); pass++)
        {
            Place(new(22, 36), new(0, 1));
            Check(Go(new(22, 64), 4), "the car drives slowly past the nursery");
        }
        Stamped(4, coins, TrafficParkPlans.Goal(TrafficRule.Slow));

        // ---- A load ends a lesson; a car that drives away ends it too ----
        Begin(0);
        RoundTrip("a lesson under way");
        Check(game.TrafficLessonNow == null && park.ArrowCount == 0, "a load ends the lesson");
        Begin(0);
        Place(new(0, -8), new(0, -1));
        Check(game.TrafficLessonNow == null, "a car that leaves the park ends the lesson");
        Check(game.TrafficHudNote == OutlandTexts.TrafficAbandoned, "and the corner panel says so");

        // ---- The final drive: twice wrong is too many ----
        lesson = Begin(5);
        Check(lesson.Instruction == TrafficMove.Straight, "the final drive begins straight on");
        for (int mistake = 0; mistake < 2; mistake++)
            Check(!Cross(TrafficParkPlans.GateNode, 1, TrafficMove.Right), "a wrong turn in the final drive");
        Check(DriveFinal(lesson), "the final drive is driven to its end");
        Check(game.TrafficLessonNow == null && !game.TrafficStamps[5], "with two whistles it gives no stamp");
        Check(game.TrafficHudNote == OutlandTexts.TrafficFinalAgain, "and the warden asks for one more try");

        // ---- The final drive without a mistake: the licence and the snail ----
        lesson = Begin(5);
        coins = game.Coins;
        Check(DriveFinal(lesson) && lesson.Mistakes == 0, "the final drive is driven by the rules");
        Check(game.TrafficStamps.All(stamp => stamp), "the licence has all six stamps");
        Check(snail!.IsOwned, "the snail comes with the licence");
        Check(park.FlagShown, "the flag of a full licence flies over the gate");
        Check(game.Coins >= coins + TrafficParkPlans.FinalCoins, "the final drive pays its coins");
        AtWarden();
        Check(!warden.Guided, "with a full licence the warden shows no mark");
        RoundTrip("a full licence");
        Check(snail.IsOwned && park.FlagShown, "the snail and the flag stay after a load");
        Open();
        Check(
            Enumerable.Range(0, TrafficParkPlans.Lessons).All(i => Has($"TrafficStart{i}")),
            "every lesson can be driven again"
        );
        game.FinishInteraction();
        // A lesson driven again pays only for its places.
        Begin(4);
        coins = game.Coins;
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Slow); pass++)
        {
            Place(new(22, 36), new(0, 1));
            Check(Go(new(22, 64), 4), "the slow street is driven again");
        }
        Check(
            game.TrafficLessonNow == null
                && game.Coins == coins + TrafficParkPlans.Goal(TrafficRule.Slow) * TrafficParkPlans.CoinsPerSpot,
            "a lesson driven again pays a coin a place and no stamp coins"
        );

        // ---- The licence begun again: the stamps go, the snail and the stamp coins paid stay ----
        void Press(string name)
        {
            var button = game.FindChildren(name, "", true, false)
                .OfType<Button>()
                .FirstOrDefault(node => !node.IsQueuedForDeletion());
            Check(button != null, $"the panel has the button {name}");
            button?.EmitSignal(BaseButton.SignalName.Pressed);
        }
        Open();
        Check(Has("CardReset"), "a licence with stamps has the round arrow");
        Press("CardReset");
        Check(Has("CardResetYes") && Has("CardResetNo") && !Has("TrafficLicence"), "the round arrow asks first");
        Press("CardResetNo");
        Check(Has("TrafficLicence") && game.TrafficStamps.All(stamp => stamp), "the red X keeps the licence as it was");
        Press("CardReset");
        Press("CardResetYes");
        Check(game.State == GameState.TrafficParkStatus && Has("TrafficLicence"), "the licence shows again");
        Check(game.TrafficStamps.All(stamp => !stamp), "the licence begun again has no stamp");
        Check(!Has("CardReset"), "an empty licence has no round arrow");
        Check(Has("TrafficStart0") && !Has("TrafficStart1"), "only the first lesson is open again");
        Check(snail.IsOwned && !park.FlagShown, "the snail stays and the flag waits for a full licence");
        RoundTrip("a licence begun again");
        Check(snail.IsOwned && game.TrafficStamps.All(stamp => !stamp), "the snail stays after a load");
        game.FinishInteraction();
        AtWarden();
        Check(warden.Guided, "the warden shows his mark again");
        lesson = Begin(0);
        game.OpenTrafficWarden(warden);
        Check(game.TrafficLessonNow != null && !Has("CardReset"), "no round arrow while a lesson is under way");
        game.FinishInteraction();
        coins = game.Coins;
        for (int pass = 0; pass < TrafficParkPlans.Goal(TrafficRule.Light); pass++)
        {
            Place(new(0, 18), new(0, 1));
            Check(Go(new(0, 30), 8), "the car comes up to the line again");
            Check(StandUntil(() => park.Light.Signal == TrafficSignal.Green, 6), "the light turns green again");
            Check(Go(new(0, 46), 8), "and the car drives on at green");
        }
        Check(game.TrafficLessonNow == null && game.TrafficStamps[0], "the first lesson stamps the licence again");
        Check(
            game.Coins == coins + TrafficParkPlans.Goal(TrafficRule.Light) * TrafficParkPlans.CoinsPerSpot,
            "a stamp earned again pays its places and no stamp coins"
        );
        Open();
        Check(Has("TrafficStart1") && !Has("TrafficStart2"), "the second lesson opens after the first again");
        game.FinishInteraction();
        RoundTrip("a licence begun again with one stamp");

        // ---- Saves ----
        Rejected(data => data.TrafficPark = null!, "no section of the traffic park");
        Rejected(data => data.TrafficPark.Stamps = null!, "no stamps");
        Rejected(data => data.TrafficPark.Stamps = new bool[5], "stamps of five lessons");
        Rejected(
            data => data.TrafficPark.Stamps = new[] { true, false, true, false, false, false },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(data => data.TrafficPark.Earned = null!, "no stamps earned");
        Rejected(data => data.TrafficPark.Earned = new bool[5], "stamps earned of five lessons");
        Rejected(
            data => data.TrafficPark.Earned = new[] { false, false, true, false, false, false },
            "a stamp earned before the lesson before it"
        );
        Rejected(
            data =>
            {
                data.State = GameState.TrafficParkStatus;
                data.Nearby = World.ShepherdId;
            },
            "the licence at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.TrafficWardenId;
            },
            "the captain's panel at the warden"
        );
        // A save from before the park: the section is not in the file, and the licence is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("TrafficPark");
            string file = DiagnosticArtifacts.PathFor("traffic-park-checks/before-the-park.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { TrafficPark.Stamps.Length: TrafficParkPlans.Lessons }
                    && read.TrafficPark.Stamps.All(stamp => !stamp),
                "a save from before the park loads"
            );
            game.RestoreProgress(read!);
            Check(game.TrafficStamps.All(stamp => !stamp) && !park.FlagShown, "and the licence is empty");
        }

        // Comes to a crossroads going one way and leaves it the way of a move; false when the warden whistled.
        bool Cross(int node, int travel, TrafficMove move)
        {
            var middle = TrafficParkPlans.Node(node);
            var come = TrafficParkPlans.Direction(travel);
            var leave = TrafficParkPlans.Direction(TrafficParkPlans.Turn(travel, move));
            Place(middle - come * 9, come);
            return Go(middle, 6) && Go(middle + leave * 9, 6);
        }

        // The whole route of the final drive by the rules: the light, the nursery, STOP and the zebra.
        bool DriveFinal(TrafficLesson final)
        {
            Place(TrafficParkPlans.Start, new(0, 1));
            if (!Go(new(0, 30), 6))
                return false;
            if (!StandUntil(() => final.Signal == TrafficSignal.Green, 8))
                return false;
            if (!Go(new(0, 39), 6) || !Go(new(22, 39), 6) || !Go(new(22, 61), 4))
                return false;
            if (!Go(new(0, 61), 6) || !Go(new(-22, 61), 6) || !Go(new(-22, 47), 6))
                return false;
            Stand(1.5f);
            if (!Go(new(-22, 39), 6) || !Go(new(-22, 17), 6) || !Go(new(-17, 17), 6))
                return false;
            if (!StandUntil(() => final.WalkersWaving, 10))
                return false;
            return Go(new(0, 17), 6) && game.TrafficLessonNow == null;
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the park's frame. The trees planned where the park now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when their block is built.
    /// </summary>
    private bool Trunk(TrafficParkSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
