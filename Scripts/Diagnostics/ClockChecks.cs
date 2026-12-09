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
/// The cat clockmaker's clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>): the plaza stands beside a road with its ring clear
/// of trees and of other characters, its dial reads clockwise as seen from above and the four stopped clocks stand by
/// the roads; the card opens its lessons one after another and each is driven as a child would drive it: the round that
/// counts the numbers (and the wrong way said), the little hand with the golden pad and a stop at a wrong hour, the
/// hour read on the tower, the hours the cuckoo calls, the day of the kitten with its sky, the stopped clocks fetched on
/// the trailer and set going on the workshop's wall, and the big day, whose sky is the whole valley's and which gives its
/// stamp only with at most two mistakes; seven stamps bring the cuckoo and the flag, and then the sun and the moon set the
/// valley's time; a car that drives away ends a lesson, and so does a load; a save from before the plaza loads with an
/// empty card; the damaged saves are turned down.
/// </summary>
public partial class ClockChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public ClockChecks(Game game, World world, Vehicle car)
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

    private static bool Near(float a, float b, float period, float within = .05f) =>
        Mathf.Abs(Mathf.PosMod(a - b + period / 2, period) - period / 2) < within;

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Run();
            GD.Print("CLOCK_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("clock-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"clock-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The plaza, its cat and the stopped clocks ----
        var tower = world.ClockTower;
        var site = world.ClockPlace;
        var cat = world.Clockmaker;
        var stopped = world.StoppedClocks;
        Check(tower != null && site != null && cat != null && stopped != null, "the valley has the clock plaza");
        Check(world.ActorId(cat!) == World.ClockmakerId, $"the cat has the ID {World.ClockmakerId}");
        Check(cat!.Role is ClockmakerRole, "the cat has the clockmaker's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the way into the plaza opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == cat || !world.InClockZone(actor.Position)),
            "no other character stands on the plaza"
        );
        int trees = 0;
        for (int i = 0; i < 96; i++)
        {
            float a = i * Mathf.Tau / 96;
            foreach (float r in new[] { ClockPlans.RingRadius - 2, ClockPlans.RingRadius, ClockPlans.RingRadius + 2 })
                trees += Trunk(site, ClockPlans.OnCircle(r, a)) ? 1 : 0;
        }
        for (float y = ClockPlans.WayFrom; y < ClockPlans.WayTo; y += 2)
            trees += Trunk(site, new(0, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands on the ring or on the way in");
        // Nothing solid of the plaza stands on the way in or on the ring, where the car drives.
        var blocking = tower!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => tower.ToLocal(body.GlobalPosition))
            .Select(local => new Vector2(local.X, local.Z))
            .Where(p =>
                (Mathf.Abs(p.X) < ClockPlans.WayHalf && p.Y > ClockPlans.WayFrom && p.Y < ClockPlans.WayTo)
                || Mathf.Abs(ClockPlans.RadiusOf(p) - ClockPlans.RingRadius) < ClockPlans.RingHalf
            )
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on the way in or on the ring ({blocking.Count})");
        Check(site.Clocks.Length == ClockPlans.Clocks, "four stopped clocks stand by the roads");
        Check(site.Hours.Distinct().Count() == ClockPlans.Clocks, "each stopped clock shows another hour");
        for (int i = 0; i < ClockPlans.Clocks; i++)
        {
            Check(
                world.OutlandRoutes.Distance(site.Clocks[i]) < ClockPlans.ClockVerge + 3,
                $"clock {i} stands by a road"
            );
            Check(site.Clocks[i].DistanceTo(site.Middle) > 50, $"clock {i} stands away from the plaza");
            Check(stopped!.ClockShown(i), $"clock {i} hangs on its post");
        }
        var cuckoo = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Cuckoo);
        Check(cuckoo != null && !cuckoo.IsOwned && cuckoo.Collector == cat, "the cuckoo waits by the cat");
        Check(game.ClockStamps.All(stamp => !stamp), "the card has no stamp yet");

        void Pose(Vector2 p, Vector2 direction) => car.SetPose(tower!.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Drives in a line to a point of the plaza.
        void Go(Vector2 to, float speed)
        {
            var from = site.ToLocal(car.Position);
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
                if (game.ClockLessonNow == null)
                    return;
            }
        }
        // Drives round the ring by an angle, clockwise when it is positive.
        void Round(float by, float speed = 6)
        {
            float a = ClockPlans.AngleOf(site.ToLocal(car.Position));
            float end = a + by;
            float step = speed * Step / ClockPlans.RingRadius * Mathf.Sign(by);
            while (by > 0 ? a < end : a > end)
            {
                a = by > 0 ? Mathf.Min(end, a + step) : Mathf.Max(end, a + step);
                var along = ClockPlans.Clockwise(a) * Mathf.Sign(by);
                Pose(ClockPlans.OnCircle(ClockPlans.RingRadius, a), along);
                game._Process(Step);
                if (game.ClockLessonNow == null)
                    return;
            }
        }
        // In at the way and onto the ring at the six.
        void Enter()
        {
            Pose(ClockPlans.Start, new(0, 1));
            Stand(.5f);
            Go(ClockPlans.Pad(6), 6);
        }
        // Drives on clockwise to the pad of an hour and stands on it.
        void StopAt(int hour)
        {
            float a = ClockPlans.AngleOf(site.ToLocal(car.Position));
            float by = Mathf.PosMod(ClockPlans.HourAngle(hour) - a, Mathf.Tau);
            Round(by < .1f ? by + Mathf.Tau : by);
            Stand(2);
        }
        void AtCat()
        {
            var p = site.Talk + site.Across * 3;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        void Open()
        {
            AtCat();
            game.OpenClockmaker(cat);
            Check(game.State == GameState.ClockStatus && Has("ClockCard"), "the cat shows the clockmaker's card");
        }
        ClockLesson Begin(int lesson)
        {
            Open();
            Check(Has($"ClockStart{lesson}"), $"lesson {lesson + 1} has its green check mark");
            game.BeginClockLesson(lesson);
            game._Process(.1f);
            var begun = game.ClockLessonNow;
            Check(
                game.State == GameState.Exploring && begun is { } now && (int)now.Kind! == lesson,
                $"lesson {lesson + 1} begins"
            );
            return begun!;
        }

        // ---- The dial reads clockwise as seen from above ----
        Pose(ClockPlans.Start, new(0, 1));
        game._Process(.1f);
        var right = car.GlobalTransform.Basis.X;
        Check(
            (site.PadOf(3) - site.Middle).Dot(right) > 10 && (site.PadOf(9) - site.Middle).Dot(right) < -10,
            "coming in at the six, the three is on the right hand and the nine on the left, as on a clock"
        );
        Check((site.PadOf(12) - site.Middle).Dot(site.Inward) > 10, "the twelve is at the far side of the plaza");
        Check(tower!.CarHandShown, "the golden hand on the lawn shows while the car is on the plaza");

        // ---- The card ----
        AtCat();
        Check(cat.Guided, "the cat shows his mark");
        Open();
        Check(Has("ClockStart0") && !Has("ClockStart1"), "only the first lesson is open");
        RoundTrip("an empty card");

        // ---- 1. The round ----
        var lesson = Begin(0);
        Check(site.ToLocal(car.Position).DistanceTo(ClockPlans.Start) < 1, "the car waits at the way in");
        Check(!cat.Guided, "the cat shows no mark while a lesson is under way");
        Enter();
        Round(-1.2f);
        Check(game.ClockHudNote == OutlandTexts.ClockWrongWay, "driving against the hands is said to be the wrong way");
        Check(lesson.Done == 0, "and no number is counted that way");
        int coins = game.Coins;
        Round(Mathf.Pi);
        Check(lesson.Done >= 5 && tower.LitStones != 0, "each number passed lights its stone and is counted");
        Round(Mathf.Tau);
        Check(game.ClockLessonNow == null && game.ClockStamps[0], "twelve numbers in turn give the round its stamp");
        Check(game.Coins == coins + ClockPlans.StampCoins, "the stamp pays its coins");
        Check(tower.Stamps == 1, "the tower knows one stamp");

        // ---- 2. The little hand ----
        lesson = Begin(1);
        Enter();
        int first = lesson.Target;
        Check(tower.GoldHour == first, "the pad of the first hour asked for glows gold");
        Check(game.ClockHudWanted == ClockPictureKind.Number, "the corner panel shows the number wanted");
        int wrong = first % 12 + 1;
        int knocks = tower.Knocks;
        coins = game.Coins;
        StopAt(wrong);
        Check(tower.Knocks == knocks + 1 && lesson.Mistakes == 1, "a stop at another hour knocks on a shut door");
        Check(lesson.Target == first && game.Coins == coins, "the hour wanted stays and no coins are paid");
        Check(
            Near(tower.CarHandAngle, ClockPlans.HourAngle(wrong), Mathf.Tau, .2f)
                && Near(tower.DialHour, wrong, 12, .3f),
            "the golden hand and the hands of the tower point where the car stands"
        );
        int calls = tower.Calls;
        StopAt(first);
        Check(lesson.Index == 1, "a stop at the hour wanted sets it");
        Stand(first * .85f + 1);
        Check(tower.Calls == calls + first, "and the cuckoo calls the hour as many times");
        Check(game.Coins == coins + ClockPlans.HourCoins, "an hour set pays its coins");
        StopAt(lesson.Target);
        Check(tower.GoldHour == null, "from the third hour no pad glows gold");
        while (game.ClockLessonNow == lesson)
            StopAt(lesson.Target);
        Check(game.ClockStamps[1], "five hours set give the little hand its stamp");
        RoundTrip("two stamps");

        // ---- 3. What time is it ----
        lesson = Begin(2);
        Check(Near(tower.DialHour, lesson.Target, 12) && tower.GoldHour == null, "the tower shows the hour to read");
        Check(game.ClockHudWanted == ClockPictureKind.Dial, "the corner panel shows the dial");
        Enter();
        Check(Near(tower.DialHour, lesson.Target, 12), "and keeps showing it while the car drives");
        while (game.ClockLessonNow == lesson)
            StopAt(lesson.Target);
        Check(game.ClockStamps[2], "five hours read give the third stamp");

        // ---- 4. Listen to the cuckoo ----
        lesson = Begin(3);
        calls = tower.Calls;
        Enter();
        Stand(lesson.Target * .85f + 4);
        Check(tower.Calls >= calls + lesson.Target, "the cuckoo calls the hour wanted");
        knocks = tower.Knocks;
        StopAt(lesson.Target % 12 + 1);
        Check(tower.Knocks == knocks + 1, "a stop at another hour knocks");
        calls = tower.Calls;
        Stand(lesson.Target * .85f + 5);
        Check(tower.Calls >= calls + lesson.Target, "and the cuckoo calls the hour again");
        while (game.ClockLessonNow == lesson)
            StopAt(lesson.Target);
        Check(game.ClockStamps[3], "five hours heard give the fourth stamp");

        // ---- 5. My day ----
        lesson = Begin(4);
        Check(
            lesson.Scene == ClockPlans.Day[0] && Near(tower.SkyHour, 7, 24),
            "the day begins at seven in the morning"
        );
        Check(game.ClockHudWanted == ClockPictureKind.Scene, "the corner panel shows the scene of the day");
        Enter();
        for (int i = 0; i < ClockPlans.Day.Length; i++)
        {
            Check(
                lesson.Scene == ClockPlans.Day[i] && Near(tower.SkyHour, ClockPlans.Day[i].Hour24, 24),
                $"scene {i + 1}: the sky of the tower shows {ClockPlans.Day[i].Hour24} o'clock"
            );
            StopAt(lesson.Target);
        }
        Check(game.ClockLessonNow == null && game.ClockStamps[4], "the whole day gives the fifth stamp");
        RoundTrip("five stamps");

        // ---- 6. The stopped clocks ----
        lesson = Begin(5);
        var trailer = game.Trailer;
        Check(trailer.Attached, "the trailer is hitched for the stopped clocks");
        Check(game.ClockArrowsTo != null, "the arrows lead to a stopped clock");
        int Nearest() =>
            Enumerable
                .Range(0, ClockPlans.Clocks)
                .Where(i => !game.ClocksFixed[i])
                .OrderBy(i => site.Clocks[i].DistanceTo(car.Position))
                .First();
        void Fetch(int clock)
        {
            var p = site.Clocks[clock] + site.Faces[clock] * 3;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            Stand(4);
            Check(game.ClockLessonNow?.Carrying == clock, $"clock {clock} is loaded when the car stands by it");
            Check(trailer.Cargo != null && !stopped!.ClockShown(clock), "it rides on the trailer, not on its post");
        }
        int clockNow = Nearest();
        Check(game.ClockArrowsTo!.Value.DistanceTo(site.Clocks[clockNow]) < 1, "the arrows lead to the nearest clock");
        Fetch(clockNow);
        Check(game.ClockHudWanted == ClockPictureKind.Dial, "the corner panel shows the clock on the trailer");
        RoundTrip("a clock on the trailer");
        Check(
            game.ClockLessonNow == null && trailer.Cargo == null && stopped!.ClockShown(clockNow),
            "a load ends the lesson and the clock hangs on its post again"
        );
        lesson = Begin(5);
        for (int n = 0; n < ClockPlans.Clocks; n++)
        {
            clockNow = Nearest();
            Fetch(clockNow);
            int hour = site.Hours[clockNow];
            Enter();
            coins = game.Coins;
            if (n == 0)
            {
                knocks = tower.Knocks;
                StopAt(hour % 12 + 1);
                Check(
                    tower.Knocks == knocks + 1 && lesson.Carrying == clockNow,
                    "a wrong hour keeps the clock stopped"
                );
            }
            StopAt(hour);
            Check(game.ClocksFixed[clockNow] && tower.WorkshopClockShown(clockNow), $"clock {clockNow} goes again");
            Check(
                game.Coins
                    == coins
                        + (n == 0 ? ClockPlans.ClockCoins / 2 : ClockPlans.ClockCoins)
                        + (n == ClockPlans.Clocks - 1 ? ClockPlans.StampCoins : 0),
                "a clock set going pays its coins, fewer after a mistake"
            );
            Check(!stopped!.ClockShown(clockNow), "its post stays empty");
        }
        Check(game.ClockLessonNow == null && game.ClockStamps[5], "four clocks set going give the sixth stamp");
        RoundTrip("the stopped clocks set going");

        // ---- 7. The big day ----
        lesson = Begin(6);
        Check(Near(ClockPlans.HourOfValley(game.Weather.Clock), 6, 24, .1f), "the big day begins at six in the valley");
        Enter();
        // Three mistakes: the day goes on, but gives no stamp.
        for (int m = 0; m < 3; m++)
            StopAt(lesson.Target % 12 + 1);
        Check(lesson.Mistakes == 3, "three stops at other hours are three mistakes");
        while (game.ClockLessonNow == lesson)
            StopAt(lesson.Target);
        Check(!game.ClockStamps[6], "with three mistakes the big day gives no stamp");
        Check(Near(ClockPlans.HourOfValley(game.Weather.Clock), 7, 24, .1f), "and the valley wakes at seven again");
        lesson = Begin(6);
        Enter();
        coins = game.Coins;
        for (int i = 0; i < ClockPlans.Day.Length; i++)
        {
            StopAt(lesson.Target);
            if (i < ClockPlans.Day.Length - 1)
                Check(
                    Near(ClockPlans.HourOfValley(game.Weather.Clock), ClockPlans.Day[i].Hour24, 24, .1f),
                    $"the valley's sky goes to {ClockPlans.Day[i].Hour24} o'clock with the scene"
                );
        }
        Check(game.ClockLessonNow == null && game.ClockStamps.All(stamp => stamp), "the big day fills the card");
        Check(
            game.Coins == coins + ClockPlans.Day.Length * ClockPlans.HourCoins + ClockPlans.BigDayCoins,
            "the big day pays its coins"
        );
        Check(cuckoo!.IsOwned, "the cuckoo comes with the full card");
        Check(tower.FlagShown, "the flag of a full card flies over the workshop");
        AtCat();
        Check(!cat.Guided, "with a full card the cat shows no mark");
        RoundTrip("a full card");
        Check(cuckoo.IsOwned && tower.FlagShown, "the cuckoo and the flag stay after a load");

        // ---- The valley's time ----
        Open();
        Check(Has("ClockSetDay") && Has("ClockSetNight"), "a full card offers the sun and the moon");
        Check(!Has("ClockStart5"), "the stopped clocks are not driven again, as all of them go");
        Check(
            Enumerable.Range(0, ClockPlans.Lessons).Where(i => i != 5).All(i => Has($"ClockStart{i}")),
            "every other lesson can be driven again"
        );
        game.BeginClockSetTime(true);
        Check(game.ClockLessonNow is { SettingTime: true, Night: true }, "the moon sets the time of the night");
        Enter();
        StopAt(9);
        Check(game.ClockLessonNow == null, "a stop sets the time");
        Check(
            Near(ClockPlans.HourOfValley(game.Weather.Clock), 21, 24, .1f),
            "the moon and the nine are nine at night"
        );
        Stand(.5f);
        Check(Near(tower.DialHour, 9, 12, .25f), "the tower shows the valley's time");
        Open();
        game.BeginClockSetTime(false);
        Enter();
        StopAt(3);
        Check(
            Near(ClockPlans.HourOfValley(game.Weather.Clock), 15, 24, .1f),
            "the sun and the three are three in the day"
        );

        // ---- A lesson driven again, and one left ----
        lesson = Begin(1);
        Enter();
        coins = game.Coins;
        while (game.ClockLessonNow == lesson)
            StopAt(lesson.Target);
        Check(
            game.Coins == coins + ClockPlans.Goal(ClockLessonKind.Hand) * ClockPlans.ReplayCoins,
            "a lesson driven again pays a coin an hour and no stamp coins"
        );
        lesson = Begin(0);
        Enter();
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.ClockLessonNow == null, "a car that drives away from the plaza ends the lesson");
        Check(game.ClockHudNote == OutlandTexts.ClockAbandoned, "and the corner panel says so");

        // ---- Saves ----
        Rejected(data => data.ClockTower = null!, "no section of the clock plaza");
        Rejected(data => data.ClockTower.Stamps = null!, "no stamps");
        Rejected(data => data.ClockTower.Fixed = null!, "no stopped clocks");
        Rejected(data => data.ClockTower.Stamps = new bool[6], "stamps of six lessons");
        Rejected(data => data.ClockTower.Fixed = new bool[3], "three stopped clocks");
        Rejected(
            data =>
            {
                data.ClockTower.Stamps = new[] { true, false, true, false, false, false, false };
                data.ClockTower.Fixed = new bool[4];
            },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(
            data =>
            {
                data.ClockTower.Stamps = new[] { true, true, false, false, false, false, false };
                data.ClockTower.Fixed = new[] { true, false, false, false };
            },
            "a clock going before the lessons before the stopped clocks"
        );
        Rejected(
            data =>
            {
                data.ClockTower.Stamps = new[] { true, true, true, true, true, false, false };
                data.ClockTower.Fixed = new[] { true, true, true, true };
            },
            "all clocks going without the stamp of the stopped clocks"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ClockStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.ClockmakerId;
            },
            "the captain's panel at the cat"
        );
        // A save from before the plaza: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("ClockTower");
            string file = DiagnosticArtifacts.PathFor("clock-checks/before-the-plaza.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { ClockTower.Stamps.Length: ClockPlans.Lessons, ClockTower.Fixed.Length: ClockPlans.Clocks }
                    && read.ClockTower.Stamps.All(stamp => !stamp)
                    && read.ClockTower.Fixed.All(going => !going),
                "a save from before the plaza loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.ClockStamps.All(stamp => !stamp)
                    && !tower.FlagShown
                    && Enumerable.Range(0, ClockPlans.Clocks).All(stopped!.ClockShown),
                "and the card is empty and every clock hangs on its post"
            );
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the plaza's frame. The trees planned where the plaza now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the plaza is built.
    /// </summary>
    private bool Trunk(ClockSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
