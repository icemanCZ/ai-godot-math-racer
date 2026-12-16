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
/// The St. Bernard's rescue station (<c>docs/RESCUE_PLAN.md</c>): the station stands beside a road with its yard clear of
/// trees and of other characters, eight places by the roads have their hydrants and every wonder its point by the road;
/// the card opens its lessons one after another and each is driven as a child would drive it: the three garages, the
/// phone with its busy tone and its lit keys and a stop at a wrong door, the fire put out with the tank filled at the
/// station and, once it is empty, at the hydrant by the road, the little animal carried to the infirmary (a rough drive
/// makes it cry out and pays less), the lost young one found by its cry and taken home, the places told by the wonders,
/// and the big alarm, which gives its stamp only with at most two mistakes; seven stamps bring the puppy, the flag and
/// the beacon; the phone put down and a car that drives away end a lesson; a save from before the station loads with an
/// empty card; the damaged saves are turned down.
/// </summary>
public partial class RescueChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public RescueChecks(Game game, World world, Vehicle car)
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
            GD.Print("RESCUE_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("rescue-checks/progress.json");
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
            string file = DiagnosticArtifacts.PathFor($"rescue-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The station, its St. Bernard, the places and the wonders ----
        var station = world.RescueStation;
        var scenes = world.RescueScenes;
        var site = world.RescuePlace;
        var dog = world.Rescuer;
        Check(station != null && scenes != null && site != null && dog != null, "the valley has the rescue station");
        Check(world.ActorId(dog!) == World.RescuerId, $"the St. Bernard has the ID {World.RescuerId}");
        Check(dog!.Role is RescuerRole, "the St. Bernard has the rescuer's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the station opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == dog || !world.InRescueZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        for (float x = -RescuePlans.FenceAcross + 2; x < RescuePlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < RescuePlans.BuildingFront; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the yard or before its gate");
        // Nothing solid stands where the car drives: the gate, the way to the garages and the pads.
        var pads = new[]
        {
            RescuePlans.Start,
            new Vector2(0, RescuePlans.FenceNear),
            RescuePlans.GaragePad(RescueService.Fire),
            RescuePlans.GaragePad(RescueService.Ambulance),
            RescuePlans.GaragePad(RescueService.Police),
            RescuePlans.HydrantPad,
            RescuePlans.InfirmaryPad,
        };
        var blocking = station!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => pads.Any(pad => p.DistanceTo(pad) < 2.5f))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on the gate or on a pad ({blocking.Count})");
        Check(site.Spots.Length == RescuePlans.Spots, "eight places wait by the roads");
        for (int i = 0; i < RescuePlans.Spots; i++)
        {
            Check(world.OutlandRoutes.Distance(site.Spots[i]) < RescuePlans.SpotVerge + 3, $"place {i} lies by a road");
            Check(
                site.Hydrants[i].DistanceTo(site.Spots[i]) < RescuePlans.HydrantAlong + 4,
                $"place {i} has its hydrant near"
            );
            Check(site.Spots[i].DistanceTo(site.Middle) > 60, $"place {i} lies away from the station");
        }
        Check(world.Landmarks.Count >= RescuePlans.Landmarks, "the valley has its eight wonders");
        for (int i = 0; i < RescuePlans.Landmarks; i++)
            Check(
                world.RescueLandmarkPoint(i) is { } p
                    && p.DistanceTo(world.Landmarks[i].Road) < RescuePlans.LandmarkVerge + 1,
                $"wonder {i} has a point by its road"
            );
        var puppy = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Dalmatian);
        Check(puppy != null && !puppy.IsOwned && puppy.Collector == dog, "the puppy waits by the St. Bernard");
        Check(game.RescueStamps.All(stamp => !stamp), "the card has no stamp yet");

        // ---- How the checks drive ----
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(station.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Drives in a line to a point of the yard; a turn is made standing, as a careful driver turns slowly.
        void Go(Vector2 to, float speed = 5)
        {
            var from = site.ToLocal(car.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            Pose(from, direction);
            Stand(.5f);
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
            }
        }
        // The car is put somewhere of the valley, standing: the lesson takes it for a jump, not a drive.
        void Jump(Vector2 flat)
        {
            car.SetPose(world.Ground.At(flat.X, flat.Y, .15f), car.Heading);
            Stand(1);
        }
        void Near(Vector2 flat) => Jump(flat + new Vector2(3, 0));
        void AtDog()
        {
            var p = site.Talk + site.Across * 3;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        void Open()
        {
            AtDog();
            game.OpenRescuer(dog);
            Check(game.State == GameState.RescueStatus && Has("RescueCard"), "the St. Bernard shows the card");
        }
        RescueLesson Begin(int lesson)
        {
            Open();
            Check(Has($"RescueStart{lesson}"), $"lesson {lesson + 1} has its green check mark");
            game.BeginRescueLesson(lesson);
            var begun = game.RescueLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(site.ToLocal(car.Position).DistanceTo(RescuePlans.Start) < 1, "the car waits by the gate");
            return begun!;
        }
        // The number of the call is dialled and called.
        void Dial(string number)
        {
            Check(game.State == GameState.RescueStatus && Has("RescuePhone"), "the phone is open");
            foreach (char digit in number)
                game.RescueKey(digit - '0');
            Check(game.RescueDialled == number, $"{number} is on the display");
            game.RescueDial();
        }
        void DialCall(RescueLesson lesson)
        {
            var call = lesson.Call!.Value;
            Dial(call.Only112 ? RescuePlans.Everyone : RescuePlans.NumberOf(call.Service));
            Check(game.State == GameState.Exploring && lesson.Phase == RescuePhase.Garage, "the right number answers");
            game._Process(.1f);
        }
        // Out of the garage of a service: back by the gate and in to its pad.
        void Garage(RescueService service)
        {
            Go(RescuePlans.Start);
            Go(RescuePlans.GaragePad(service));
            Stand(1.5f);
        }
        // The call under way is helped and the car is back in the yard, where the phone answers the next one.
        void Help(RescueLesson lesson)
        {
            var call = lesson.Call!.Value;
            var at = lesson.Points!.Value;
            switch (call.Service)
            {
                case RescueService.Fire:
                    Go(RescuePlans.HydrantPad);
                    Stand(3.5f);
                    while (game.RescueLessonNow == lesson && lesson.Phase is RescuePhase.Out or RescuePhase.Water)
                    {
                        if (lesson.Phase == RescuePhase.Water)
                        {
                            Near(at.Hydrant!.Value);
                            Stand(3.5f);
                        }
                        Near(at.Scene);
                        Stand(4);
                    }
                    break;
                case RescueService.Ambulance:
                    Near(at.Scene);
                    Stand(1);
                    Jump(OnFlat(site.Local(RescuePlans.Start)));
                    Go(RescuePlans.InfirmaryPad);
                    Stand(1.5f);
                    break;
                default:
                    Near(at.Scene);
                    Stand(1);
                    Near(at.Home!.Value);
                    Stand(1);
                    break;
            }
            if (game.RescueLessonNow != lesson)
                return;
            Jump(OnFlat(site.Local(RescuePlans.Start)));
            Stand(3);
        }
        void Serve(RescueLesson lesson)
        {
            while (game.RescueLessonNow == lesson)
            {
                DialCall(lesson);
                Garage(lesson.Call!.Value.Service);
                Help(lesson);
            }
        }

        // ---- The card ----
        AtDog();
        Check(dog.Guided, "the St. Bernard shows his mark");
        Open();
        Check(Has("RescueStart0") && !Has("RescueStart1"), "only the first lesson is open");
        Check(!Has("RescueBeacon"), "the beacon waits for a full card");
        RoundTrip("an empty card");

        // ---- 1. The three garages ----
        var lesson = Begin(0);
        Check(game.State == GameState.Exploring, "the lesson of the garages is driven at once");
        Check(!dog.Guided, "the St. Bernard shows no mark while a lesson is under way");
        int coins = game.Coins;
        int sirens = station.Sirens;
        Go(RescuePlans.GaragePad(RescueService.Ambulance));
        Stand(1.5f);
        Check(lesson.Seen == 1 << (int)RescueService.Ambulance, "a stop before a door shows its garage");
        Check(
            station.Sounded != null && scenes.Sounded != null && game.Livery.Sounded != null,
            "the sounds of the station, the scenes and the car are said by the game's voice"
        );
        Check(
            Enum.GetValues<RescueSound>().Select(RescueTexts.Sound).Distinct().Count()
                == Enum.GetValues<RescueSound>().Length,
            "every sound of the station is said in words of its own"
        );
        Check(
            station.DoorOpen(RescueService.Ambulance) && station.Sirens == sirens + 1,
            "its door rolls up with a siren"
        );
        Stand(2);
        Check(lesson.Done == 1, "a garage seen counts once");
        Garage(RescueService.Fire);
        Garage(RescueService.Police);
        Check(game.RescueLessonNow == null && game.RescueStamps[0], "three garages seen give the first stamp");
        Check(
            game.Coins == coins + 3 * RescuePlans.DialCoins + RescuePlans.StampCoins,
            "each garage and the stamp pay their coins"
        );
        Check(station.Stamps == 1, "the station knows one stamp");

        // ---- 2. I call for help ----
        lesson = Begin(1);
        Check(game.State == GameState.RescueStatus && Has("RescuePhone"), "the phone rings at once and is answered");
        Check(lesson.LitKeys, "the keys of the first number are lit");
        var first = lesson.Call!.Value;
        var other = (RescueService)(((int)first.Service + 1) % 3);
        int busies = station.Busies;
        coins = game.Coins;
        Dial(RescuePlans.NumberOf(other));
        Check(station.Busies == busies + 1 && lesson.Mistakes == 1, "another service's number is busy");
        Check(game.State == GameState.RescueStatus && lesson.Phase == RescuePhase.Dial, "and the phone stays open");
        game.RescueKey(9);
        game.RescueClear();
        Check(game.RescueDialled == "" && game.State == GameState.RescueStatus, "the red handset wipes the digits");
        DialCall(lesson);
        Check(game.Coins == coins, "a number dialled after a busy one pays no coins");
        Check(station.GlowPad == (RescuePad)first.Service, "the door of the service glows gold");
        int knocks = station.Knocks;
        Garage(other);
        Check(station.Knocks == knocks + 1 && !station.DoorOpen(other), "a stop at another door knocks on it");
        Garage(first.Service);
        Check(station.DoorOpen(first.Service), "the door of the service rolls up");
        Check(lesson.Index == 1 && lesson.Phase == RescuePhase.Dial, "and the next call comes");
        Stand(3);
        Check(game.State == GameState.RescueStatus, "the phone rings again and is answered");
        while (game.RescueLessonNow == lesson)
        {
            if (lesson.Call is { Only112: true } alone)
            {
                Dial(RescuePlans.NumberOf(alone.Service));
                Check(lesson.Phase == RescuePhase.Dial, "a call for anyone wants the number that helps always");
                Dial(RescuePlans.Everyone);
                Check(station.TowerLit, "112 lights the tower of the station");
                Garage(alone.Service);
                Stand(3);
                continue;
            }
            DialCall(lesson);
            Garage(lesson.Call!.Value.Service);
            Stand(3);
        }
        Check(game.RescueStamps[1], "five calls give the second stamp");
        RoundTrip("two stamps");

        // ---- The phone put down ----
        lesson = Begin(2);
        game.RescueClear();
        Check(game.RescueLessonNow == null && game.State == GameState.Exploring, "the red handset puts the phone down");
        Stand(.5f);
        Check(game.RescueHudNote == RescueTexts.HungUp, "and the lesson ends");

        // ---- A save in the middle of a lesson ----
        lesson = Begin(2);
        DialCall(lesson);
        Garage(RescueService.Fire);
        RoundTrip("a fire under way");
        Check(
            game.RescueLessonNow == null
                && !game.Livery.Shown
                && game.Trailer.Cargo == null
                && world.RescueScenes!.FireAt == null,
            "a lesson under way is not saved: after a load it is over and its fire and tank are gone"
        );
        Check(game.RescueStamps[1] && !game.RescueStamps[2], "and the card is as it was");

        // ---- 3. Fire! ----
        lesson = Begin(2);
        DialCall(lesson);
        Garage(RescueService.Fire);
        Check(game.Livery is { Shown: true, Service: RescueService.Fire }, "the car is a fire engine");
        Check(game.Trailer.Cargo != null, "with the tank on its trailer");
        Check(scenes!.FireAt != null, "a haystack burns by a road");
        Check(lesson.Phase == RescuePhase.Water && station.GlowPad == RescuePad.Hydrant, "the hydrant glows gold");
        Check(game.RescueHudWanted == RescuePictureKind.Tank, "the corner panel shows the tank");
        Go(RescuePlans.HydrantPad);
        Stand(3.5f);
        Check(lesson.Phase == RescuePhase.Out && Mathf.IsEqualApprox(lesson.Water, 1), "the tank fills at the hydrant");
        var scene = lesson.Points!.Value.Scene;
        Stand(.5f);
        Check(
            game.RescueArrowsTo is { } arrows && OnFlat(arrows).DistanceTo(scene) < 1,
            "the golden arrows lead to the fire"
        );
        coins = game.Coins;
        Near(scene);
        Stand(1);
        Check(scenes.Spraying, "standing by the fire, the hose sprays");
        Stand(4);
        Check(lesson.Done == 1 && lesson.Phase == RescuePhase.Back, "one tank puts the first fire out");
        Check(game.Coins == coins + RescuePlans.HelpCoins, "and pays its coins");
        Jump(OnFlat(site.Local(RescuePlans.Start)));
        Check(!game.Livery.Shown && scenes.FireAt == null, "back at the station the car is a car again");
        Stand(3);
        DialCall(lesson);
        Garage(RescueService.Fire);
        Go(RescuePlans.HydrantPad);
        Stand(3.5f);
        var second = lesson.Points!.Value;
        Near(second.Scene);
        Stand(4);
        Check(lesson.Phase == RescuePhase.Water && lesson.WaterFromRoad, "the big fire empties the tank");
        Stand(.5f);
        Check(
            game.RescueArrowsTo is { } toHydrant && OnFlat(toHydrant).DistanceTo(second.Hydrant!.Value) < 1,
            "and the arrows lead to the hydrant by the road"
        );
        Near(second.Hydrant!.Value);
        Stand(3.5f);
        Check(lesson.Phase == RescuePhase.Out, "the tank fills at the hydrant by the road");
        Near(second.Scene);
        Stand(4);
        Check(game.RescueLessonNow == null && game.RescueStamps[2], "two fires put out give the third stamp");
        Check(!game.Livery.Shown && game.Trailer.Cargo == null, "and the tank comes off");

        // ---- 4. Someone is hurt ----
        lesson = Begin(3);
        DialCall(lesson);
        Garage(RescueService.Ambulance);
        Check(scenes.PatientShown, "a little animal waits by a road");
        var hurt = lesson.Points!.Value.Scene;
        Near(hurt);
        Stand(1);
        Check(lesson.Phase == RescuePhase.Carry && !scenes.PatientShown, "it goes onto the stretcher");
        Check(game.Trailer.Cargo != null, "on the trailer");
        int ouches = scenes.Ouches;
        // A rough drive: fast, and a hard stop.
        var road = hurt + new Vector2(3, 0);
        for (int i = 1; i <= 8; i++)
        {
            var p = road + new Vector2(0, i * 14 * Step);
            car.SetPose(world.Ground.At(p.X, p.Y, .15f), car.Heading);
            game._Process(Step);
        }
        Stand(1);
        Check(lesson.Ouches >= 1 && scenes.Ouches > ouches, "a hard stop makes it cry out");
        coins = game.Coins;
        Jump(OnFlat(site.Local(RescuePlans.Start)));
        Check(lesson.Ouches == 1, "a jump of the game is no rough drive");
        Check(station.GlowPad == RescuePad.Infirmary, "the infirmary glows gold");
        Go(RescuePlans.InfirmaryPad);
        Stand(1.5f);
        Check(lesson.Done == 1, "the infirmary bandages it");
        Check(game.Coins == coins + RescuePlans.PatientCoins(1), "a rough drive pays less");
        Stand(3);
        DialCall(lesson);
        Garage(RescueService.Ambulance);
        coins = game.Coins;
        Help(lesson);
        Check(game.Coins >= coins + RescuePlans.HelpCoins, "a careful drive pays all its coins");
        Check(game.RescueStamps[3], "two little animals bandaged give the fourth stamp");

        // ---- 5. The lost young one ----
        lesson = Begin(4);
        DialCall(lesson);
        Garage(RescueService.Police);
        Check(scenes.LostShown && scenes.MotherShown, "a young one is lost and its mother waits at home");
        var lost = lesson.Points!.Value;
        Jump(lost.Scene + new Vector2(150, 0));
        float far = scenes.CryVolume;
        Jump(lost.Scene + new Vector2(10, 0));
        float near = scenes.CryVolume;
        Check(
            far > 0 && near >= 4 * far,
            $"its cry is four times louder nearer ({far:0.00} at 150 m, {near:0.00} at 10 m)"
        );
        Check(!lesson.ArrowsShown, "no arrow shows while it can be found by its cry");
        Check(game.RescueHudWanted == RescuePictureKind.Ear, "the corner panel shows the ear");
        Near(lost.Scene);
        Stand(1);
        Check(lesson.Phase == RescuePhase.Carry && game.Trailer.Cargo != null, "it is found and sits in the cage");
        Check(game.RescueHudWanted == RescuePictureKind.Landmark, "the corner panel shows the wonder of its home");
        Near(lost.Home!.Value);
        Stand(1);
        Check(lesson.Done == 1, "it is home with its mother");
        Jump(OnFlat(site.Local(RescuePlans.Start)));
        Stand(3);
        Serve(lesson);
        Check(game.RescueStamps[4], "three young ones home give the fifth stamp");

        // ---- 6. Where are you ----
        lesson = Begin(5);
        Check(lesson.Calls.All(call => call.AtLandmark), "the places are told by the wonders");
        while (game.RescueLessonNow == lesson)
        {
            DialCall(lesson);
            Garage(lesson.Call!.Value.Service);
            if (lesson.Call is { Service: RescueService.Ambulance } told)
            {
                Check(!lesson.ArrowsShown, "the place is first looked for without arrows");
                Check(
                    game.RescueHudWanted == RescuePictureKind.Situation,
                    "the corner panel shows what happened by the wonder"
                );
                Check(
                    lesson.Points!.Value.Scene.DistanceTo(OnFlat(world.Landmarks[told.Place].Road)) < 12,
                    "by the road of the wonder"
                );
                Stand(RescuePlans.ArrowsAfter);
                Check(lesson.ArrowsShown, "after a minute the golden arrows show the way");
            }
            Help(lesson);
        }
        Check(game.RescueStamps[5], "two places found give the sixth stamp");

        // ---- 7. The big alarm ----
        lesson = Begin(6);
        Check(!lesson.LitKeys, "no key is lit in the big alarm");
        var wanted = lesson.Call!.Value.Service;
        var wrong = (RescueService)(((int)wanted + 1) % 3);
        for (int i = 0; i < RescuePlans.BigAlarmMistakes + 1; i++)
            Dial(RescuePlans.NumberOf(wrong));
        DialCall(lesson);
        Check(station.GlowPad == null, "no door glows in the big alarm");
        Garage(wanted);
        Help(lesson);
        Serve(lesson);
        Check(!game.RescueStamps[6], "three mistakes give the big alarm no stamp");
        Check(!puppy!.IsOwned, "and the puppy still waits");
        lesson = Begin(6);
        coins = game.Coins;
        wanted = lesson.Call!.Value.Service;
        wrong = (RescueService)(((int)wanted + 2) % 3);
        for (int i = 0; i < RescuePlans.BigAlarmMistakes; i++)
            Dial(RescuePlans.NumberOf(wrong));
        Serve(lesson);
        Check(lesson.Mistakes == RescuePlans.BigAlarmMistakes, "the big alarm is driven again with two mistakes");
        Check(game.RescueStamps.All(stamp => stamp), "the big alarm with at most two mistakes fills the card");
        Check(game.Coins >= coins + RescuePlans.BigAlarmCoins, "the big alarm pays its coins");
        Check(puppy.IsOwned && station.FlagShown, "the full card brings the puppy and the flag");

        // ---- The beacon ----
        Open();
        Check(Has("RescueBeacon"), "a full card offers the beacon");
        game.ToggleRescueBeacon();
        Check(game.RescueBeacon && game.Livery.Shown && game.Livery.Service == null, "the car wears the blue beacon");
        RoundTrip("a full card with the beacon");
        Check(game.Livery.Beacon, "the beacon stays on after a load");

        // ---- A lesson left ----
        coins = game.Coins;
        lesson = Begin(0);
        Go(RescuePlans.GaragePad(RescueService.Police));
        Stand(1.5f);
        Check(game.Coins == coins, "a garage seen again pays no coins");
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.RescueLessonNow == null, "a car that drives away from the station ends the lesson");
        Check(game.RescueHudNote == RescueTexts.Abandoned, "and the corner panel says so");
        Check(game.Livery.Shown, "the beacon of the full card stays on");

        // ---- Saves ----
        Rejected(data => data.Rescue = null!, "no section of the rescue station");
        Rejected(data => data.Rescue.Stamps = null!, "no stamps");
        Rejected(data => data.Rescue.Stamps = new bool[6], "stamps of six lessons");
        Rejected(
            data => data.Rescue.Stamps = new[] { true, false, true, false, false, false, false },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(
            data =>
            {
                data.Rescue.Stamps = new[] { true, true, true, false, false, false, false };
                data.Rescue.Beacon = true;
                data.Rescue.Earned = new bool[RescuePlans.Lessons];
            },
            "the beacon without a full card"
        );
        Rejected(
            data =>
            {
                data.State = GameState.RescueStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.RescuerId;
            },
            "the captain's panel at the St. Bernard"
        );
        // A save from before the station: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Rescue");
            string file = DiagnosticArtifacts.PathFor("rescue-checks/before-the-station.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Rescue.Stamps.Length: RescuePlans.Lessons, Rescue.Beacon: false }
                    && read.Rescue.Stamps.All(stamp => !stamp),
                "a save from before the station loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.RescueStamps.All(stamp => !stamp) && !station.FlagShown && !game.Livery.Shown,
                "and the card is empty and the car wears no beacon"
            );
        }
    }

    private static Vector2 OnFlat(Vector3 p) => new(p.X, p.Z);

    /// <summary>
    /// Whether a tree that is built stands at a point of the station's frame. The trees planned where the station now
    /// stands stay in the plan (so nothing else of the valley moves) but are left out when the station is built.
    /// </summary>
    private bool Trunk(RescueSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
