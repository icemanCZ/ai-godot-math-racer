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
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>): the meadow stands beside a road with no tree and no other
/// character in it and nothing solid on its leaves; in the game for one the ants have no marker and no lesson, only a
/// word and the blinking button of the game for two; with the screen divided their marker is red while the others stay
/// yellow; each lesson is driven with both cars as two children would drive it: a wrong pair, a car on the other car's
/// grid, one car alone, and the log loaded too near, carried, dropped, loaded again and laid down at the store; the six
/// stamps bring the little ants, one after each car; the free play adds; making the screen whole ends a lesson and hides
/// the red marker; cars that drive away end a lesson; the card is saved, a save from before the meadow loads with an
/// empty card and the damaged saves are turned down.
/// </summary>
public partial class DuoChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private static readonly Color Yellow = new("ffeb3b");
    private static readonly Color Red = new(DuoPlans.Red);

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public DuoChecks(Game game, World world, Vehicle car)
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
            GD.Print("DUO_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("duo-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"duo-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The meadow, the ants and the little ant ----
        var meadow = world.DuoMeadow;
        var site = world.DuoPlace;
        var ants = world.Ants;
        Check(meadow != null && site != null && ants != null, "the valley has the ants' meadow");
        Check(world.ActorId(ants!) == World.AntsId, $"the ants have the ID {World.AntsId}");
        Check(ants!.Role is DuoRole, "the ants have the role for two");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the meadow opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == ants || !world.InDuoZone(actor.Position)),
            "no other character stands in the meadow or at the store"
        );
        int trees = 0;
        for (float x = -DuoPlans.FenceAcross + 2; x < DuoPlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < DuoPlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the meadow or before its gate");
        var pads = Enumerable
            .Range(0, DuoPlans.Numbers)
            .SelectMany(n => new[] { DuoPlans.Leaf(true, n), DuoPlans.Leaf(false, n) })
            .Append(DuoPlans.TikStart)
            .Append(DuoPlans.TakStart)
            .Append(DuoPlans.LogPile + new Vector2(3.2f, 0))
            .Append(DuoPlans.LogPile + new Vector2(-3.2f, 0))
            .ToArray();
        var blocking = meadow!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => pads.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a leaf or a starting place ({blocking.Count})");
        var drobek = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Ant);
        Check(drobek != null && !drobek.IsOwned && drobek.Collector == ants, "the little ant Drobek waits by the ants");
        Check(game.DuoStamps.All(stamp => !stamp), "the card has no stamp yet");
        Check(!meadow.FlagShown && meadow.StoredLogs == 0, "no flag and no log in the store yet");

        // ---- The game for one ----
        void AtAnts()
        {
            var p = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        AtAnts();
        Check(!ants.Guided, "in the game for one the ants have no marker");
        int blinks = game.SplitButtonBlinks;
        game.OpenAnts(ants);
        Check(
            game.State == GameState.Exploring && !Has("DuoCard"),
            "in the game for one the ants open no card and begin no lesson"
        );
        Check(game.SplitButtonBlinks == blinks + 1, "and the button of the game for two blinks");

        // ---- Two cars ----
        game.ToggleSplitScreen();
        Check(game.SplitActive && game.SecondCar != null, "the screen is divided");
        var second = game.SecondCar!;
        game._Process(.1f);
        Check(ants.Guided && !ants.GuidedThere, "in the game for two the ants show their marker");
        Check(ants.MarkerColor == Red, "and it is red");
        var others = world
            .InteractionActors.Where(actor => actor != ants && actor.Guided && !actor.GuidedThere)
            .ToList();
        // Another task for two (the football referee) shows its red marker too.
        Check(
            others.All(actor => actor.MarkerColor == Yellow || actor.Role.ForTwo),
            $"the other markers stay yellow, but for other tasks for two ({others.Count})"
        );

        // ---- How the checks drive ----
        Vector2 Here(Vehicle driven) => site.ToLocal(driven.Position);
        void Pose(Vehicle driven, Vector2 p, Vector2 direction) =>
            driven.SetPose(meadow.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Drives one car in a line to a point of the meadow while the other stands.
        void Go(Vehicle driven, Vector2 to, float speed = 5)
        {
            var from = Here(driven);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(driven, from + direction * t, direction);
                game._Process(Step);
            }
        }
        // Drives both cars at once, each in a line to its point, the same share of the way at every step.
        void Both(Vector2 tikTo, Vector2 takTo, float speed = 5)
        {
            var tikFrom = Here(car);
            var takFrom = Here(second);
            float length = Mathf.Max((tikTo - tikFrom).Length(), (takTo - takFrom).Length());
            if (length < .01f)
                return;
            var tikDirection = (tikTo - tikFrom).Normalized();
            var takDirection = (takTo - takFrom).Normalized();
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                float share = t / length;
                Pose(car, tikFrom.Lerp(tikTo, share), tikDirection == Vector2.Zero ? new(0, 1) : tikDirection);
                Pose(second, takFrom.Lerp(takTo, share), takDirection == Vector2.Zero ? new(0, 1) : takDirection);
                game._Process(Step);
            }
        }
        void Open()
        {
            AtAnts();
            game.OpenAnts(ants);
            Check(game.State == GameState.DuoStatus && Has("DuoCard"), "the ants show the card for two");
        }
        DuoLesson Begin(int lesson)
        {
            Open();
            Check(
                Has($"DuoStart{lesson}") || lesson == DuoPlans.Lessons && Has("DuoFree"),
                $"lesson {lesson + 1} can begin"
            );
            game.BeginDuoLesson(lesson);
            var begun = game.DuoLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(
                Here(car).DistanceTo(DuoPlans.TikStart) < 1 && Here(second).DistanceTo(DuoPlans.TakStart) < 1,
                "both cars wait inside the gate, the first on the left and the second on the right"
            );
            Check(game.State == GameState.Exploring, "and drive");
            Check(!ants.Guided, "the red marker goes while the lesson is on");
            return begun!;
        }
        // Both cars back at the gate, then Tik to his leaf and Tak to hers, each standing.
        void Pair(int tik, int tak)
        {
            Both(DuoPlans.TikStart, DuoPlans.TakStart);
            Stand(.5f);
            Go(car, DuoPlans.Leaf(true, tik));
            Stand(1);
            Go(second, DuoPlans.Leaf(false, tak));
            Stand(1);
        }
        (int Tik, int Tak) Answer(DuoLesson lesson)
        {
            int target = lesson.Task!.Value.Target;
            return lesson.Kind switch
            {
                DuoLessonKind.Five or DuoLessonKind.Ten => (1, target - 1),
                DuoLessonKind.More => (4, 4 + target),
                _ => (target, target),
            };
        }
        void Play(DuoLesson lesson)
        {
            for (int round = 0; round < 20 && game.DuoLessonNow == lesson; round++)
            {
                var (tik, tak) = Answer(lesson);
                int done = lesson.Done;
                Pair(tik, tak);
                Check(lesson.Done == done + 1, $"{lesson.Kind}: {tik} and {tak} answer the round");
            }
        }
        void Stamped(int lesson, string what)
        {
            Check(game.DuoLessonNow == null, $"{what}: the lesson is over");
            Check(game.DuoStamps[lesson], $"{what} gives the stamp {lesson + 1}");
        }

        // ---- 1. Together ----
        Open();
        Check(Has("DuoStart0") && !Has("DuoStart1") && !Has("DuoFree"), "only the first lesson is open");
        int coins = game.Coins;
        var lesson = Begin(0);
        Stand(.5f);
        Check(game.DuoHudShown && game.DuoHudNote == DuoTexts.NoteTogether, "the panel at the top says what to do");
        int target = lesson.Task!.Value.Target;
        Check(meadow.Glowing.Count() == 2, "two leaves glow, one in each grid");
        Pair(target, target == 10 ? 9 : target + 1);
        Check(lesson.Mistakes == 1 && lesson.Done == 0, "a car on another leaf is a mistake and the round waits");
        Go(second, DuoPlans.Leaf(false, target));
        Stand(1);
        Check(lesson.Done == 1, "both cars on the red leaves answer the round");
        Play(lesson);
        Stamped(0, "together");
        Check(
            game.Coins
                == coins + DuoPlans.StampCoins + (DuoPlans.Goal(DuoLessonKind.Together) - 1) * DuoPlans.RoundCoins,
            $"together pays its stamp and the rounds found at once ({game.Coins - coins})"
        );
        Check(meadow.Stamps == 1, "the meadow shows one stamp");
        Check(ants.Guided && ants.MarkerColor == Red, "the red marker is back after the lesson");

        // ---- The screen made whole in the middle of a lesson ----
        Begin(1);
        game.ToggleSplitScreen();
        game._Process(.1f);
        Check(!game.SplitActive && game.DuoLessonNow == null, "making the screen whole ends the lesson");
        Check(!ants.Guided, "and the red marker goes");
        game.ToggleSplitScreen();
        second = game.SecondCar!;
        game._Process(.1f);
        Check(ants.Guided && ants.MarkerColor == Red, "dividing the screen again brings the red marker back");

        // ---- 2. The same number ----
        lesson = Begin(1);
        Play(lesson);
        Stamped(1, "the same number");

        // ---- 3. Five, with a car on the other grid and one car alone ----
        lesson = Begin(2);
        target = lesson.Task!.Value.Target;
        Go(car, DuoPlans.Leaf(false, 3));
        Stand(1);
        Check(lesson.TikOn == -1 && lesson.Chosen == null, "the first car on the second car's grid stands on nothing");
        Both(DuoPlans.TikStart, DuoPlans.TakStart);
        Go(car, DuoPlans.Leaf(true, 1));
        Stand(1);
        Check(
            lesson.TikOn == 1 && lesson.Chosen == (true, 1) && lesson.Done == 0,
            "one car alone has chosen and waits"
        );
        Go(second, DuoPlans.Leaf(false, target));
        Stand(1);
        Check(lesson.Mistakes == 1 && lesson.Done == 0, "a pair that makes more than five is a mistake");
        Go(second, DuoPlans.Leaf(false, target - 1));
        Stand(1);
        Check(lesson.Done == 1, "a pair that makes five answers the round");
        Play(lesson);
        Stamped(2, "five");

        // ---- 4. Ten ----
        lesson = Begin(3);
        Play(lesson);
        Stamped(3, "ten");

        // ---- 5. More and less ----
        lesson = Begin(4);
        Play(lesson);
        Stamped(4, "more and less");
        Check(!drobek!.IsOwned, "five stamps do not bring the little ant yet");

        // ---- 6. The log on two cars ----
        coins = game.Coins;
        lesson = Begin(5);
        var pile = OnFlat(site.Pile);
        var store = site.ToLocal(site.Store);
        var way = (store - DuoPlans.LogPile).Normalized();
        var side = new Vector2(-way.Y, way.X) * 3.2f;
        Check(
            game.DuoArrowsTo is { } toPile && OnFlat(toPile).DistanceTo(pile) < 1,
            "red arrows lead to the pile of logs"
        );
        Both(DuoPlans.LogPile + new Vector2(1, -2), DuoPlans.LogPile + new Vector2(-1, -2));
        Stand(1);
        Check(lesson.Log == DuoLogState.Pile, "two cars too near each other do not take the log");
        int delivered = 0;
        for (int log = 0; log < DuoPlans.Logs; log++)
        {
            // From the pile, side by side, to the store.
            Both(DuoPlans.LogPile + side, DuoPlans.LogPile - side);
            Stand(1);
            Check(lesson.Log == DuoLogState.Carried, $"log {log + 1}: two cars apart take the log");
            Check(meadow.LogCarried, $"log {log + 1}: the log lies across the cars");
            Check(
                game.DuoArrowsTo is { } toStore && OnFlat(toStore).DistanceTo(OnFlat(site.Store)) < 1,
                $"log {log + 1}: the arrows lead to the store"
            );
            if (log < 2)
            {
                // Half the way, then the cars come too near (the first log) or go too far apart (the second).
                var half = DuoPlans.LogPile + (store - DuoPlans.LogPile) / 2;
                Both(half + side, half - side);
                Check(lesson.Log == DuoLogState.Carried, $"log {log + 1}: the log is carried half the way");
                var spread = side.Normalized() * (log == 0 ? 1 : 9);
                Both(half + spread, half - spread, 2);
                Check(lesson.Log == DuoLogState.Fallen, $"log {log + 1}: the log slid down");
                Check(!meadow.LogCarried, $"log {log + 1}: and lies on the ground");
                Check(
                    game.DuoArrowsTo is { } toLog && OnFlat(toLog).DistanceTo(lesson.LogAt) < 1,
                    $"log {log + 1}: the arrows lead to the log"
                );
                Both(half + side, half - side);
                Stand(1);
                Check(lesson.Log == DuoLogState.Carried, $"log {log + 1}: the log is taken again where it fell");
            }
            Both(store + side, store - side);
            Stand(.5f);
            delivered++;
            Check(
                lesson.Done == delivered || game.DuoLessonNow == null,
                $"log {log + 1}: the log is laid down at the store"
            );
        }
        Check(lesson.Drops == 2, $"the log slid down twice ({lesson.Drops})");
        Stamped(5, "the log");
        Check(
            // Coins by the road on the way to the store may be picked up too.
            game.Coins
                >= coins + DuoPlans.StampCoins + DuoPlans.Logs * DuoPlans.RoundCoins,
            $"the log pays its stamp and each log ({game.Coins - coins})"
        );
        Check(meadow.StoredLogs == DuoPlans.Logs, "the logs lie in the store");
        Check(drobek!.IsOwned && meadow.FlagShown && meadow.Stamps == DuoPlans.Lessons, "the full card brings Drobek");
        Check(!ants.Guided, "a full card has no red marker");

        // ---- The free play and Zrnko ----
        lesson = Begin(DuoPlans.Lessons);
        Pair(3, 4);
        Check(lesson.TikOn == 3 && lesson.TakOn == 4 && game.DuoLessonNow == lesson, "the free play adds and goes on");
        Check(game.DuoHudShown && game.DuoHudNote == DuoTexts.Sum(3, 4), "the panel at the top says the sum");
        Both(new Vector2(4, -12), new Vector2(-4, -12), 12);
        Stand(1);
        Check(game.DuoLessonNow == null, "two cars that drive away from the meadow end the lesson");
        Check(game.DuoHudNote == DuoTexts.Abandoned, $"and the panel at the top says so ({game.DuoHudNote})");
        Stand(2);
        Check(
            meadow.SecondPet.GlobalPosition.DistanceTo(second.GlobalPosition) < 10,
            "the little ant Zrnko runs after the second car"
        );

        // ---- Saves ----
        game.ToggleSplitScreen();
        Check(!game.SplitActive, "the screen is whole again");
        RoundTrip("a full card");
        Check(game.DuoStamps.All(stamp => stamp) && meadow.FlagShown, "a full card loads with its flag");
        {
            var data = game.CaptureProgress();
            data.Duo.Stamps = new[] { true, true, true, false, false, false };
            data.Duo.Earned = new[] { true, true, true, false, false, false };
            game.RestoreProgress(data);
        }
        RoundTrip("three stamps");
        Check(
            game.DuoStamps.Count(stamp => stamp) == 3 && meadow.Stamps == 3 && !meadow.FlagShown,
            "three stamps load, with no flag"
        );
        Rejected(data => data.Duo = null!, "no section of the ants' meadow");
        Rejected(data => data.Duo.Stamps = null!, "no stamps");
        Rejected(data => data.Duo.Stamps = new bool[7], "stamps of seven lessons");
        Rejected(
            data => data.Duo.Stamps = new[] { true, false, true, false, false, false },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(
            data =>
            {
                data.State = GameState.DuoStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card for two at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShapesStatus;
                data.Nearby = World.AntsId;
            },
            "the giraffe's card at the ants"
        );
        // A save from before the meadow: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Duo");
            string file = DiagnosticArtifacts.PathFor("duo-checks/before-the-meadow.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Duo.Stamps.Length: DuoPlans.Lessons } && read.Duo.Stamps.All(stamp => !stamp),
                "a save from before the meadow loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.DuoStamps.All(stamp => !stamp) && !meadow.FlagShown && meadow.StoredLogs == 0,
                "and the card is empty, with no flag and no log in the store"
            );
        }
    }

    private static Vector2 OnFlat(Vector3 p) => new(p.X, p.Z);

    private bool Trunk(DuoSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
