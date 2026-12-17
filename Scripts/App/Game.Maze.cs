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
/// The garden maze for two (<c>docs/MAZE_PLAN.md</c>), the third task only for the game for two: the goat gardener's
/// marker is red and shows only while the screen is divided; in the game for one he asks for a second car. His panel
/// (state <see cref="GameState.MazeStatus"/>) shows the card of three gardens and, with a full card, the free garden.
/// A green check mark sets both cars before their ways in and begins a garden (<see cref="MazeRun"/>): the first car
/// takes the blue path, the second the orange one, whichever leads, and each gate opens only when the other car stands
/// on its right plate. Here the garden's events become the gardener's words, the gates, the boards, the plates, the
/// panel at the top, the coins, the chest, the stamps and the goat kid Mekulka with the third stamp. Only the card is
/// saved (<c>SaveData.Maze</c>); a garden ends when the screen is made whole.
/// </summary>
public partial class Game
{
    private readonly StampCard mazeCard = new(MazePlans.Gardens);
    private int mazeFreeRounds;
    private MazeRun? mazeRun;

    /// <summary>How many gardens were begun since the game started, which draws each one's numbers.</summary>
    private int mazeBegun;

    private string mazeFlash = "";
    private double mazeFlashTime;
    private bool mazeShown;

    private bool MazeWanted => world.MazeGarden != null && world.MazeGardener != null && world.MazePlace != null;

    private int MazeStampCount => mazeCard.Count;

    private bool MazeCardFull => mazeCard.Full;

    /// <summary>A garden is free to begin: no trailer trip, delivery, run, lesson or match is on.</summary>
    private bool MazeFree =>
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
        && duoLesson == null
        && !footballMatch.Playing;

    /// <summary>The gardener shows his red mark in the game for two while the card is not full and no garden is on.</summary>
    private bool MazeGardenerAwaits => MazeWanted && SplitActive && mazeRun == null && MazeFree && !MazeCardFull;

    /// <summary>A garden is open once the one before it has its stamp; the free garden once the card is full.</summary>
    private bool MazeGardenOpen(int garden) =>
        garden == (int)MazeGardenKind.Free ? mazeCard.EverFull : mazeCard.Open(garden);

    /// <summary>The card, the free gardens done and the garden under way, for the checks.</summary>
    internal bool[] MazeStamps => mazeCard.Stamps;

    internal int MazeFreeRounds => mazeFreeRounds;

    internal MazeRun? MazeRunNow => mazeRun;

    /// <summary>The gardener's role learns whether two play, and his red marker shows while he waits for two.</summary>
    private void ShowMazeGardenerMarker()
    {
        if (world.MazeGardener is not { Role: MazeRole role } gardener)
            return;
        role.TwoPlaying = SplitActive;
        gardener.Guide(MazeGardenerAwaits);
    }

    /// <summary>The gardener's panel: the card of gardens; in the game for one, a word that two cars are wanted.</summary>
    internal void OpenMazeGardener(Character gardener)
    {
        if (gardener.Role is not MazeRole || !MazeWanted)
            return;
        if (!SplitActive)
        {
            Speak(MazeTexts.ComeInTwo, gardener);
            ui.BlinkSplitButton();
            return;
        }
        ClearChallenge();
        EnterInteraction(GameState.MazeStatus, gardener);
        ShowMaze();
        Speak(
            !MazeFree ? MazeTexts.Busy
                : mazeRun != null ? MazeTexts.UnderWay
                : MazeStampCount == 0 ? gardener.Greeting + "\n" + MazeTexts.Wanted
                : MazeCardFull ? MazeTexts.AllStamps
                : MazeTexts.Again,
            gardener
        );
    }

    private void ShowMaze()
    {
        if (nearby is not { Role: MazeRole } gardener)
            return;
        ui.MazePanel(
            gardener,
            mazeCard.Stamps,
            Enumerable.Range(0, MazePlans.Gardens + 1).Select(MazeGardenOpen).ToArray(),
            SplitActive && MazeFree && mazeRun == null,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.GoatKid),
            CardResettable(LessonCard.Maze)
        );
    }

    /// <summary>A green check mark of the card: both cars are set before their ways in, and the garden begins.</summary>
    internal void BeginMazeGarden(int garden)
    {
        if (
            State != GameState.MazeStatus
            || nearby is not { Role: MazeRole } gardener
            || world.MazePlace is not { } site
            || world.MazeGarden is not { } maze
            || secondCar == null
            || garden < 0
            || garden > MazePlans.Gardens
            || !MazeGardenOpen(garden)
            || !MazeFree
            || mazeRun != null
        )
            return;
        var kind = (MazeGardenKind)garden;
        int seed = Settings.Seed * 7349 + 211 * ++mazeBegun + garden;
        mazeRun = new MazeRun(kind, MazeRules.Tasks(kind, seed));
        mazeFlashTime = 0;
        maze.OpenChest(false);
        gardener.Celebrate();
        firstCar.SetPose(maze.WorldAt(MazePlans.FirstStart, .15f), site.Heading(MazePlans.StartFacing));
        secondCar.SetPose(maze.WorldAt(MazePlans.SecondStart, .15f), site.Heading(MazePlans.StartFacing));
        mazeRun.Teleported();
        ShowMazeGarden(maze);
        UpdatePostGuides();
        CloseInteraction();
        Speak(MazeTexts.Intro(kind) + " " + MazeTexts.Begin, gardener);
    }

    /// <summary>
    /// The garden moves on; while the cars are driven, the garden under way is told where both are and what they did is
    /// said and paid; the gates, the boards, the plates, the chest and the panel at the top follow.
    /// </summary>
    private void TickMaze(double delta)
    {
        if (State is GameState.Title || world.MazeGarden is not { } maze)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        maze.Tick(dt);
        if (exploring && mazeFlashTime > 0)
            mazeFlashTime -= delta;
        // The chest stays open while the cars are still in the garden, and shuts once both are out.
        if (maze.ChestOpen && mazeRun == null && !MazeCarInside(maze))
            maze.OpenChest(false);
        if (mazeRun != null && (!MazeFree || secondCar == null))
            EndMazeGarden(secondCar == null ? MazeTexts.Parted : MazeTexts.Stopped);
        if (exploring && dt > 0 && mazeRun is { } run && secondCar is { } second)
        {
            var site = maze.Site;
            var events = run.Tick(site.ToLocal(firstCar.Position), site.ToLocal(second.Position), dt);
            if (events.Count > 0)
                HandleMazeEvents(run, events);
            if (mazeRun == run && MazeLeft())
                EndMazeGarden(MazeTexts.Abandoned);
        }
        ShowMazeGarden(maze);
        ShowMazeHud(exploring);
    }

    /// <summary>Both cars drove out of the garden and away from it.</summary>
    private bool MazeLeft()
    {
        var site = world.MazePlace!;
        return !MazePlans.InGarden(site.ToLocal(firstCar.Position), 6)
            && (secondCar == null || !MazePlans.InGarden(site.ToLocal(secondCar.Position), 6));
    }

    /// <summary>What a step of the garden did: the gardener's words, the coins and the chest.</summary>
    private void HandleMazeEvents(MazeRun run, List<MazeEvent> events)
    {
        var words = new List<string>();
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case MazeEventKind.Waiting:
                    words.Add(MazeTexts.Waiting(happened.First, run.Tasks[happened.Gate].Target));
                    break;
                case MazeEventKind.Wrong:
                    FlashMaze(MazeTexts.Wrong);
                    words.Add(MazeTexts.Wrong);
                    break;
                case MazeEventKind.Opened:
                {
                    var task = run.Tasks[happened.Gate];
                    bool owner = MazePlans.Gates[happened.Gate].First;
                    AddCoins(MazePlans.GateCoins);
                    world.MazeGardener?.Celebrate();
                    FlashMaze(MazeTexts.OpenedFlash(MazePlans.GateCoins));
                    words.Add(MazeTexts.Opened(owner, task.Faces[happened.Plate].Text, task.Target));
                    words.Add(
                        run.Current >= 0 ? MazeTexts.Next(MazePlans.Gates[run.Current].First) : MazeTexts.AllOpen
                    );
                    break;
                }
                case MazeEventKind.Courtyard when !run.Arrived(!happened.First):
                    words.Add(MazeTexts.Courtyard);
                    break;
                case MazeEventKind.Finished:
                    FinishMazeGarden(run);
                    return;
            }
        if (words.Count > 0)
            Speak(string.Join(" ", words), world.MazeGardener);
    }

    /// <summary>
    /// Both cars are in the courtyard with every gate open: the chest opens, the stamp, the coins and, with the third
    /// stamp, the goat kid. A garden driven again pays less.
    /// </summary>
    private void FinishMazeGarden(MazeRun run)
    {
        var site = world.MazePlace!;
        var kind = run.Kind;
        int index = (int)kind;
        EndMazeGarden(null);
        world.MazeGarden?.OpenChest(true);
        bool first = false,
            paid = false;
        if (kind == MazeGardenKind.Free)
            mazeFreeRounds++;
        else
            (first, paid) = mazeCard.Stamp(index);
        bool card = first && MazeCardFull;
        // A garden of a card begun again pays as a garden driven again: its stamp coins came once.
        int coins = paid ? MazePlans.StampCoins : MazePlans.AgainCoins;
        AddCoins(coins);
        RefreshMazeWorld();
        string message =
            card ? MazeTexts.Card(coins)
            : first ? MazeTexts.Stamp(kind, coins)
            : MazeTexts.Chest(coins);
        string? pets = EarnPets();
        FlashMaze(WithPets(message, pets));
        CelebrateAt(site.Chest + Vector3.Up * 4, WithPets(message, pets));
        string spoken =
            card ? MazeTexts.CardSpoken
            : first ? MazeTexts.StampSpoken(kind)
            : kind == MazeGardenKind.Free ? MazeTexts.FreeSpokenDone
            : MazeTexts.RepeatedSpoken;
        Speak(spoken + (pets != null ? " " + MazeTexts.Kid : ""), world.MazeGardener);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The garden ends: done, or with a note. The gates close once both cars are out of the garden.</summary>
    private void EndMazeGarden(string? note)
    {
        mazeRun = null;
        RefreshMazeWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashMaze(note);
        Speak(note, world.MazeGardener);
    }

    private void FlashMaze(string note)
    {
        mazeFlash = note;
        mazeFlashTime = 5;
    }

    /// <summary>The garden shows the card: the stamps, for the goat kid.</summary>
    private void RefreshMazeWorld()
    {
        if (world.MazeGarden is { } maze)
            maze.Stamps = mazeCard.EarnedCount;
    }

    /// <summary>
    /// The card of gardens is begun again (<see cref="ResetCard"/>): the goat kid and the free garden stay.
    /// </summary>
    private void ResetMazeCard()
    {
        mazeCard.Clear();
        RefreshMazeWorld();
    }

    /// <summary>
    /// Whether a car is inside the garden past its front row, where it could not drive out with the gates shut: with no
    /// garden under way the gates stand open then, after a garden or a game loaded there.
    /// </summary>
    private bool MazeCarInside(MazeGarden maze)
    {
        bool Inside(Vector3 position)
        {
            var p = maze.Site.ToLocal(position);
            return MazePlans.InGarden(p, .5f) && p.Y > MazePlans.Rows[1] - 1;
        }
        return Inside(firstCar.Position) || secondCar != null && Inside(secondCar.Position);
    }

    /// <summary>The gates, the boards over them and the plates.</summary>
    private void ShowMazeGarden(MazeGarden maze)
    {
        var run = mazeRun;
        int gates = MazePlans.Gates.Length;
        var opened = new bool[gates];
        bool free = run == null && MazeCarInside(maze);
        for (int gate = 0; gate < gates; gate++)
            opened[gate] = run?.IsOpen(gate) ?? free;
        maze.ShowGates(opened);
        if (run == null && !mazeShown)
            return;
        mazeShown = run != null;
        for (int gate = 0; gate < gates; gate++)
        {
            bool asked = run != null && gate < run.Count;
            bool closed = asked && !run!.IsOpen(gate);
            maze.ShowBoard(gate, closed ? MazeTexts.Board(run!.Tasks[gate].Target) : null);
            for (int plate = 0; plate < 3; plate++)
            {
                if (!asked)
                {
                    maze.ShowPlate(gate, plate, "", MazePlateLook.Hidden);
                    continue;
                }
                var face = run!.Tasks[gate].Faces[plate];
                var flash = run.Flash;
                var look =
                    flash.Time > 0 && flash.Gate == gate && flash.Plate == plate
                        ? (flash.Right ? MazePlateLook.Right : MazePlateLook.Wrong)
                    : !closed ? MazePlateLook.Hidden
                    : gate == run.Current ? MazePlateLook.Lit
                    : MazePlateLook.Plain;
                maze.ShowPlate(gate, plate, face.Text + "\n" + face.Dots, look);
            }
        }
    }

    /// <summary>The panel at the top over both halves: the gate that waits, a ring for each gate and a note.</summary>
    private void ShowMazeHud(bool exploring)
    {
        string flash = mazeFlashTime > 0 ? mazeFlash : "";
        if (mazeRun is not { } run)
        {
            ui.MazeHud(exploring && flash != "", null, 0, 0, flash);
            return;
        }
        MazeSketch? sketch = null;
        string note = MazeTexts.NoteCourtyard;
        if (run.Current >= 0)
        {
            bool owner = MazePlans.Gates[run.Current].First;
            int target = run.Tasks[run.Current].Target;
            sketch = new MazeSketch(owner, target);
            note = MazeTexts.Note(owner, target);
        }
        ui.MazeHud(exploring, sketch, run.Opened, run.Count, flash != "" ? flash : note);
    }

    /// <summary>Puts the card back from a save, before the pets are, so that the goat kid knows whether she is owned.</summary>
    private void RestoreMaze(MazeSave save)
    {
        mazeCard.Restore(save.Stamps, save.Earned);
        mazeFreeRounds = save.Free;
        mazeFlashTime = 0;
        world.MazeGarden?.OpenChest(false);
        EndMazeGarden(null);
    }

    private MazeSave CaptureMaze() =>
        new()
        {
            Stamps = mazeCard.Stamps,
            Earned = mazeCard.Earned,
            Free = mazeFreeRounds,
        };

    /// <summary>Whether the panel at the top shows, and its note, for the checks.</summary>
    internal bool MazeHudShown => ui.MazeHudShown;

    internal string MazeHudNote => ui.MazeHudNote;
}
