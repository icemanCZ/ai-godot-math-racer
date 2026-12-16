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
/// The wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>): the yard stands beside a road with its
/// fence clear of trees and of other characters and nothing solid on its pads or its ring; the calendar opens its lessons
/// one after another and each is driven as a child would drive it, through the game's own entry points: a thing taken to
/// the wrong season, a round against the arrows, the tree's looks tapped in the dormouse's panel, the weather of the sky,
/// clothes chosen in the wardrobe that do not fit; eight stamps bring Hajánek, the flag and the snowman and let the
/// valley change its season, which is saved; a car that drives away ends a lesson; a save from before the wheel of the
/// year loads with an empty calendar; the damaged saves are turned down.
/// </summary>
public partial class SeasonsChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public SeasonsChecks(Game game, World world, Vehicle car)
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
            GD.Print("SEASONS_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("seasons-checks/progress.json");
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
                $"the calendar restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"seasons-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The yard, its dormouse and the kit ----
        var yard = world.SeasonsYard;
        var site = world.SeasonsPlace;
        var dormouse = world.Dormouse;
        Check(yard != null && site != null && dormouse != null, "the valley has the wheel of the year");
        Check(world.ActorId(dormouse!) == World.DormouseId, $"the dormouse has the ID {World.DormouseId}");
        Check(dormouse!.Role is SeasonsRole, "the dormouse has the dormouse's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the yard opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == dormouse || !world.InSeasonsZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        for (float x = -SeasonsPlans.FenceAcross + 2; x < SeasonsPlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < SeasonsPlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the yard or before its gate");
        var ring = Enumerable
            .Range(0, 48)
            .Select(i => SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, i * Mathf.Tau / 48));
        var free = SeasonsPlans
            .AllSpots()
            .Select(SeasonsPlans.PadOf)
            .Concat(ring)
            .Concat(Enumerable.Range(0, SeasonsPlans.Heaps).Select(SeasonsPlans.HeapAt))
            .Append(SeasonsPlans.Start)
            .ToArray();
        var blocking = yard!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => free.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a pad or the ring ({blocking.Count})");
        var kit = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.DormouseKit);
        Check(kit != null && !kit.IsOwned && kit.Collector == dormouse, "the kit Hajánek waits by the dormouse");
        Check(game.SeasonsStamps.All(stamp => !stamp), "the calendar has no stamp yet");
        Check(!yard.FlagShown && game.ValleySeasonNow == ValleySeason.Summer, "no flag yet, and the valley is green");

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
            var lesson = game.SeasonsLessonNow;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
                // The lesson put the car back, or ended: the drive stops there.
                if (game.SeasonsLessonNow != lesson || Here().DistanceTo(from + direction * t) > 1)
                    return;
            }
        }
        void StopAt(Vector2 point)
        {
            Pose(point - SeasonsPlans.StartDirection * 7, SeasonsPlans.StartDirection);
            game._Process(Step);
            Go(point);
            Stand(1.5f);
        }
        void Visit(SeasonsSpot spot) => StopAt(SeasonsPlans.PadOf(spot));
        void StopIn(Season season) => StopAt(SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(season) + .35f));
        void Ride(float from, float to)
        {
            Pose(SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, from), SeasonsPlans.Clockwise(from));
            game._Process(Step);
            var lesson = game.SeasonsLessonNow;
            int steps = Mathf.CeilToInt(Mathf.Abs(to - from) * SeasonsPlans.RingRadius / (5 * Step));
            for (int i = 1; i <= steps && game.SeasonsLessonNow == lesson; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps);
                Pose(
                    SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, a),
                    SeasonsPlans.Clockwise(a) * Mathf.Sign(to - from)
                );
                game._Process(Step);
            }
        }
        SeasonsLesson Now() => game.SeasonsLessonNow!;
        void AtDormouse()
        {
            Pose(SeasonsPlans.TalkPad, SeasonsPlans.StartDirection);
            game._Process(.1f);
        }
        void Open()
        {
            AtDormouse();
            game.OpenDormouse(dormouse);
            Check(game.State == GameState.SeasonsStatus && Has("SeasonsCalendar"), "the dormouse shows the calendar");
        }
        SeasonsLesson Begin(int lesson)
        {
            Open();
            Check(Has($"SeasonsStart{lesson}"), $"lesson {lesson + 1} can begin");
            game.BeginSeasonsLesson(lesson);
            var begun = game.SeasonsLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(game.Trailer.Attached, "with the trailer hitched");
            return begun!;
        }
        void Stamped(int lesson, string what)
        {
            Check(game.SeasonsLessonNow == null, $"{what}: the lesson is over");
            Check(game.SeasonsStamps[lesson], $"{what} gives the stamp {lesson + 1}");
            Check(yard.Stamps == lesson + 1, $"the yard shows {lesson + 1} stamps");
        }
        void Solve(SeasonsTask task)
        {
            var lesson = Now();
            switch (task.Kind)
            {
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
                    if (task.Season == Season.Summer)
                    {
                        Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)Season.Summer));
                        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                    }
                    else if (task.Season == Season.Autumn)
                    {
                        for (int h = 0; h < SeasonsPlans.Heaps; h++)
                        {
                            Pose(SeasonsPlans.HeapAt(h) - SeasonsPlans.StartDirection * 6, SeasonsPlans.StartDirection);
                            game._Process(Step);
                            Go(SeasonsPlans.HeapAt(h));
                        }
                        Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)Season.Autumn));
                    }
                    else
                    {
                        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                        Visit(new SeasonsSpot(SeasonsSpotKind.Tree, (int)task.Season));
                    }
                    break;
                case SeasonsTaskKind.Order:
                    if (!lesson.PanelOpen)
                    {
                        AtDormouse();
                        game.OpenDormouse(dormouse);
                    }
                    Check(
                        game.State == GameState.SeasonsStatus && Has("SeasonsLooks"),
                        "the dormouse's panel is the row"
                    );
                    foreach (var season in SeasonsPlans.Seasons)
                        game.TapSeasonsLook((int)season);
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
                    Visit(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
                    Check(game.State == GameState.SeasonsStatus && Has("SeasonsClothes"), "the wardrobe opens");
                    foreach (var slot in SeasonsPlans.SlotsFor(task.Dress))
                        game.ToggleSeasonsClothes(
                            (int)
                                SeasonsPlans.AllClothes.First(c =>
                                    SeasonsPlans.SlotOf(c) == slot && SeasonsPlans.Fits(c, task.Dress)
                                )
                        );
                    game.LoadSeasonsClothes();
                    Check(game.State == GameState.Exploring, "the wardrobe shuts when the clothes are loaded");
                    Visit(new SeasonsSpot(SeasonsSpotKind.Kit, (int)task.Season));
                    break;
                case SeasonsTaskKind.Day:
                    if (task.Ask == DayAsk.Walk)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Day, task.Day));
                    else
                    {
                        Go(SeasonsPlans.DayPad(task.FromDay) + new Vector2(0, -3.2f));
                        Go(SeasonsPlans.DayPad(task.Day) + new Vector2(0, -3.2f));
                        Go(SeasonsPlans.DayPad(task.Day));
                        Stand(1.5f);
                    }
                    break;
                case SeasonsTaskKind.School:
                    for (int day = 0; day < 5 && game.SeasonsLessonNow == lesson; day++)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Day, day));
                    break;
                default:
                    StopIn(task.Wanted);
                    break;
            }
        }
        void Through(SeasonsLesson lesson)
        {
            for (int guard = 0; guard < 60 && game.SeasonsLessonNow == lesson && lesson.Task is { } task; guard++)
                Solve(task);
        }

        // ---- 1. Four gardens ----
        var gardens = Begin(0);
        Stand(Step);
        Check(
            game.SeasonsHudShown && game.SeasonsHudWanted == SeasonsPictureKind.Season,
            "the corner panel shows the season wanted"
        );
        Check(yard.GoldQuarter == gardens.Task!.Wanted, "the quarter wanted glows gold");
        while (gardens.Task is { Kind: SeasonsTaskKind.Visit } visit)
            StopIn(visit.Season);
        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
        Check(gardens.Cargo is { Kind: SeasonsCargo.Thing } && game.Trailer.Cargo != null, "the basket loads a thing");
        StopIn(SeasonsPlans.After(gardens.Task!.Wanted));
        Check(gardens.Mistakes == 1 && gardens.Cargo != null, "a thing taken to another season stays on the trailer");
        Through(gardens);
        Stamped(0, "the four gardens");

        // ---- 2. The wheel of the year ----
        var wheel = Begin(1);
        while (wheel.Task is { Kind: SeasonsTaskKind.Next or SeasonsTaskKind.Before } neighbour)
        {
            Check(Here().DistanceTo(SeasonsPlans.OnRing(neighbour.From).Point) < 1, "the car waits on the ring");
            StopIn(neighbour.Wanted);
        }
        {
            float a = SeasonsPlans.AngleOf(wheel.Task!.From);
            Ride(a, a + 2.2f);
            Check(wheel.Gates >= 1, "a gate of the year driven through with the arrows counts");
            Ride(a + 2.2f, a + .3f);
            Check(wheel.Gates == 0, "against the arrows the round starts again");
        }
        Through(wheel);
        Stamped(1, "the wheel of the year");

        // ---- 3. The tree all year ----
        var tree = Begin(2);
        Stand(Step);
        Check(yard.Tree.Look == Season.Spring, "the tree blossoms in its spring job");
        Through(tree);
        Stamped(2, "the tree all year");
        Check(yard.Tree.BirdBox, "the bird box stays on the tree");

        // ---- 4. Animals in winter ----
        var animals = Begin(3);
        Through(animals);
        Stamped(3, "the animals in winter");

        // ---- 5. The weather ----
        var weather = Begin(4);
        Check(
            game.Weather.Current != WeatherKind.Clear || weather.Task?.Sky == SkyWeather.Sun,
            "the sky shows the weather"
        );
        Through(weather);
        Stamped(4, "the weather");
        Check(game.Weather.Current == WeatherKind.Clear, "the sky clears after the lesson");

        // ---- 6. Dress Hajánek ----
        var dress = Begin(5);
        {
            var first = dress.Task!;
            Visit(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
            Check(game.State == GameState.SeasonsStatus && Has("SeasonsClothes"), "the wardrobe opens its panel");
            var misfit = SeasonsPlans.AllClothes.First(c => !SeasonsPlans.Fits(c, first.Dress));
            game.ToggleSeasonsClothes((int)misfit);
            game.LoadSeasonsClothes();
            Visit(new SeasonsSpot(SeasonsSpotKind.Kit, (int)first.Season));
            Check(
                dress.Mistakes == 1 && dress.Cargo?.Worn.Contains(misfit) == true,
                "clothes that do not fit come back"
            );
            Check(yard.KitShown, "Hajánek waits in the quarter of the weather");
        }
        Through(dress);
        Stamped(5, "dress Hajánek");

        // ---- 7. The week ----
        var week = Begin(6);
        Through(week);
        Stamped(6, "the week");

        // ---- 8. The great year ----
        Through(Begin(7));
        Stamped(7, "the great year");
        Check(game.SeasonsStamps.All(stamp => stamp) && yard.FlagShown, "the full calendar raises the flag");
        Check(kit!.IsOwned, "the full calendar brings the kit Hajánek");
        RoundTrip("a full calendar");

        // ---- The season of the valley ----
        Open();
        Check(Has("SeasonsValleyWinter"), "a full calendar offers the seasons of the valley");
        game.SetValleySeason((int)ValleySeason.Winter);
        Check(game.ValleySeasonNow == ValleySeason.Winter, "the valley turns to winter");
        game.CloseSeasonsPanel();
        Stand(ValleySeasonLook.Blend + 1);
        Check(game.ValleyLook is { Weights.Z: > .99f }, "the grass and the leaves turn white");
        RoundTrip("a winter valley");
        Check(game.ValleySeasonNow == ValleySeason.Winter, "the season of the valley is saved");

        // ---- A lesson left ----
        Begin(0);
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.SeasonsLessonNow == null, "a car that drives away from the yard ends the lesson");
        Check(game.SeasonsHudNote == SeasonsTexts.Abandoned, "and the corner panel says so");
        Check(game.Trailer.Cargo == null, "and the trailer carries nothing of the wheel of the year");

        // ---- Saves ----
        Rejected(data => data.Seasons = null!, "no section of the wheel of the year");
        Rejected(data => data.Seasons.Stamps = new bool[7], "stamps of seven lessons");
        Rejected(
            data =>
            {
                data.Seasons.Stamps = new[] { true, true, false, false, false, false, false, false };
                data.Seasons.Valley = (int)ValleySeason.Autumn;
                data.Seasons.Earned = new bool[SeasonsPlans.Lessons];
            },
            "a season of the valley without a full calendar"
        );
        Rejected(data => data.Seasons.Valley = 9, "a season that does not exist");
        Rejected(
            data =>
            {
                data.State = GameState.SeasonsStatus;
                data.Nearby = World.ShepherdId;
            },
            "the calendar at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.DormouseId;
            },
            "the captain's panel at the dormouse"
        );
        // A save from before the wheel of the year: the section is not in the file, and the calendar is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Seasons");
            // Nor had the year turned by itself then: the season of the year is not in the file either.
            old["Day"]!.AsObject().Remove("Season");
            string file = DiagnosticArtifacts.PathFor("seasons-checks/before-the-seasons.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Seasons.Stamps.Length: SeasonsPlans.Lessons, Seasons.Valley: 0 }
                    && read.Seasons.Stamps.All(stamp => !stamp),
                "a save from before the wheel of the year loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.SeasonsStamps.All(stamp => !stamp)
                    && !yard.FlagShown
                    && game.ValleySeasonNow == ValleySeason.Summer,
                "and the calendar is empty, with no flag and a green valley"
            );
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the yard's frame. The trees planned where the yard now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the yard is built.
    /// </summary>
    private bool Trunk(SeasonsSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
