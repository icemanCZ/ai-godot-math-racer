using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The centipede's dance meadow (<c>docs/DANCE_PLAN.md</c>), a task without a question that teaches left and right:
/// Stonožka tanečnice Rozárka's panel (state <see cref="GameState.DanceStatus"/>) shows the dance card, a stamp for each
/// of eight lessons, and with a full card the free dances. A green check mark puts the car at the gate with the trailer
/// and the two flags (the heart on the left, the pencil on the right) and begins a lesson (<see cref="DanceLesson"/>);
/// here its events become her words, the load of the trailer, the balloons, the racks, the boards, the tiles and pads
/// that glow, the corner panel, the stamps, the coins and the pup Cupitko. While the pup waits for its strip of cards,
/// her panel is the strip (<see cref="GameUi.DanceStrip"/>). Only the card and the last free dance are saved
/// (<c>SaveData.Dance</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard danceCard = new(DancePlans.Lessons);
    private DanceCard[] danceProgram = System.Array.Empty<DanceCard>();
    private DanceLesson? danceLesson;
    private DanceFlags? danceFlags;

    /// <summary>What the trailer shows of the lesson's load; null when it must be drawn again.</summary>
    private string? danceCargoKey = "";

    /// <summary>How many lessons were begun since the game started, which draws each one's tasks.</summary>
    private int danceLessonsBegun;

    private string danceFlash = "";
    private double danceFlashTime;

    private bool DanceWanted => world.DanceYard != null && world.Dancer != null && world.DancePlace != null;

    private int DanceStampCount => danceCard.Count;

    private bool DanceCardFull => danceCard.Full;

    /// <summary>Every lesson and the free dances hitch the trailer: no other task may use it meanwhile.</summary>
    private bool DanceUsesTrailer => danceLesson != null;

    /// <summary>The dancer's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool DanceFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && duoLesson == null
        && !footballMatch.Playing
        && mazeRun == null
        && marketLesson == null
        && seasonsLesson == null
        && musicLesson == null
        && iceShift == null;

    /// <summary>The dancer shows her mark while the card is not full and no lesson is under way.</summary>
    private bool DancerAwaits => DanceWanted && danceLesson == null && DanceFree && !DanceCardFull;

    /// <summary>A lesson is open once the one before it has its stamp; the free dances once the card is full.</summary>
    private bool DanceLessonOpen(int lesson) =>
        lesson == (int)DanceLessonKind.Free ? danceCard.EverFull : danceCard.Open(lesson);

    /// <summary>The card, the last free dance and the lesson under way, for the checks.</summary>
    internal bool[] DanceStamps => danceCard.Stamps;

    internal DanceCard[] DanceProgram => (DanceCard[])danceProgram.Clone();

    internal DanceLesson? DanceLessonNow => danceLesson;

    internal DanceFlags? DanceFlagsNow => danceFlags;

    /// <summary>The dancer's panel: the card, or the pup's strip while it waits for cards.</summary>
    internal void OpenDancer(Character dancer)
    {
        if (dancer.Role is not DanceRole || !DanceWanted)
            return;
        ClearChallenge();
        if (danceLesson is { } lesson && lesson.StripWaits && !lesson.StripOpen)
            lesson.OpenStrip();
        EnterInteraction(GameState.DanceStatus, dancer);
        ShowDance();
        if (danceLesson is { StripOpen: true })
        {
            Speak(DanceTexts.ProgramOpen, dancer);
            return;
        }
        Speak(
            !DanceFree ? DanceTexts.Busy
                : danceLesson != null ? DanceTexts.UnderWay
                : DanceStampCount == 0 ? dancer.Greeting + "\n" + DanceTexts.Wanted
                : DanceCardFull ? DanceTexts.AllStamps
                : DanceTexts.Again,
            dancer
        );
    }

    private void ShowDance()
    {
        if (nearby is not { Role: DanceRole } dancer)
            return;
        if (danceLesson is { StripOpen: true } lesson)
        {
            ui.DanceStrip(dancer, StripView(lesson));
            return;
        }
        ui.DancePanel(
            dancer,
            danceCard.Stamps,
            Enumerable.Range(0, DancePlans.Lessons + 1).Select(DanceLessonOpen).ToArray(),
            DanceFree && danceLesson == null,
            danceCard.EverFull,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.CentipedeLet),
            CardResettable(LessonCard.Dance)
        );
    }

    /// <summary>What the panel of the strip shows: the floor with the pup where it starts, the flower, the pots and the cards.</summary>
    private static DanceStripView StripView(DanceLesson lesson)
    {
        bool free = lesson.Kind == DanceLessonKind.Free;
        var task = lesson.Task is { Kind: DanceTaskKind.Program } program ? program : null;
        var floor = new DanceSketch(DancePictureKind.Floor)
        {
            PupTile = task?.StartTile ?? DanceLesson.FreeStart,
            PupFacing = task?.StartFacing ?? 0,
            Goal = task?.GoalTile ?? -1,
            Pots = task?.Pots ?? System.Array.Empty<int>(),
        };
        return new DanceStripView(
            floor,
            lesson.Strip.ToArray(),
            free ? DancePlans.FreeCards : DancePlans.LessonCards,
            free
        );
    }

    /// <summary>A green check mark of the card: the car goes to the gate with the trailer, and the lesson begins.</summary>
    internal void BeginDanceLesson(int lesson)
    {
        if (
            State != GameState.DanceStatus
            || nearby is not { Role: DanceRole } dancer
            || !DanceWanted
            || lesson < 0
            || lesson > DancePlans.Lessons
            || !DanceLessonOpen(lesson)
            || !DanceFree
            || danceLesson != null
        )
            return;
        var kind = (DanceLessonKind)lesson;
        int seed = Settings.Seed * 7933 + 163 * ++danceLessonsBegun + lesson;
        var tasks = kind == DanceLessonKind.Free ? System.Array.Empty<DanceTask>() : DanceRules.Tasks(kind, seed);
        dancer.Celebrate();
        CloseInteraction();
        danceLesson = new DanceLesson(kind, tasks, kind == DanceLessonKind.Free ? danceProgram : null);
        danceFlashTime = 0;
        if (kind != DanceLessonKind.Free && !trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        trailer.SetCargo(null);
        danceCargoKey = "";
        Flags.Show(kind != DanceLessonKind.Free);
        PutDanceCar(DancePlans.Start, DancePlans.StartDirection);
        UpdatePostGuides();
        var words = new List<string> { DanceTexts.Intro(lesson) };
        if (kind is DanceLessonKind.Ball or DanceLessonKind.Free && BandPlaysAtBall())
            words.Add(MusicTexts.BandAtBall);
        HandleDanceEvents(danceLesson, danceLesson.Begin().ToArray(), words);
    }

    /// <summary>The flags of the car, made on first use.</summary>
    private DanceFlags Flags
    {
        get
        {
            if (danceFlags == null)
            {
                danceFlags = new DanceFlags(vehicle);
                vehicle.AddChild(danceFlags);
            }
            return danceFlags;
        }
    }

    /// <summary>What the dancer asks for a task.</summary>
    private static string DanceAsk(DanceLesson lesson, DanceTask task)
    {
        switch (task.Kind)
        {
            case DanceTaskKind.Balloon:
            {
                // The slalom is said at once when it begins: the sides of its first two balloons.
                int index = lesson.Index;
                bool begins = task.Slalom && (index == 0 || !lesson.Tasks[index - 1].Slalom);
                if (begins && index + 1 < lesson.Tasks.Count)
                    return DanceTexts.AskSlalom(task.Side, lesson.Tasks[index + 1].Side);
                return DanceTexts.AskBalloon(task.Side, task.Gold);
            }
            case DanceTaskKind.Sort:
                return DanceTexts.AskCounter;
            case DanceTaskKind.Story:
                return DanceTexts.AskStory(task.Board, task.Gold);
            case DanceTaskKind.Number:
                return DanceTexts.AskNumber(task.Number);
            case DanceTaskKind.Seat:
                return DanceTexts.AskSeat(task.Ordinal, task.FromLeft);
            case DanceTaskKind.MirrorShoe:
                return DanceTexts.AskMirrorShoe(task.Thing);
            case DanceTaskKind.MirrorWing:
                return DanceTexts.AskMirrorWing;
            case DanceTaskKind.MirrorNumber:
                return DanceTexts.AskMirrorNumber(task.Number, task.Mirrored);
            case DanceTaskKind.Steps:
                return DanceTexts.AskSteps(task.Gold);
            case DanceTaskKind.Hand:
                return DanceTexts.AskHand(task.Side, task.Facing);
            case DanceTaskKind.Step:
                return DanceTexts.AskStep(task.Side);
            default:
                return DanceTexts.AskProgram(task.Pots.Length > 0);
        }
    }

    /// <summary>Puts the car at a point of the yard facing a way of it, and tells the lesson.</summary>
    private void PutDanceCar(Vector2 point, Vector2 direction)
    {
        if (world.DanceYard is not { } yard)
            return;
        vehicle.SetPose(yard.WorldAt(point, .15f), yard.Site.Heading(direction));
        danceLesson?.Teleported(yard.Site.ToLocal(vehicle.Position));
    }

    /// <summary>Where the car looks, in the frame of the yard.</summary>
    private Vector2 DanceForward(DanceYard yard)
    {
        var forward = -vehicle.GlobalBasis.Z;
        forward.Y = 0;
        var p = vehicle.Position;
        return (yard.Site.ToLocal(p + forward.Normalized()) - yard.Site.ToLocal(p)).Normalized();
    }

    /// <summary>
    /// The yard moves on: while the car is driven, the lesson under way is told where it is and what it did is said and
    /// paid; the balloons, the racks, the boards, the dancer, the pup, the tiles, the pads, the trailer and the corner panel.
    /// </summary>
    private void TickDance(double delta)
    {
        if (State is GameState.Title || world.DanceYard is not { } yard)
            return;
        yard.Sounded ??= SayDanceSound;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        yard.Tick(dt);
        if (exploring && danceFlashTime > 0)
            danceFlashTime -= delta;
        if (danceLesson != null && !DanceFree)
            EndDanceLesson(DanceTexts.Stopped);
        if (exploring && dt > 0 && danceLesson is { } lesson)
        {
            var events = lesson.Tick(yard.Site.ToLocal(vehicle.Position), DanceForward(yard), dt);
            if (events.Count > 0)
                HandleDanceEvents(lesson, events.ToArray(), new List<string>());
        }
        ShowDanceYard(yard);
        ShowDanceHud(exploring);
    }

    /// <summary>What the yard shows for the lesson under way, or as it stands between lessons.</summary>
    private void ShowDanceYard(DanceYard yard)
    {
        var lesson = danceLesson;
        var kind = lesson?.Kind;
        yard.ShowBalloons(cone => kind == DanceLessonKind.Sides && lesson!.Released(cone));
        yard.ShowRacks(kind == DanceLessonKind.Shoes ? lesson!.Racks : new[] { 3, 3, 2 });
        yard.ShowBoards(lesson?.Story ?? -1, board => lesson?.Read(board) == true, lesson?.BoardNumbers);
        yard.ShowRibbons(seat => lesson?.HasRibbon(seat) == true);
        yard.ShowButterfly(
            kind == DanceLessonKind.Mirror ? lesson!.Butterfly : danceCard.WasEarned((int)DanceLessonKind.Mirror)
        );
        yard.ShowMirror(lesson?.MirrorOn ?? danceCard.WasEarned((int)DanceLessonKind.Mirror));
        yard.ShowPup(lesson?.Pup);
        if (lesson?.Task is { Kind: DanceTaskKind.Program } program)
            yard.ShowGoal(program.GoalTile, program.Pots);
        else
            yard.ShowGoal(-1, System.Array.Empty<int>());
        yard.Glow(lesson == null ? [] : DanceGlowOf(lesson));
        yard.GlowTiles(lesson == null ? [] : DanceTilesOf(lesson));
        yard.Glowing = danceCard.EverFull;
        yard.LightUnder(
            danceCard.EverFull && (lesson == null || kind == DanceLessonKind.Free)
                ? yard.Site.ToLocal(vehicle.Position)
                : null
        );
        PlaceDancer(yard, lesson);
        if (lesson == null)
            return;
        string key = lesson.Cargo is { } load ? $"{load.Thing}{load.Number}{load.Mirrored}" : "";
        if (key == danceCargoKey || trailer.Dumping)
            return;
        danceCargoKey = key;
        if (lesson.Cargo is not { } cargo)
            trailer.SetCargo(null);
        else
        {
            var thing = new Node3D { Name = "DanceCargo" };
            var model = DanceModels.Thing(cargo.Thing, 2.2f, cargo.Number, cargo.Mirrored);
            // The trailer is seen from behind: a thing looks along the car (−Z), so its left is the car's left.
            model.Rotation = new Vector3(0, Mathf.Pi, 0);
            if (cargo.Thing is DanceThing.Number or DanceThing.Wing)
                model.Position = new Vector3(0, -.2f, 0);
            thing.AddChild(model);
            Graphics.Art.Outline(thing, .015f);
            trailer.SetCargo(thing);
        }
    }

    /// <summary>The dancer stands on the floor in the tasks face to face, and by the gate otherwise.</summary>
    private void PlaceDancer(DanceYard yard, DanceLesson? lesson)
    {
        if (world.Dancer is not { } dancer)
            return;
        var site = yard.Site;
        if (lesson?.Dancer is { } on)
        {
            var at = site.Local(DancePlans.TileAt(on.Tile));
            dancer.Position = world.Ground.At(at.X, at.Z);
            var look = DancePlans.DirectionOf(on.Facing);
            dancer.Rotation = new Vector3(0, site.Yaw + Mathf.Atan2(look.X, look.Y), 0);
            return;
        }
        var home = site.Talk;
        dancer.Position = world.Ground.At(home.X, home.Z);
        dancer.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
    }

    /// <summary>The pads that glow gold for the task under way, where the way is shown.</summary>
    private static IEnumerable<DanceSpot> DanceGlowOf(DanceLesson lesson)
    {
        if (lesson.Task is not { } task)
            yield break;
        switch (task.Kind)
        {
            case DanceTaskKind.Sort:
                if (lesson.Cargo == null)
                    yield return new DanceSpot(DanceSpotKind.Counter);
                else if (task.Gold)
                    yield return new DanceSpot(DanceSpotKind.Rack, DancePlans.RackFor(task.Thing));
                break;
            case DanceTaskKind.Story when task.Gold:
                yield return new DanceSpot(DanceSpotKind.Board, task.Board);
                break;
            case DanceTaskKind.MirrorShoe:
                yield return new DanceSpot(DanceSpotKind.Talk);
                break;
            case DanceTaskKind.MirrorWing:
                yield return new DanceSpot(DanceSpotKind.Stage);
                break;
            case DanceTaskKind.Program when lesson.StripWaits && !lesson.StripOpen:
                yield return new DanceSpot(DanceSpotKind.Talk);
                break;
        }
    }

    /// <summary>The tiles that glow gold: the next one of a shown dance, or the right one by the dancer at first.</summary>
    private static IEnumerable<int> DanceTilesOf(DanceLesson lesson)
    {
        if (lesson.Task is not { } task)
            yield break;
        if (task.Kind == DanceTaskKind.Steps && task.Gold)
            yield return lesson.NextStepTile;
        if (task.Kind is DanceTaskKind.Hand or DanceTaskKind.Step && task.Gold)
            yield return lesson.FaceTiles(task).Right;
    }

    /// <summary>A sound of the yard said by the game's voice.</summary>
    private void SayDanceSound(DanceSound sound)
    {
        var (pitch, rate) = sound switch
        {
            DanceSound.Knock => (.7f, 1f),
            DanceSound.Pop => (1.6f, 1.2f),
            DanceSound.Tap => (1.8f, 1.3f),
            DanceSound.Whoosh => (1.2f, .9f),
            _ => (1.4f, 1.1f),
        };
        SpeakSound(DanceTexts.Sound(sound), pitch, rate, 1, sound == DanceSound.Tap);
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, a ring for each task and a note.</summary>
    private void ShowDanceHud(bool exploring)
    {
        string flash = danceFlashTime > 0 ? danceFlash : "";
        if (danceLesson is not { } lesson)
        {
            ui.DanceHud(exploring && flash != "", null, null, 0, 0, flash);
            return;
        }
        var (sketch, note) = DanceWish(lesson);
        ui.DanceHud(
            exploring,
            DancePicture.OfLesson((int)lesson.Kind),
            sketch,
            lesson.Done,
            lesson.Kind == DanceLessonKind.Free ? 0 : lesson.Goal,
            flash != "" ? flash : note
        );
    }

    /// <summary>What the corner panel shows the task under way wants, and its note for a parent who reads along.</summary>
    private static (DanceSketch Sketch, string Note) DanceWish(DanceLesson lesson)
    {
        if (lesson.Kind == DanceLessonKind.Free)
            return (FloorSketch(lesson), DanceTexts.NoteFree);
        if (lesson.Task is not { } task)
            return (new DanceSketch(DancePictureKind.Card), "");
        string note = DanceTexts.Note(task);
        var sketch = task.Kind switch
        {
            DanceTaskKind.Balloon or DanceTaskKind.Hand or DanceTaskKind.Step => new DanceSketch(DancePictureKind.Side)
            {
                Side = task.Side,
            },
            DanceTaskKind.Sort or DanceTaskKind.MirrorShoe or DanceTaskKind.MirrorWing => lesson.Cargo is { } load
                ? new DanceSketch(DancePictureKind.Thing)
                {
                    Thing = load.Thing,
                    Number = load.Number,
                    Mirrored = load.Mirrored,
                }
                : new DanceSketch(DancePictureKind.Shoes),
            DanceTaskKind.Story => new DanceSketch(DancePictureKind.Row),
            DanceTaskKind.Number or DanceTaskKind.MirrorNumber => new DanceSketch(DancePictureKind.Boards)
            {
                Numbers = task.Numbers,
            },
            DanceTaskKind.Seat => new DanceSketch(DancePictureKind.Seats)
            {
                Number = task.Ordinal,
                FromLeft = task.FromLeft,
            },
            DanceTaskKind.Steps => new DanceSketch(DancePictureKind.Strip)
            {
                Cards = task.Cards,
                Slots = task.Cards.Length,
                Done = lesson.StepsDone,
            },
            _ => FloorSketch(lesson),
        };
        return (sketch, note);
    }

    /// <summary>The floor of the pup's task as the corner panel shows it.</summary>
    private static DanceSketch FloorSketch(DanceLesson lesson)
    {
        var task = lesson.Task is { Kind: DanceTaskKind.Program } program ? program : null;
        return new DanceSketch(DancePictureKind.Floor)
        {
            PupTile = task?.StartTile ?? DanceLesson.FreeStart,
            PupFacing = task?.StartFacing ?? 0,
            Goal = task?.GoalTile ?? -1,
            Pots = task?.Pots ?? System.Array.Empty<int>(),
        };
    }

    private void FlashDance(string note)
    {
        danceFlash = note;
        danceFlashTime = 5;
    }

    /// <summary>The yard shows the card: the stamps for the pup and the flag.</summary>
    private void RefreshDanceWorld()
    {
        if (world.DanceYard is not { } yard)
            return;
        yard.Stamps = danceCard.EarnedCount;
        yard.SetComplete(DanceCardFull);
    }

    /// <summary>
    /// The card is begun again (<see cref="ResetCard"/>): the little centipede and the free dances stay.
    /// </summary>
    private void ResetDanceCard()
    {
        danceCard.Clear();
        RefreshDanceWorld();
    }

    /// <summary>Puts the card and the last free dance back from a save, before the pets are.</summary>
    private void RestoreDance(DanceSave save)
    {
        EndDanceLesson(null);
        danceCard.Restore(save.Stamps, save.Earned);
        danceProgram = save
            .Program.Take(DancePlans.FreeCards)
            .Where(card => card is >= (int)DanceCard.Forward and <= (int)DanceCard.Pencil)
            .Select(card => (DanceCard)card)
            .ToArray();
        danceFlashTime = 0;
        RefreshDanceWorld();
    }

    private DanceSave CaptureDance() =>
        new()
        {
            Stamps = danceCard.Stamps,
            Earned = danceCard.Earned,
            Program = danceProgram.Select(card => (int)card).ToArray(),
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool DanceHudShown => ui.DanceHudShown;

    internal string DanceHudNote => ui.DanceHudNote;

    internal DancePictureKind? DanceHudWanted => ui.DanceHudWanted;
}
