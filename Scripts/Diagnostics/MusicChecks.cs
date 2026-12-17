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
/// The music glade of the blackbird Bedřich (<c>docs/MUSIC_PLAN.md</c>): the glade stands beside a road with its fence
/// clear of trees and of other characters and nothing solid on its pads, its stairs or its singing road; the card opens
/// its lessons one after another and each is driven as a child would drive it, through the game's own entry points: a
/// wrong bar, the quiet drum taken for the loud one, a rhythm tapped with the talk key and one tapped short, the wrong
/// instrument brought to the stage, a tune played back on the stairs; eight notes bring Ťukálek and the flag and let the
/// road sing another song, which is saved; a car that drives away ends a lesson; a save from before the glade loads
/// with an empty card; the damaged saves are turned down.
/// </summary>
public partial class MusicChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public MusicChecks(Game game, World world, Vehicle car)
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
            GD.Print("MUSIC_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("music-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"music-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The glade, its bandmaster and the chick ----
        var glade = world.MusicGlade;
        var site = world.MusicPlace;
        var bandmaster = world.Bandmaster;
        Check(glade != null && site != null && bandmaster != null, "the valley has the music glade");
        Check(world.ActorId(bandmaster!) == World.BandmasterId, $"the blackbird has the ID {World.BandmasterId}");
        Check(bandmaster!.Role is MusicRole, "the blackbird has the bandmaster's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the glade opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == bandmaster || !world.InMusicZone(actor.Position)),
            "no other character stands in the glade"
        );
        int trees = 0;
        for (float x = -MusicPlans.FenceAcross + 2; x < MusicPlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < MusicPlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the glade or before its gate");
        var road = Enumerable.Range(0, (int)(MusicPlans.RoadLength / 2)).Select(i => MusicPlans.RoadAt(i * 2f));
        var bars = Enumerable.Range(0, MusicPlans.Bars).Select(bar => MusicPlans.OnBar(bar).Point);
        var free = MusicPlans
            .AllSpots()
            .Where(spot => spot.Kind != MusicSpotKind.Bush)
            .Select(MusicPlans.PadOf)
            .Concat(road)
            .Concat(bars)
            .Append(MusicPlans.Start)
            .ToArray();
        var blocking = glade!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Where(body => body.Name != "StairsDeck")
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => free.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a pad, the stairs or the road ({blocking.Count})");
        for (int i = 0; i < MusicPlans.BushPads.Length; i++)
        for (int j = i + 1; j < MusicPlans.BushPads.Length; j++)
            Check(
                MusicPlans.BushPads[i].DistanceTo(MusicPlans.BushPads[j]) > 2 * MusicPlans.PadRadius,
                $"the bushes {i} and {j} are apart"
            );
        var chick = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.WoodpeckerChick);
        Check(chick != null && !chick.IsOwned && chick.Collector == bandmaster, "the chick Ťukálek waits by Bedřich");
        Check(game.MusicStamps.All(stamp => !stamp), "the card has no note yet");
        Check(!glade.FlagShown && game.RoadSongNow == MusicPlans.FirstRoadSong, "no flag yet, and the road sings Kubo");

        // ---- How the checks drive ----
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(glade.WorldAt(p, .15f), site.Heading(direction));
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
            var lesson = game.MusicLessonNow;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
                // The lesson put the car back, or ended: the drive stops there.
                if (game.MusicLessonNow != lesson || Here().DistanceTo(from + direction * t) > 1)
                    return;
            }
        }
        void StopAt(Vector2 point)
        {
            Pose(point - MusicPlans.StartDirection * 7, MusicPlans.StartDirection);
            game._Process(Step);
            Go(point);
            Stand(1.5f);
        }
        void Visit(MusicSpot spot) => StopAt(MusicPlans.PadOf(spot));
        // Up or down the stairs from where the car is to a bar, and a stop on it.
        void StopOnBar(int bar)
        {
            var at = MusicPlans.OnBar(bar).Point;
            if (Mathf.Abs(Here().X) > 1 || MusicPlans.BarAt(Here()) == null && Here().Y > MusicPlans.BarsEnd)
            {
                Pose(MusicPlans.LowPad, MusicPlans.StartDirection);
                game._Process(Step);
            }
            Go(at);
            Stand(1.5f);
        }
        void Lap(float speed)
        {
            var lesson = game.MusicLessonNow;
            var task = lesson?.Task;
            float s = 8;
            for (int i = 0; i < 400 && game.MusicLessonNow == lesson && lesson!.Task == task; i++)
            {
                s += speed * Step;
                Pose(MusicPlans.RoadAt(s), MusicPlans.RoadWay(s));
                game._Process(Step);
            }
        }
        // The woodpecker drums after the words of Bedřich; the taps count once he is done.
        void Listen()
        {
            for (int i = 0; i < 900 && game.MusicLessonNow is { Listening: false }; i++)
                game._Process(Step);
            Check(game.MusicLessonNow is not { Listening: false }, "the stump listens after the bar was played");
            Stand(.5f);
        }
        void Tap(int[] rhythm)
        {
            Listen();
            foreach (int beat in rhythm)
            {
                game.Interact();
                game._Process(beat * MusicTheory.Eighth);
            }
            Stand(1);
        }
        MusicLesson Now() => game.MusicLessonNow!;
        void AtBandmaster()
        {
            Pose(MusicPlans.BandmasterSpot + new Vector2(2.5f, 0), MusicPlans.StartDirection);
            game._Process(.1f);
        }
        void Open()
        {
            AtBandmaster();
            game.OpenBandmaster(bandmaster);
            Check(game.State == GameState.MusicStatus && Has("MusicLessons"), "Bedřich shows the card of music");
        }
        MusicLesson Begin(int lesson)
        {
            Open();
            Check(Has($"MusicStart{lesson}"), $"lesson {lesson + 1} can begin");
            game.BeginMusicLesson(lesson);
            var begun = game.MusicLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(game.Trailer.Attached, "with the trailer hitched");
            return begun!;
        }
        void Stamped(int lesson, string what)
        {
            Check(game.MusicLessonNow == null, $"{what}: the lesson is over");
            Check(game.MusicStamps[lesson], $"{what} gives the note {lesson + 1}");
            Check(glade.Stamps == lesson + 1, $"the glade shows {lesson + 1} notes");
        }
        void Solve(MusicTask task)
        {
            var lesson = Now();
            switch (task.Kind)
            {
                case MusicTaskKind.FindLow:
                    StopOnBar(0);
                    break;
                case MusicTaskKind.FindHigh:
                    StopOnBar(MusicPlans.Bars - 1);
                    break;
                case MusicTaskKind.HighOrLow:
                    StopAt(MusicPlans.HighTone(task.Tone) == true ? MusicPlans.HighPad : MusicPlans.LowPad);
                    break;
                case MusicTaskKind.Animal:
                    if (lesson.Cargo == null)
                        Visit(new MusicSpot(MusicSpotKind.Animals));
                    StopAt(MusicPlans.IsHigh(task.Animal) ? MusicPlans.HighPad : MusicPlans.LowPad);
                    break;
                case MusicTaskKind.Way when task.Way == ToneWay.Same:
                    Stand(MusicPlans.StayHold + MusicTheory.TuneLength(3) + 1.5f);
                    break;
                case MusicTaskKind.Way:
                    StopAt(task.Way == ToneWay.Up ? MusicPlans.HighPad : MusicPlans.LowPad);
                    break;
                case MusicTaskKind.SameTone:
                    StopOnBar(task.Tone);
                    break;
                case MusicTaskKind.LoudOrQuiet:
                    Visit(new MusicSpot(task.Loud ? MusicSpotKind.Drum : MusicSpotKind.Nest));
                    break;
                case MusicTaskKind.MusicBox:
                    if (!lesson.BoxFound)
                        Visit(new MusicSpot(MusicSpotKind.Bush, task.Bush));
                    Visit(new MusicSpot(MusicSpotKind.Nest));
                    break;
                case MusicTaskKind.Listen:
                    Lap(6);
                    break;
                case MusicTaskKind.Slow:
                    Lap(3);
                    break;
                case MusicTaskKind.Fast:
                    Lap(11);
                    break;
                case MusicTaskKind.Steady:
                    Lap(MusicPlans.MiddleSpeed);
                    break;
                case MusicTaskKind.FastOrSlow:
                    Visit(new MusicSpot(task.Quick ? MusicSpotKind.Hare : MusicSpotKind.Tortoise));
                    break;
                case MusicTaskKind.Echo:
                    if (!MusicPlans.OnPad(MusicPlans.StumpPad, Here()))
                        StopAt(MusicPlans.StumpPad);
                    Tap(task.Rhythm);
                    break;
                case MusicTaskKind.Card:
                    Visit(new MusicSpot(MusicSpotKind.Card, task.Card));
                    break;
                case MusicTaskKind.Fetch:
                    if (lesson.Cargo is not { Kind: MusicCargo.Instrument } held || held.Instrument != task.Instrument)
                        Visit(new MusicSpot(MusicSpotKind.Shed, (int)task.Instrument));
                    Visit(new MusicSpot(MusicSpotKind.Stage, (int)task.Instrument));
                    break;
                case MusicTaskKind.Lowest:
                    Visit(new MusicSpot(MusicSpotKind.Stage, (int)MusicPlans.Deepest));
                    break;
                case MusicTaskKind.Highest:
                    Visit(new MusicSpot(MusicSpotKind.Stage, (int)MusicPlans.Highest));
                    break;
                case MusicTaskKind.Melody:
                    for (int i = lesson.Progress; i < task.Tones.Length && lesson.Task == task; i++)
                    {
                        // A tone that comes twice is played again with the talk key.
                        if (MusicPlans.BarAt(Here()) == task.Tones[i] && i > 0)
                        {
                            game.Interact();
                            Stand(Step);
                        }
                        else
                            StopOnBar(task.Tones[i]);
                    }
                    break;
                default:
                    Pose(MusicPlans.LowPad, MusicPlans.StartDirection);
                    game._Process(Step);
                    Go(MusicPlans.OnBar(MusicPlans.Bars - 1).Point);
                    Stand(1);
                    break;
            }
        }
        void Through(MusicLesson lesson)
        {
            for (int guard = 0; guard < 60 && game.MusicLessonNow == lesson && lesson.Task is { } task; guard++)
                Solve(task);
            Check(game.MusicLessonNow == null, $"every task of the lesson {lesson.Kind} is done");
        }

        // ---- 1. High and low ----
        var high = Begin(0);
        Stand(Step);
        Check(
            game.MusicHudShown && game.MusicHudWanted == MusicPictureKind.HighLow,
            "the corner panel shows the bird and the bear"
        );
        Check(glade.GlowingBars.SequenceEqual(new[] { 0 }), "the deepest bar glows gold");
        StopOnBar(MusicPlans.MiddleBar);
        Check(high.Index == 0, "a bar in the middle is not the deepest");
        Through(high);
        Stamped(0, "high and low");

        // ---- 2. Up and down ----
        var steps = Begin(1);
        Check(Here().DistanceTo(MusicPlans.OnBar(MusicPlans.MiddleBar).Point) < 1, "the car waits on the middle bar");
        Through(steps);
        Stamped(1, "up and down");

        // ---- 3. Loud and quiet ----
        var loud = Begin(2);
        {
            var first = loud.Task!;
            Visit(new MusicSpot(first.Loud ? MusicSpotKind.Nest : MusicSpotKind.Drum));
            Check(loud.Mistakes == 1 && loud.Index == 0, "the quiet drum taken for the loud one is a mistake");
        }
        Through(loud);
        Stamped(2, "loud and quiet");
        Check(glade.ChicksAsleep, "the chicks fall asleep to the music box");

        // ---- 4. Fast and slow ----
        var tempo = Begin(3);
        Check(MusicPlans.OnRoad(Here()), "the car waits on the singing road");
        Through(tempo);
        Stamped(3, "fast and slow");

        // ---- 5. Tap tap ----
        var rhythm = Begin(4);
        {
            var first = rhythm.Task!;
            Stand(Step);
            Check(first.Kind == MusicTaskKind.Echo && rhythm.WantsTaps, "the stump waits for the taps");
            Listen();
            game.Interact();
            Stand(MusicPlans.TapWait + .5f);
            Check(
                rhythm.Mistakes == 1 && rhythm.Index == 0,
                $"a rhythm tapped short is a mistake ({rhythm.Mistakes}, task {rhythm.Index}, {rhythm.Taps} taps, {game.State})"
            );
        }
        Through(rhythm);
        Stamped(4, "tap tap");

        // ---- 6. Who plays it ----
        var band = Begin(5);
        Check(MusicPlans.Instruments.All(i => !band.Holds(i)), "the musicians wait for their instruments");
        {
            var first = band.Task!;
            var other = MusicPlans.Instruments.First(i => i != first.Instrument);
            Visit(new MusicSpot(MusicSpotKind.Shed, (int)other));
            Check(
                band.Cargo is { Kind: MusicCargo.Instrument } carried && carried.Instrument == other,
                "the shed loads"
            );
            Check(game.Trailer.Cargo != null, "the trailer carries the instrument");
            Visit(new MusicSpot(MusicSpotKind.Stage, (int)first.Instrument));
            Check(band.Mistakes == 1 && band.Cargo != null, "the wrong instrument stays on the trailer");
        }
        Through(band);
        Stamped(5, "who plays it");

        // ---- 7. The echo of a tune ----
        Through(Begin(6));
        Stamped(6, "the echo of a tune");

        // ---- 8. The great concert ----
        Through(Begin(7));
        Stamped(7, "the great concert");
        Check(game.MusicStamps.All(stamp => stamp) && glade.FlagShown, "the full card raises the flag");
        Check(chick!.IsOwned, "the full card brings the chick Ťukálek");
        RoundTrip("a full card");

        // ---- The song of the road ----
        Open();
        Check(Has($"MusicSong{MusicSong.Star}"), "a full card offers the songs of the road");
        game.SetRoadSong((int)MusicSong.Star);
        Check(game.RoadSongNow == MusicSong.Star, "the road sings the star");
        game.CloseMusicPanel();
        RoundTrip("another song of the road");
        Check(game.RoadSongNow == MusicSong.Star, "the song of the road is saved");

        // ---- A lesson left ----
        Begin(0);
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.MusicLessonNow == null, "a car that drives away from the glade ends the lesson");
        Check(game.MusicHudNote == MusicTexts.Abandoned, "and the corner panel says so");
        Check(game.Trailer.Cargo == null, "and the trailer carries nothing of the glade");

        // ---- Saves ----
        Rejected(data => data.Music = null!, "no section of the music glade");
        Rejected(data => data.Music.Stamps = new bool[7], "notes of seven lessons");
        Rejected(data => data.Music.RoadSong = 99, "a song that does not exist");
        Rejected(
            data =>
            {
                data.Music.Stamps = new[] { true, true, false, false, false, false, false, false };
                data.Music.Earned = new bool[MusicPlans.Lessons];
                data.Music.RoadSong = (int)MusicSong.Joy;
            },
            "a song of the road without a full card"
        );
        Rejected(
            data =>
            {
                data.State = GameState.MusicStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card of music at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.BandmasterId;
            },
            "the captain's panel at the blackbird"
        );
        // A save from before the music glade: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Music");
            string file = DiagnosticArtifacts.PathFor("music-checks/before-the-music.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Music.Stamps.Length: MusicPlans.Lessons }
                    && read.Music.Stamps.All(stamp => !stamp)
                    && read.Music.RoadSong == (int)MusicPlans.FirstRoadSong,
                "a save from before the music glade loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.MusicStamps.All(stamp => !stamp)
                    && !glade.FlagShown
                    && game.RoadSongNow == MusicPlans.FirstRoadSong,
                "and the card is empty, with no flag and the first song"
            );
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point of the glade's frame. The trees planned where the glade now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the glade is built.
    /// </summary>
    private bool Trunk(MusicSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
