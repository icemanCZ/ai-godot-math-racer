using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The St. Bernard's rescue station (<c>docs/RESCUE_PLAN.md</c>), a task without a question: Bernardýn záchranář Barry's
/// panel (state <see cref="GameState.RescueStatus"/>) shows the little rescuer's card, a stamp for each of seven lessons,
/// and while a call waits it is the phone, with its keys, its green and red handsets and a picture of what happened. A
/// green check mark puts the car at the gate and begins a lesson (<see cref="RescueLesson"/>); here its events become the
/// St. Bernard's words, the busy tone, the doors of the garages, the sirens, the car as a rescue car, the tank, the
/// stretcher and the little cage on the trailer, the fire, the little animals and their cries, the golden arrows, the
/// stamps, the coins and the puppy Flíček. With a full card the car may wear the blue beacon. Only the card and the
/// beacon are saved (<c>SaveData.Rescue</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard rescueCard = new(RescuePlans.Lessons);
    private bool rescueBeacon;
    private RescueLesson? rescueLesson;
    private RecyclingTrip? rescueTrip;
    private RescueLivery? rescueLivery;

    /// <summary>Where the things of each call of the lesson are, in the world (the scene, its hydrant, the home).</summary>
    private Vector3[] rescueScenes = System.Array.Empty<Vector3>();
    private Vector3[] rescueFaces = System.Array.Empty<Vector3>();
    private Vector3?[] rescueHomes = System.Array.Empty<Vector3?>();

    /// <summary>How many lessons were begun since the game started, which draws each one's calls.</summary>
    private int rescueLessonsBegun;

    /// <summary>The digits dialled on the phone so far.</summary>
    private string rescueDialled = "";

    /// <summary>How long the phone rings in the yard before it is answered (s).</summary>
    private const float RescueRings = 2.5f;

    private string rescueFlash = "";
    private double rescueFlashTime;

    private bool RescueWanted =>
        world.RescueStation != null && world.Rescuer != null && world.RescueScenes != null && world.RescuePlace != null;

    private int RescueStampCount => rescueCard.Count;

    private bool RescueCardFull => rescueCard.Full;

    /// <summary>A lesson that goes out into the valley hitches the trailer: no other task may use it meanwhile.</summary>
    private bool RescueUsesTrailer => rescueLesson != null && RescuePlans.GoesOut(rescueLesson.Kind);

    /// <summary>The St. Bernard's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool RescueFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && !ShapesUseTrailer
        && !MarketUsesTrailer
        && !DanceUsesTrailer
        && !SeasonsUseTrailer
        && !MusicUseTrailer
        && !IceCreamUsesTrailer;

    /// <summary>The St. Bernard shows his mark while the card is not full and no lesson is under way.</summary>
    private bool RescuerAwaits => RescueWanted && rescueLesson == null && RescueFree && !RescueCardFull;

    /// <summary>The phone waits for a number: the panel of the St. Bernard is the phone.</summary>
    private bool RescuePhoneOpen => rescueLesson is { Phase: RescuePhase.Dial, Over: false };

    /// <summary>A lesson is open once the one before it has its stamp.</summary>
    private bool RescueLessonOpen(int lesson) => rescueCard.Open(lesson);

    /// <summary>The card, the beacon and the lesson under way, for the checks.</summary>
    internal bool[] RescueStamps => rescueCard.Stamps;

    internal bool RescueBeacon => rescueBeacon;

    internal RescueLesson? RescueLessonNow => rescueLesson;

    internal string RescueDialled => rescueDialled;

    /// <summary>Where the golden arrows lead, and whether they show, for the checks.</summary>
    internal Vector3? RescueArrowsTo => rescueTrip?.Target;

    internal RescueLivery Livery => rescueLivery ??= AttachLivery();

    private RescueLivery AttachLivery()
    {
        var livery = new RescueLivery(vehicle);
        vehicle.AddChild(livery);
        livery.SetBeacon(rescueBeacon);
        livery.Sounded = sound => SayRescueSound(sound);
        return livery;
    }

    /// <summary>The St. Bernard's panel: the card, or the phone while a call waits.</summary>
    internal void OpenRescuer(Character dog)
    {
        if (dog.Role is not RescuerRole || !RescueWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.RescueStatus, dog);
        ShowRescue();
        if (RescuePhoneOpen)
        {
            SpeakRescueCall("");
            return;
        }
        Speak(
            !RescueFree ? RescueTexts.Busy
                : rescueLesson != null ? RescueTexts.UnderWay
                : RescueStampCount == 0 ? dog.Greeting + "\n" + RescueTexts.Wanted
                : RescueCardFull ? RescueTexts.AllStamps
                : RescueTexts.Again,
            dog
        );
    }

    private void ShowRescue()
    {
        if (nearby is not { Role: RescuerRole } dog)
            return;
        if (RescuePhoneOpen && rescueLesson!.Call is { } call)
        {
            string lit = rescueLesson.LitKeys
                ? (call.Only112 ? RescuePlans.Everyone : RescuePlans.NumberOf(call.Service))
                : "";
            ui.RescuePhone(call, rescueDialled, lit);
            return;
        }
        ui.RescuePanel(
            dog,
            rescueCard.Stamps,
            Enumerable.Range(0, RescuePlans.Lessons).Select(RescueLessonOpen).ToArray(),
            RescueFree && rescueLesson == null,
            rescueCard.EverFull,
            rescueBeacon,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Dalmatian),
            CardResettable(LessonCard.Rescue)
        );
    }

    /// <summary>A green check mark of the card: the car goes to the gate, and the phone rings for a lesson of calls.</summary>
    internal void BeginRescueLesson(int lesson)
    {
        if (
            State != GameState.RescueStatus
            || nearby is not { Role: RescuerRole } dog
            || world.RescuePlace is not { } site
            || !RescueWanted
            || lesson < 0
            || lesson >= RescuePlans.Lessons
            || !RescueLessonOpen(lesson)
            || !RescueFree
            || rescueLesson != null
        )
            return;
        var kind = (RescueLessonKind)lesson;
        var calls = RescuePlans.Calls(kind, Settings.Seed * 7927 + 137 * ++rescueLessonsBegun + lesson);
        int count = calls.Length;
        rescueScenes = new Vector3[count];
        rescueFaces = new Vector3[count];
        rescueHomes = new Vector3?[count];
        var points = new RescueCallPoints[count];
        for (int i = 0; i < count; i++)
        {
            var call = calls[i];
            Vector3? hydrant = null;
            if (call.AtLandmark && world.RescueLandmarkPoint(call.Place) is { } wonder)
            {
                rescueScenes[i] = wonder;
                var road = world.Landmarks[call.Place].Road;
                rescueFaces[i] = (road - wonder) with { Y = 0 };
            }
            else
            {
                int spot = Mathf.Clamp(call.Place, 0, site.Spots.Length - 1);
                rescueScenes[i] = site.Spots[spot];
                rescueFaces[i] = site.Faces[spot];
                hydrant = site.Hydrants[spot];
            }
            if (call.Home >= 0)
                rescueHomes[i] = world.RescueLandmarkPoint(call.Home) ?? site.Local(RescuePlans.Start);
            points[i] = new RescueCallPoints(
                OnFlat(rescueScenes[i]),
                hydrant is { } h ? OnFlat(h) : null,
                rescueHomes[i] is { } home ? OnFlat(home) : null
            );
        }
        var begun = new RescueLesson(kind, calls, points);
        rescueLesson = begun;
        rescueDialled = "";
        rescueFlashTime = 0;
        dog.Celebrate();
        PutRescueCar(RescuePlans.Start, RescuePlans.StartDirection);
        if (RescuePlans.GoesOut(kind))
        {
            if (!trailer.Attached)
                trailer.Attach(true);
            trailer.SetLoad(null);
            trailer.SetCargo(null);
            rescueTrip = new RecyclingTrip(world, vehicle, site.Local(RescuePlans.Start)) { Name = "RescueTrip" };
            world.AddChild(rescueTrip);
        }
        UpdatePostGuides();
        if (kind == RescueLessonKind.Garages)
        {
            CloseInteraction();
            Speak(RescueTexts.Intro(lesson), dog);
            return;
        }
        // The phone rings at once: the panel turns into the phone, the lesson's words first.
        ShowRescue();
        SpeakRescueCall(RescueTexts.Intro(lesson));
    }

    private static Vector2 OnFlat(Vector3 p) => new(p.X, p.Z);

    /// <summary>The phone is answered: the caller says what happened, after <paramref name="before"/>.</summary>
    private void SpeakRescueCall(string before)
    {
        if (rescueLesson?.Call is not { } call)
            return;
        var words = new List<string>();
        if (before != "")
            words.Add(before);
        words.Add(RescueTexts.Situation(call));
        if (call.Only112)
            words.Add(RescueTexts.Only112);
        else if (rescueLesson.LitKeys)
            words.Add(RescueTexts.DialAsk);
        Speak(string.Join(" ", words), world.Rescuer);
    }

    /// <summary>A key of the phone: its digit said and the digit on the display.</summary>
    internal void RescueKey(int digit)
    {
        if (State != GameState.RescueStatus || !RescuePhoneOpen || digit < 0 || digit > 9)
            return;
        if (rescueDialled.Length >= RescuePlans.MaxDigits)
            rescueDialled = "";
        rescueDialled += digit.ToString();
        Speak(RescueTexts.Spoken(digit.ToString()), world.Rescuer);
        ShowRescue();
    }

    /// <summary>The red handset: the digits are wiped, or with none the phone is put down and the lesson ends.</summary>
    internal void RescueClear()
    {
        if (State != GameState.RescueStatus || !RescuePhoneOpen)
            return;
        if (rescueDialled != "")
        {
            rescueDialled = "";
            ShowRescue();
            return;
        }
        CloseInteraction();
    }

    /// <summary>The green handset: the number dialled is called; the right service answers, another is busy.</summary>
    internal void RescueDial()
    {
        if (State != GameState.RescueStatus || rescueLesson is not { } lesson || !RescuePhoneOpen)
            return;
        if (rescueDialled == "")
        {
            Speak(RescueTexts.DialAsk, world.Rescuer);
            return;
        }
        string dialled = rescueDialled;
        rescueDialled = "";
        var events = lesson.Dial(dialled).ToArray();
        if (events.Length == 0)
            return;
        var happened = events[0];
        var station = world.RescueStation!;
        if (happened.Kind == RescueEventKind.DialWrong)
        {
            station.Busy();
            ShowRescue();
            Speak(RescueTexts.DialWrong(dialled, happened.Service, lesson.Call?.Only112 == true), world.Rescuer);
            return;
        }
        bool stamped = rescueCard.WasEarned((int)lesson.Kind);
        int coins =
            !stamped && happened.FirstTry ? RescuePlans.DialCoins
            : happened.FirstTry ? RescuePlans.ReplayCoins
            : 0;
        if (coins > 0)
            AddCoins(coins);
        for (int i = 0; i < 3; i++)
            station.OpenDoor((RescueService)i, false);
        station.LightTower(dialled == RescuePlans.Everyone);
        bool glow = RescuePlans.GoldDoor(lesson.Kind);
        CloseInteraction();
        FlashRescue(RescueTexts.Coins(RescuePlans.NumberOf(happened.Service), coins));
        Speak(RescueTexts.DialRight(happened.Service, glow), world.Rescuer);
    }

    /// <summary>The beacon of a full card goes onto the car or comes off it.</summary>
    internal void ToggleRescueBeacon()
    {
        if (State != GameState.RescueStatus || !rescueCard.EverFull || rescueLesson != null)
            return;
        rescueBeacon = !rescueBeacon;
        Livery.SetBeacon(rescueBeacon);
        ShowRescue();
        Speak(rescueBeacon ? RescueTexts.BeaconOn : RescueTexts.BeaconOff, world.Rescuer);
        SaveProgress();
    }

    /// <summary>Puts the car at a point of the yard facing a way of it, and tells the lesson.</summary>
    private void PutRescueCar(Vector2 point, Vector2 direction)
    {
        if (world.RescueStation is not { } station)
            return;
        vehicle.SetPose(station.WorldAt(point, .15f), station.Site.Heading(direction));
        rescueLesson?.Teleported(OnFlat(vehicle.Position), vehicle.Heading);
    }

    /// <summary>
    /// The station moves on: the doors, the phone, the fire and the animals; while the car is driven, the lesson under way
    /// is told where it is and what it did is said and paid; the arrows, the glowing pads and the corner panel.
    /// </summary>
    private void TickRescue(double delta)
    {
        if (State is GameState.Title || world.RescueStation is not { } station || world.RescueScenes is not { } scenes)
            return;
        var site = station.Site;
        station.Sounded ??= sound => SayRescueSound(sound);
        scenes.Sounded ??= SayRescueSound;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        station.Tick(dt);
        scenes.Tick(dt);
        if (exploring && rescueFlashTime > 0)
            rescueFlashTime -= delta;
        if (rescueLesson != null && !RescueFree)
            EndRescueLesson(RescueUsesTrailer ? RescueTexts.Stopped : null);
        var local = site.ToLocal(vehicle.Position);
        if (exploring && dt > 0 && rescueLesson is { } lesson)
        {
            var events = lesson.Tick(local, OnFlat(vehicle.Position), vehicle.Heading, dt);
            if (events.Count > 0)
                HandleRescueEvents(lesson, events.ToArray());
        }
        ShowRescueStation(station, scenes, local, exploring);
        ShowRescueHud(exploring, delta);
    }

    /// <summary>The pads, the phone, the water, the fire and the cries as the lesson stands; the phone opens.</summary>
    private void ShowRescueStation(RescueStation station, RescueScenes scenes, Vector2 local, bool exploring)
    {
        var lesson = rescueLesson;
        station.Glow(lesson == null ? null : GlowOf(lesson));
        // The ring is set only when it changes, as setting it starts the ring anew.
        bool ringing = lesson is { Phase: RescuePhase.Dial, Over: false } && State != GameState.RescueStatus;
        if (station.Ringing != ringing)
            station.Ring(ringing);
        if (lesson == null)
            return;
        // The tank fills with a rush of water; the hose sprays at the fire.
        // The rush of water is set only when it changes, as stopping it each frame would start it anew.
        if (lesson.Spraying)
            scenes.Spray(vehicle.Position);
        else
        {
            if (scenes.Spraying)
                scenes.Spray(null);
            scenes.Water(lesson.Filling);
        }
        if (lesson.Call is { Service: RescueService.Fire } && lesson.Phase is RescuePhase.Water or RescuePhase.Out)
            scenes.SetFire(lesson.FireLeft);
        // The lost young one cries, louder as the car comes nearer.
        if (
            lesson.Phase == RescuePhase.Out
            && lesson.Call is { Service: RescueService.Police }
            && lesson.Index < rescueScenes.Length
        )
            scenes.Cry(RescuePlans.CryLoudness(vehicle.Position.DistanceTo(rescueScenes[lesson.Index])));
        // A call waits: once the car stands in the yard, the phone is answered.
        if (
            exploring
            && lesson.Phase == RescuePhase.Dial
            && !lesson.Over
            && RescuePlans.InYard(local, 0)
            && lesson.Speed < 3
            && lesson.PhaseTime >= RescueRings
            && world.Rescuer is { } dog
        )
        {
            EnterInteraction(GameState.RescueStatus, dog);
            ShowRescue();
            SpeakRescueCall("");
        }
    }

    /// <summary>
    /// A sound of the station said by the game's voice (<see cref="RescueSound"/>): the sirens high and quick or slow,
    /// the phone high, a shut door low. The ring, the water and the crying are left out while anyone speaks.
    /// </summary>
    private void SayRescueSound(RescueSound sound, float loudness = 1)
    {
        var (pitch, rate) = sound switch
        {
            RescueSound.FireSiren => (1.5f, .8f),
            RescueSound.AmbulanceSiren => (1.6f, 1.05f),
            RescueSound.PoliceSiren => (1.8f, 1f),
            RescueSound.Ring => (1.9f, 1.2f),
            RescueSound.Busy => (1.3f, .9f),
            RescueSound.Knock => (.7f, 1f),
            RescueSound.Water => (1.1f, .9f),
            RescueSound.Cry => (1.9f, .95f),
            _ => (1.8f, 1.1f),
        };
        bool ambient = sound is RescueSound.Ring or RescueSound.Water or RescueSound.Cry;
        SpeakSound(RescueTexts.Sound(sound), pitch, rate, loudness, ambient);
    }

    /// <summary>The pad that glows gold in the lesson's phase: the door wanted, the hydrant or the infirmary.</summary>
    private static RescuePad? GlowOf(RescueLesson lesson) =>
        lesson.Phase switch
        {
            RescuePhase.Garage when lesson.Call is { } call && RescuePlans.GoldDoor(lesson.Kind) => (RescuePad)
                call.Service,
            RescuePhase.Water when !lesson.WaterFromRoad => RescuePad.Hydrant,
            RescuePhase.Carry when lesson.Call is { Service: RescueService.Ambulance } => RescuePad.Infirmary,
            _ => null,
        };

    /// <summary>Where the golden arrows lead in the lesson's phase, or null when none show.</summary>
    private Vector3? RescueTarget(RescueLesson lesson)
    {
        var site = world.RescuePlace!;
        int i = lesson.Index;
        return lesson.Phase switch
        {
            RescuePhase.Water when lesson.WaterFromRoad && lesson.Points?.Hydrant is { } hydrant => world.Ground.At(
                hydrant.X,
                hydrant.Y
            ),
            RescuePhase.Water => site.Local(RescuePlans.HydrantPad),
            RescuePhase.Out when i < rescueScenes.Length => rescueScenes[i],
            RescuePhase.Carry when lesson.Call is { Service: RescueService.Ambulance } => site.Local(
                RescuePlans.InfirmaryPad
            ),
            RescuePhase.Carry when i < rescueHomes.Length => rescueHomes[i],
            RescuePhase.Back => site.Local(RescuePlans.Start),
            _ => null,
        };
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, its rings and a note; and the arrows.</summary>
    private void ShowRescueHud(bool exploring, double delta)
    {
        string flash = rescueFlashTime > 0 ? rescueFlash : "";
        if (rescueLesson is not { } lesson)
        {
            ui.RescueHud(exploring && flash != "", null, null, null, -1, 0, 0, 0, flash);
            return;
        }
        var call = lesson.Call;
        RescuePictureKind? wanted = null;
        int landmark = -1;
        float level = 0;
        string note = "";
        switch (lesson.Phase)
        {
            case RescuePhase.Garages:
                note = RescueTexts.NoteGarages;
                break;
            case RescuePhase.Dial:
                wanted = RescuePictureKind.Phone;
                note = RescueTexts.NoteDial;
                break;
            case RescuePhase.Garage:
                wanted = RescuePlans.GoldDoor(lesson.Kind) ? RescuePictureKind.Car : RescuePictureKind.Garages;
                note = RescuePlans.GoldDoor(lesson.Kind) ? RescueTexts.NoteGarage : RescueTexts.NoteGarageAlone;
                break;
            case RescuePhase.Water:
                wanted = RescuePictureKind.Tank;
                level = lesson.Water;
                note = RescueTexts.NoteWater;
                break;
            case RescuePhase.Out when call is { Service: RescueService.Fire }:
                wanted = RescuePictureKind.Tank;
                level = lesson.Water;
                note = call?.AtLandmark == true && !lesson.ArrowsShown ? RescueTexts.NoteFind : RescueTexts.NoteFire;
                break;
            case RescuePhase.Out when call is { Service: RescueService.Ambulance }:
                wanted = RescuePictureKind.Situation;
                note = call?.AtLandmark == true && !lesson.ArrowsShown ? RescueTexts.NoteFind : RescueTexts.NotePatient;
                break;
            case RescuePhase.Out:
                wanted = RescuePictureKind.Ear;
                level = world.RescueScenes?.CryVolume ?? 0;
                note = RescueTexts.NoteSearch;
                break;
            case RescuePhase.Carry when call is { Service: RescueService.Ambulance }:
                wanted = RescuePictureKind.Hearts;
                level = lesson.Ouches;
                note = RescueTexts.NoteCarry;
                break;
            case RescuePhase.Carry:
                wanted = RescuePictureKind.Landmark;
                landmark = call?.Home ?? -1;
                note = RescueTexts.NoteHome;
                break;
            case RescuePhase.Back:
                wanted = RescuePictureKind.Station;
                note = RescueTexts.NoteBack;
                break;
        }
        if (wanted == RescuePictureKind.Situation && call is { AtLandmark: true } atWonder)
            landmark = atWonder.Place;
        if (rescueTrip != null)
        {
            if (RescueTarget(lesson) is { } target)
                rescueTrip.Lead(target);
            bool shown = lesson.ArrowsShown && lesson.Phase is not (RescuePhase.Dial or RescuePhase.Garage);
            rescueTrip.Tick(delta, exploring && shown);
        }
        ui.RescueHud(
            exploring,
            RescuePicture.OfLesson((int)lesson.Kind),
            wanted,
            call,
            landmark,
            level,
            lesson.Done,
            lesson.Goal,
            flash != "" ? flash : note
        );
    }

    /// <summary>What a step of the lesson did: the St. Bernard's words, the doors, the car, the trailer and the coins.</summary>
    private void HandleRescueEvents(RescueLesson lesson, RescueEvent[] events)
    {
        var station = world.RescueStation!;
        var scenes = world.RescueScenes!;
        bool stamped = rescueCard.WasEarned((int)lesson.Kind);
        var words = new List<string>();
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case RescueEventKind.Shown:
                {
                    for (int i = 0; i < 3; i++)
                        station.OpenDoor((RescueService)i, i == (int)happened.Service);
                    station.Siren(happened.Service);
                    int coins = stamped ? 0 : RescuePlans.DialCoins;
                    if (coins > 0)
                        AddCoins(coins);
                    FlashRescue(RescueTexts.Coins(RescuePlans.NumberOf(happened.Service), coins));
                    words.Clear();
                    words.Add(RescueTexts.Shown(happened.Service));
                    break;
                }
                case RescueEventKind.GarageRight:
                    GoOut(lesson, happened, words);
                    break;
                case RescueEventKind.GarageWrong:
                    station.Knock();
                    if (lesson.Call is { } wantedCall)
                    {
                        station.Blink((RescuePad)wantedCall.Service);
                        FlashRescue(RescueTexts.GarageWrong(wantedCall.Service));
                        words.Add(RescueTexts.GarageWrong(wantedCall.Service));
                    }
                    break;
                case RescueEventKind.Filled:
                    scenes.Water(false);
                    words.Add(
                        lesson.Call is { AtLandmark: true } && !lesson.ArrowsShown
                            ? RescueTexts.FilledFind
                            : RescueTexts.Filled
                    );
                    break;
                case RescueEventKind.WaterOut:
                    FlashRescue(RescueTexts.WaterOut);
                    words.Add(RescueTexts.WaterOut);
                    break;
                case RescueEventKind.FireOut:
                    scenes.SetFire(0);
                    scenes.Spray(null);
                    Helped(stamped, RescuePlans.HelpCoins, RescueTexts.FireOut, words);
                    break;
                case RescueEventKind.Loaded:
                    scenes.HidePatient();
                    if (lesson.Call is { } patient)
                    {
                        trailer.SetCargo(RescueModels.Stretcher(patient.Animal));
                        words.Add(RescueTexts.Loaded(patient.Animal));
                    }
                    break;
                case RescueEventKind.Ouch:
                    scenes.Ouch();
                    FlashRescue(RescueTexts.Ouch);
                    words.Clear();
                    words.Add(RescueTexts.Careful);
                    break;
                case RescueEventKind.Treated:
                    trailer.SetCargo(null);
                    Helped(
                        stamped,
                        RescuePlans.PatientCoins(lesson.Ouches),
                        lesson.Ouches > 0 ? RescueTexts.TreatedRough : RescueTexts.Treated,
                        words
                    );
                    break;
                case RescueEventKind.Found:
                    scenes.HideLost();
                    if (lesson.Call is { } young)
                    {
                        trailer.SetCargo(RescueModels.Cage(young.Animal));
                        words.Add(RescueTexts.Found(young.Home));
                    }
                    break;
                case RescueEventKind.Home:
                {
                    trailer.SetCargo(null);
                    // The call is done and the lesson has moved on: the young one of the call before is reunited.
                    var done = lesson.Calls[lesson.Over ? lesson.Index : lesson.Index - 1];
                    scenes.Reunite(done.Animal);
                    Helped(stamped, RescuePlans.HelpCoins, RescueTexts.Home, words);
                    break;
                }
                case RescueEventKind.Back:
                    CallBack(lesson);
                    // In the lesson of the phone the car never left: the words of the door are not cut short.
                    if (RescuePlans.GoesOut(lesson.Kind))
                    {
                        words.Clear();
                        words.Add(RescueTexts.NextCall);
                    }
                    break;
                case RescueEventKind.Finished:
                    FinishRescueLesson(lesson, words);
                    return;
                case RescueEventKind.Abandoned:
                    EndRescueLesson(RescueTexts.Abandoned);
                    return;
            }
        if (words.Count > 0)
            Speak(string.Join(" ", words), world.Rescuer);
    }

    /// <summary>
    /// The door wanted rolls up and the car is a rescue car with its siren: in the lesson of the phone that is all; out
    /// in the valley the tank, the little animal or the lost young one waits.
    /// </summary>
    private void GoOut(RescueLesson lesson, RescueEvent happened, List<string> words)
    {
        var station = world.RescueStation!;
        var scenes = world.RescueScenes!;
        var service = happened.Service;
        for (int i = 0; i < 3; i++)
            station.OpenDoor((RescueService)i, i == (int)service);
        station.LightTower(false);
        words.Add(RescueTexts.GarageRight(service));
        if (lesson.Kind == RescueLessonKind.Phone)
        {
            // The lesson of the phone stays in the yard: the door rolls up with the siren of the station, and the
            // phone rings for the next call (which has begun already) a little later.
            station.Siren(service);
            return;
        }
        // Out into the valley: the car is a rescue car with its siren.
        Livery.Show(service, true);
        int i0 = lesson.Index;
        if (lesson.Call is not { } call || i0 >= rescueScenes.Length)
            return;
        var at = rescueScenes[i0];
        var face = rescueFaces[i0];
        switch (service)
        {
            case RescueService.Fire:
                trailer.SetCargo(RescueModels.Tank());
                scenes.ShowFire(at, call.Strength);
                break;
            case RescueService.Ambulance:
                trailer.SetCargo(null);
                scenes.ShowPatient(at, face, call.Animal);
                break;
            default:
                trailer.SetCargo(null);
                scenes.ShowLost(at, face, call.Animal);
                if (rescueHomes[i0] is { } home)
                {
                    var homeFace = (at - home) with { Y = 0 };
                    scenes.ShowMother(home, homeFace, call.Animal);
                }
                break;
        }
        words.Add(RescueTexts.Out(call, lesson.ArrowsShown || lesson.Phase == RescuePhase.Water));
        if (
            lesson.Kind is RescueLessonKind.Where or RescueLessonKind.BigAlarm
            && call.AtLandmark
            && service != RescueService.Fire
        )
            words.Add(RescueTexts.FindPlace);
    }

    /// <summary>A call is helped: its coins, and back to the station unless the lesson is over.</summary>
    private void Helped(bool stamped, int coins, string said, List<string> words)
    {
        int paid = stamped ? RescuePlans.ReplayCoins : coins;
        AddCoins(paid);
        FlashRescue(RescueTexts.Coins(said, paid));
        words.Add(said);
        if (rescueLesson is { Over: false, Phase: RescuePhase.Back })
            words.Add(RescueTexts.Back);
    }

    /// <summary>The car is back in the yard after a call: the doors shut, the car is ordinary again, the scene clears.</summary>
    private void CallBack(RescueLesson lesson)
    {
        var station = world.RescueStation!;
        // The lesson of the phone keeps the door up until the next number is dialled.
        if (RescuePlans.GoesOut(lesson.Kind))
            for (int i = 0; i < 3; i++)
                station.OpenDoor((RescueService)i, false);
        station.LightTower(false);
        Livery.Clear();
        world.RescueScenes!.Clear();
        if (RescuePlans.GoesOut(lesson.Kind) && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
    }

    /// <summary>
    /// The lesson's goal is reached: its stamp (the big alarm only with at most two mistakes), the coins, the flag of a
    /// full card and the puppy, who comes with the seventh stamp. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishRescueLesson(RescueLesson lesson, List<string> words)
    {
        var station = world.RescueStation!;
        var kind = lesson.Kind;
        int index = (int)kind;
        EndRescueLesson(null, keepScene: true);
        if (!lesson.Earned)
        {
            FlashRescue(RescueTexts.BigAlarmAgain);
            words.Add(RescueTexts.BigAlarmAgain);
            Speak(string.Join(" ", words), world.Rescuer);
            return;
        }
        var (first, paid) = rescueCard.Stamp(index);
        int coins = paid ? RescuePlans.CoinsOfStamp(kind) : 0;
        bool card = first && RescueCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshRescueWorld();
        string message =
            card ? RescueTexts.Card(coins)
            : first ? RescueTexts.Stamp(index, coins)
            : RescueTexts.Repeated;
        CelebrateAt(station.Site.Middle + Vector3.Up * 9, WithPets(message, EarnPets()));
        words.Add(
            card ? RescueTexts.CardSpoken
            : first ? RescueTexts.StampSpoken(index)
            : RescueTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Rescuer);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The lesson ends: done, or with a note. The doors shut, the phone stops, the car is ordinary again (or wears its
    /// beacon), and what the trailer carried for the station goes; with <paramref name="keepScene"/> the last fire or the
    /// family at home stays to be seen until the next lesson.
    /// </summary>
    private void EndRescueLesson(string? note, bool keepScene = false)
    {
        bool trailerUsed = RescueUsesTrailer;
        rescueLesson = null;
        rescueDialled = "";
        if (rescueTrip != null)
        {
            rescueTrip.GetParent()?.RemoveChild(rescueTrip);
            rescueTrip.QueueFree();
            rescueTrip = null;
        }
        if (world.RescueStation is { } station)
        {
            for (int i = 0; i < 3; i++)
                station.OpenDoor((RescueService)i, false);
            station.Ring(false);
            station.Glow(null);
            station.LightTower(false);
        }
        if (world.RescueScenes is { } scenes)
        {
            if (keepScene)
            {
                scenes.Spray(null);
                scenes.Cry(0);
            }
            else
                scenes.Clear();
        }
        rescueLivery?.Clear();
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        RefreshRescueWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashRescue(note);
        Speak(note, world.Rescuer);
    }

    private void FlashRescue(string note)
    {
        rescueFlash = note;
        rescueFlashTime = 5;
    }

    /// <summary>The station shows the card: the stamps and the flag.</summary>
    private void RefreshRescueWorld()
    {
        if (world.RescueStation is { } station)
        {
            station.Stamps = rescueCard.EarnedCount;
            station.SetComplete(RescueCardFull);
        }
    }

    /// <summary>
    /// The card is begun again (<see cref="ResetCard"/>): the puppy and the beacon stay.
    /// </summary>
    private void ResetRescueCard()
    {
        rescueCard.Clear();
        RefreshRescueWorld();
    }

    /// <summary>Puts the card back from a save, before the pets are, so that the puppy knows whether he is owned.</summary>
    private void RestoreRescue(RescueSave save)
    {
        rescueCard.Restore(save.Stamps, save.Earned);
        rescueBeacon = save.Beacon && rescueCard.EverFull;
        rescueFlashTime = 0;
        EndRescueLesson(null);
        Livery.SetBeacon(rescueBeacon);
    }

    private RescueSave CaptureRescue() =>
        new()
        {
            Stamps = rescueCard.Stamps,
            Earned = rescueCard.Earned,
            Beacon = rescueBeacon,
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool RescueHudShown => ui.RescueHudShown;

    internal string RescueHudNote => ui.RescueHudNote;

    internal RescuePictureKind? RescueHudWanted => ui.RescueHudWanted;
}
