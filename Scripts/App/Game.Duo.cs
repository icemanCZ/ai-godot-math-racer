using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>), the first task only for the game for two: the ants' marker is red
/// and shows only while the screen is divided; in the game for one they ask for a second car. Their panel (state
/// <see cref="GameState.DuoStatus"/>) shows the card for two, a stamp for each of six lessons, and with a full card the
/// free play. A green check mark sets both cars at the gate and begins a lesson (<see cref="DuoLesson"/>), which reads
/// both cars: the first is Tik on the left grid and the second Tak on the right, whichever leads. Here its events become
/// the ants' words, the leaves, the board, the log, the red arrows, the corner panel, the stamps, the coins and the
/// little ants Drobek (a world pet after the first car) and Zrnko (after the second). Only the card is saved
/// (<c>SaveData.Duo</c>); a lesson ends when the screen is made whole.
/// </summary>
public partial class Game
{
    private readonly StampCard duoCard = new(DuoPlans.Lessons);
    private DuoLesson? duoLesson;
    private RecyclingTrip? duoTrip;

    /// <summary>How many lessons were begun since the game started, which draws each one's rounds.</summary>
    private int duoLessonsBegun;

    private string duoFlash = "";
    private double duoFlashTime;

    private bool DuoWanted => world.DuoMeadow != null && world.Ants != null && world.DuoPlace != null;

    private int DuoStampCount => duoCard.Count;

    private bool DuoCardFull => duoCard.Full;

    /// <summary>The ants' lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool DuoFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && rallyRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && marketLesson == null
        && danceLesson == null
        && seasonsLesson == null
        && musicLesson == null
        && iceShift == null
        && !footballMatch.Playing
        && mazeRun == null;

    /// <summary>The ants show their red mark in the game for two while the card is not full and no lesson is on.</summary>
    private bool AntsAwait => DuoWanted && SplitActive && duoLesson == null && DuoFree && !DuoCardFull;

    /// <summary>A lesson is open once the one before it has its stamp; the free play once the card is full.</summary>
    private bool DuoLessonOpen(int lesson) =>
        lesson == (int)DuoLessonKind.Free ? duoCard.EverFull : duoCard.Open(lesson);

    /// <summary>The card and the lesson under way, for the checks.</summary>
    internal bool[] DuoStamps => duoCard.Stamps;

    internal DuoLesson? DuoLessonNow => duoLesson;

    internal Vector3? DuoArrowsTo => duoTrip?.Target;

    /// <summary>The ants' role learns whether two play, and their red marker shows while they wait for two.</summary>
    private void ShowAntsMarker()
    {
        if (world.Ants is not { Role: DuoRole role } ants)
            return;
        role.TwoPlaying = SplitActive;
        ants.Guide(AntsAwait);
    }

    /// <summary>The ants' panel: the card for two; in the game for one, a word that two cars are wanted.</summary>
    internal void OpenAnts(Character ants)
    {
        if (ants.Role is not DuoRole || !DuoWanted)
            return;
        if (!SplitActive)
        {
            Speak(DuoTexts.ComeInTwo, ants);
            ui.BlinkSplitButton();
            return;
        }
        ClearChallenge();
        EnterInteraction(GameState.DuoStatus, ants);
        ShowDuo();
        Speak(
            !DuoFree ? DuoTexts.Busy
                : duoLesson != null ? DuoTexts.UnderWay
                : DuoStampCount == 0 ? ants.Greeting + "\n" + DuoTexts.Wanted
                : DuoCardFull ? DuoTexts.AllStamps
                : DuoTexts.Again,
            ants
        );
    }

    private void ShowDuo()
    {
        if (nearby is not { Role: DuoRole } ants)
            return;
        ui.DuoPanel(
            ants,
            duoCard.Stamps,
            Enumerable.Range(0, DuoPlans.Lessons + 1).Select(DuoLessonOpen).ToArray(),
            SplitActive && DuoFree && duoLesson == null,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Ant),
            CardResettable(LessonCard.Duo)
        );
    }

    /// <summary>A green check mark of the card: both cars are set at the gate, and the lesson begins.</summary>
    internal void BeginDuoLesson(int lesson)
    {
        if (
            State != GameState.DuoStatus
            || nearby is not { Role: DuoRole } ants
            || world.DuoPlace is not { } site
            || world.DuoMeadow is not { } meadow
            || secondCar == null
            || lesson < 0
            || lesson > DuoPlans.Lessons
            || !DuoLessonOpen(lesson)
            || !DuoFree
            || duoLesson != null
        )
            return;
        var kind = (DuoLessonKind)lesson;
        int seed = Settings.Seed * 7919 + 173 * ++duoLessonsBegun + lesson;
        duoLesson = new DuoLesson(kind, DuoPlans.Tasks(kind, seed), OnFlat(site.Pile), OnFlat(site.Store));
        duoFlashTime = 0;
        ants.Celebrate();
        firstCar.SetPose(meadow.WorldAt(DuoPlans.TikStart, .15f), site.Heading(DuoPlans.StartDirection));
        secondCar.SetPose(meadow.WorldAt(DuoPlans.TakStart, .15f), site.Heading(DuoPlans.StartDirection));
        duoLesson.Teleported();
        if (kind == DuoLessonKind.Log)
        {
            duoTrip = new RecyclingTrip(world, vehicle, site.Pile, new Color(DuoPlans.Red) with { A = .6f })
            {
                Name = "DuoTrip",
            };
            world.AddChild(duoTrip);
        }
        UpdatePostGuides();
        CloseInteraction();
        var words = new List<string> { DuoTexts.Intro(lesson) };
        if (duoLesson.Task is { } task)
            words.Add(DuoTexts.Ask(kind, task));
        Speak(string.Join(" ", words), ants);
    }

    /// <summary>
    /// The meadow moves on; while the cars are driven, the lesson under way is told where both are and what they did is
    /// said and paid; the leaves, the board, the log, the arrows, the corner panel and the little ant of the second car.
    /// </summary>
    private void TickDuo(double delta)
    {
        if (State is GameState.Title || world.DuoMeadow is not { } meadow)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        meadow.Tick(dt);
        if (exploring && duoFlashTime > 0)
            duoFlashTime -= delta;
        if (duoLesson != null && (!DuoFree || secondCar == null))
            EndDuoLesson(secondCar == null ? DuoTexts.Parted : DuoTexts.Stopped);
        if (exploring && dt > 0 && duoLesson is { } lesson && secondCar is { } second)
        {
            var site = meadow.Site;
            var events = lesson.Tick(
                site.ToLocal(firstCar.Position),
                site.ToLocal(second.Position),
                OnFlat(firstCar.Position),
                OnFlat(second.Position),
                dt
            );
            if (events.Count > 0)
                HandleDuoEvents(lesson, events);
            if (duoLesson == lesson && DuoLeft(lesson))
                EndDuoLesson(DuoTexts.Abandoned);
        }
        ShowDuoMeadow(meadow);
        ShowDuoHud(exploring, delta);
        TickSecondAnt(meadow, dt);
    }

    /// <summary>
    /// The cars left the lesson: both drove out of the meadow, or, while the log is out, the leading car is far from the
    /// meadow and from the store.
    /// </summary>
    private bool DuoLeft(DuoLesson lesson)
    {
        var site = world.DuoPlace!;
        if (lesson.Kind == DuoLessonKind.Log)
            return FlatDistance(vehicle.Position, site.Middle) > 350
                && FlatDistance(vehicle.Position, site.Store) > 350;
        return !DuoPlans.InMeadow(site.ToLocal(firstCar.Position), 4)
            && (secondCar == null || !DuoPlans.InMeadow(site.ToLocal(secondCar.Position), 4));
    }

    private static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    /// <summary>What a step of the lesson did: the ants' words, the coins and the stamp.</summary>
    private void HandleDuoEvents(DuoLesson lesson, List<DuoEvent> events)
    {
        var words = new List<string>();
        var kind = lesson.Kind;
        bool asked = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case DuoEventKind.Chose when lesson.Task is { } task:
                {
                    int number = happened.TikChose ? happened.Tik : happened.Tak;
                    if (kind == DuoLessonKind.Together)
                    {
                        // One car waits on the lit leaf for the other.
                        if (number == task.Target)
                            words.Add(DuoTexts.TogetherWait);
                        break;
                    }
                    words.Add(
                        DuoTexts.Chose(
                            happened.TikChose,
                            number,
                            DuoRules.Needed(kind, task, happened.TikChose, number)
                        )
                    );
                    break;
                }
                case DuoEventKind.Right:
                {
                    int coins = happened.FirstTry ? DuoPlans.RoundCoins : 0;
                    if (coins > 0)
                        AddCoins(coins);
                    world.Ants?.Celebrate();
                    string said = DuoTexts.RightPair(kind, happened.Tik, happened.Tak);
                    FlashDuo(DuoTexts.Coins(said, coins));
                    words.Add(said);
                    asked = true;
                    break;
                }
                case DuoEventKind.Wrong when lesson.Task is { } task:
                {
                    string said = DuoTexts.WrongPair(kind, task, happened.Tik, happened.Tak);
                    FlashDuo(said);
                    words.Add(said);
                    break;
                }
                case DuoEventKind.Sum:
                    words.Add(DuoTexts.Sum(happened.Tik, happened.Tak));
                    FlashDuo(DuoTexts.Sum(happened.Tik, happened.Tak));
                    break;
                case DuoEventKind.Loaded:
                    words.Add(DuoTexts.LogLoaded);
                    break;
                case DuoEventKind.Spacing:
                    words.Add(happened.TooNear ? DuoTexts.SpacingNear : DuoTexts.SpacingFar);
                    break;
                case DuoEventKind.Dropped:
                    words.Add(happened.TooNear ? DuoTexts.LogNear : DuoTexts.LogFar);
                    if (lesson.Drops == DuoPlans.WideAfter)
                        words.Add(DuoTexts.LogWide);
                    words.Add(DuoTexts.LogAgain);
                    FlashDuo(happened.TooNear ? DuoTexts.LogNear : DuoTexts.LogFar);
                    break;
                case DuoEventKind.Delivered:
                    AddCoins(DuoPlans.RoundCoins);
                    world.Ants?.Celebrate();
                    FlashDuo(DuoTexts.Coins(DuoTexts.Logs(lesson.Done), DuoPlans.RoundCoins));
                    if (!lesson.Over)
                        words.Add(DuoTexts.LogStored);
                    break;
                case DuoEventKind.Finished:
                    FinishDuoLesson(lesson, words);
                    return;
            }
        if (asked && lesson.Task is { } next)
            words.Add(DuoTexts.Ask(kind, next));
        if (words.Count > 0)
            Speak(string.Join(" ", words), world.Ants);
    }

    /// <summary>
    /// The lesson's rounds are done: its stamp, the coins, the flag of a full card and the little ants, who come with the
    /// sixth stamp. A lesson played again earns no stamp coins.
    /// </summary>
    private void FinishDuoLesson(DuoLesson lesson, List<string> words)
    {
        var site = world.DuoPlace!;
        var kind = lesson.Kind;
        int index = (int)kind;
        EndDuoLesson(null);
        if (kind == DuoLessonKind.Free)
            return;
        var (first, paid) = duoCard.Stamp(index);
        int coins = paid ? DuoPlans.StampCoins : 0;
        bool card = first && DuoCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshDuoWorld();
        string message =
            card ? DuoTexts.Card(coins)
            : first ? DuoTexts.Stamp(index, coins)
            : DuoTexts.Repeated;
        var at = kind == DuoLessonKind.Log ? site.Store + Vector3.Up * 5 : site.Middle + Vector3.Up * 9;
        CelebrateAt(at, WithPets(message, EarnPets()));
        words.Add(
            card ? DuoTexts.CardSpoken
            : first ? DuoTexts.StampSpoken(index)
            : DuoTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Ants);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The lesson ends: done, or with a note. The arrows go and the leaves stop glowing.</summary>
    private void EndDuoLesson(string? note)
    {
        duoLesson = null;
        if (duoTrip != null)
        {
            duoTrip.GetParent()?.RemoveChild(duoTrip);
            duoTrip.QueueFree();
            duoTrip = null;
        }
        RefreshDuoWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashDuo(note);
        Speak(note, world.Ants);
    }

    private void FlashDuo(string note)
    {
        duoFlash = note;
        duoFlashTime = 5;
    }

    /// <summary>The meadow shows the card: the stamps, the flag and the logs in the store.</summary>
    private void RefreshDuoWorld()
    {
        if (world.DuoMeadow is not { } meadow)
            return;
        meadow.Stamps = duoCard.EarnedCount;
        meadow.SetComplete(DuoCardFull);
        meadow.ShowStore(duoCard.WasEarned((int)DuoLessonKind.Log) ? DuoPlans.Logs : 0);
    }

    /// <summary>
    /// The card for two is begun again (<see cref="ResetCard"/>): the ant and the free play stay.
    /// </summary>
    private void ResetDuoCard()
    {
        duoCard.Clear();
        RefreshDuoWorld();
    }

    /// <summary>The leaves that glow, the leaves the cars stand on, the board, the log, its pile and the store.</summary>
    private void ShowDuoMeadow(DuoMeadow meadow)
    {
        var lesson = duoLesson;
        var lit = new List<(bool, int)>();
        if (lesson is { Kind: DuoLessonKind.Together, Task: { } together })
        {
            lit.Add((true, together.Target));
            lit.Add((false, together.Target));
        }
        meadow.ShowLeaves(lit, lesson?.TikOn ?? -1, lesson?.TakOn ?? -1);
        meadow.ShowBoard(
            lesson == null ? (duoCard.EverFull ? DuoTexts.Board(DuoLessonKind.Free, null, -1, -1) : "")
            : lesson.Kind == DuoLessonKind.Log ? $"{lesson.Done} / {DuoPlans.Logs}"
            : DuoTexts.Board(lesson.Kind, lesson.Shown, lesson.TikOn, lesson.TakOn)
        );
        if (lesson is not { Kind: DuoLessonKind.Log } carry || secondCar == null)
        {
            meadow.LayLog(null);
            meadow.ShowPile(DuoPlans.Logs);
            return;
        }
        bool taken = carry.Log != DuoLogState.Pile;
        meadow.ShowPile(DuoPlans.Logs - carry.Done - (taken ? 1 : 0));
        meadow.ShowStore(carry.Done);
        if (carry.Log == DuoLogState.Carried)
            meadow.CarryLog(firstCar.GlobalPosition + Vector3.Up * 1.7f, secondCar.GlobalPosition + Vector3.Up * 1.7f);
        else
            meadow.LayLog(carry.Log == DuoLogState.Fallen ? world.Ground.At(carry.LogAt.X, carry.LogAt.Y) : null);
    }

    /// <summary>The corner panel: the lesson, its numbers, a ring for each round and a note; and the red arrows.</summary>
    private void ShowDuoHud(bool exploring, double delta)
    {
        string flash = duoFlashTime > 0 ? duoFlash : "";
        if (duoLesson is not { } lesson)
        {
            ui.DuoHud(exploring && flash != "", null, 0, 0, flash);
            return;
        }
        string note = lesson.Kind switch
        {
            DuoLessonKind.Together => DuoTexts.NoteTogether,
            DuoLessonKind.Same => DuoTexts.NoteSame,
            DuoLessonKind.Five or DuoLessonKind.Ten => DuoTexts.NoteSum,
            DuoLessonKind.More => DuoTexts.NoteMore,
            DuoLessonKind.Log => lesson.Log == DuoLogState.Carried ? DuoTexts.NoteLog : DuoTexts.NoteLoad,
            _ => DuoTexts.NoteFree,
        };
        var sketch = new DuoSketch(lesson.Kind, lesson.Shown?.Target ?? 0, lesson.TikOn, lesson.TakOn);
        if (duoTrip != null)
        {
            var goes = lesson.Goes;
            duoTrip.Lead(world.Ground.At(goes.X, goes.Y));
            duoTrip.Tick(delta, exploring && lesson.Kind == DuoLessonKind.Log);
        }
        ui.DuoHud(exploring, sketch, lesson.Done, lesson.Goal, flash != "" ? flash : note);
    }

    /// <summary>
    /// The little ant Zrnko runs after the second car once the card is full and two play; otherwise he waits by the
    /// anthill.
    /// </summary>
    private void TickSecondAnt(DuoMeadow meadow, float dt)
    {
        var pet = meadow.SecondPet;
        var site = meadow.Site;
        if (!duoCard.EverFull || secondCar == null)
        {
            var home = site.Local(DuoPlans.SecondPetSpot);
            if (FlatDistance(pet.GlobalPosition, home) > .5f)
            {
                pet.GlobalPosition = world.Ground.At(home.X, home.Z);
                pet.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
            }
            return;
        }
        if (dt <= 0 || State != GameState.Exploring)
            return;
        var basis = secondCar.GlobalBasis;
        var behind = new Vector3(basis.Z.X, 0, basis.Z.Z).Normalized();
        var side = new Vector3(basis.X.X, 0, basis.X.Z).Normalized();
        var target = secondCar.GlobalPosition + behind * 5 + side * 1.2f;
        var position = pet.GlobalPosition;
        var offset = target - position;
        offset.Y = 0;
        float distance = offset.Length();
        if (distance > 35)
            position = target;
        else if (distance > .2f)
            position += offset / distance * Mathf.Min(distance * 3, 22) * dt;
        position.Y = CompanionSurface(position);
        pet.GlobalPosition = position;
        if (distance > .3f)
            pet.Rotation = new Vector3(0, Mathf.Atan2(offset.X, offset.Z), 0);
    }

    /// <summary>Puts the card back from a save, before the pets are, so that the little ant knows whether he is owned.</summary>
    private void RestoreDuo(DuoSave save)
    {
        duoCard.Restore(save.Stamps, save.Earned);
        duoFlashTime = 0;
        EndDuoLesson(null);
    }

    private DuoSave CaptureDuo() => new() { Stamps = duoCard.Stamps, Earned = duoCard.Earned };

    /// <summary>Whether the corner panel of the lesson shows, and its note, for the checks.</summary>
    internal bool DuoHudShown => ui.DuoHudShown;

    internal string DuoHudNote => ui.DuoHudNote;

    internal int SplitButtonBlinks => ui.SplitButtonBlinks;
}
