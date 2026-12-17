using System;
using System.Linq;
using Godot;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The games kept on this computer (<see cref="SaveSlots"/>): the title screen shows a card for each, a new game goes
/// only into an empty one, and the parents' panel, behind a held button and a sum a child cannot work out, brings
/// back older versions, deletes a game into the archive, chooses the questions of each game and keeps the choices for
/// all of them (<see cref="ParentOptions"/>).
/// </summary>
public partial class Game
{
    private int parentA,
        parentB;

    /// <summary>The title screen: the cards of the games, or without slots the play and new game buttons.</summary>
    internal void ShowTitle()
    {
        if (SaveStore.Slots is not { } slots)
        {
            ui.Title(SaveStore.Initial != null);
            return;
        }
        ui.SlotTitle(
            Enumerable.Range(1, SaveSlots.Count).Select(slot => Card(slots.Describe(slot))).ToArray(),
            SaveStore.ActiveSlot
        );
    }

    private static SlotCard Card(SlotSummary slot) =>
        new(
            slot.Slot,
            slot.State,
            slot.Data == null
                ? CarLook.All[0]
                : CarLook.Catalogue.FirstOrDefault(look => look.Id == slot.Data.Vehicle.Look) ?? CarLook.All[0],
            slot.Data?.Vehicle.Model ?? "classic",
            slot.Data?.Vehicle.Accessories ?? Array.Empty<string>(),
            slot.Data?.Economy.Coins ?? 0,
            slot.State == SlotState.Empty ? "" : Texts.SavedWhen(slot.Saved, DateTime.Now)
        );

    /// <summary>A card on the title screen: continue that game, start a new one in an empty slot.</summary>
    private void ChooseSlot(int slot)
    {
        if (reloading || State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        var summary = slots.Describe(slot);
        switch (summary.State)
        {
            case SlotState.Broken:
                Speak(Texts.HruNejdeOtevrit);
                return;
            case SlotState.Empty:
                int previous = SaveStore.ActiveSlot;
                var quizzes = NewGameQuizzes();
                SaveStore.SelectSlot(slot);
                BeginNewGame(quizzes, previous);
                return;
        }
        if (slot == SaveStore.ActiveSlot && SaveStore.Initial is { } data && data.Seed == Settings.Seed)
        {
            EnterSlotGame();
            return;
        }
        int before = SaveStore.ActiveSlot;
        SaveStore.SelectSlot(slot);
        if (SaveStore.Initial is not { } chosen)
        {
            SaveStore.SelectSlot(before);
            Speak(Texts.HruNejdeOtevrit);
            return;
        }
        GameSession.PendingContinue = true;
        ReloadWorld(chosen.Seed, before);
    }

    /// <summary>Continues the game of the active slot, keeping its save as it was in the slot's history first.</summary>
    private void EnterSlotGame()
    {
        SaveStore.Slots?.Snapshot(SaveStore.ActiveSlot);
        ContinueGame();
    }

    /// <summary>The pause menu's way out: the game is saved and the valley is built again behind the title screen.</summary>
    private void BackToTitle()
    {
        if (reloading || State != GameState.Paused || !SaveStore.Enabled)
            return;
        SaveProgress();
        SaveStore.Forget();
        ReloadWorld(Settings.Seed);
    }

    private void AskParents()
    {
        if (State != GameState.Title || SaveStore.Slots == null)
            return;
        var random = new Random();
        parentA = random.Next(12, 20);
        parentB = random.Next(12, 20);
        ui.ParentLock(parentA, parentB);
    }

    private void AnswerParents(string answer)
    {
        if (int.TryParse(answer.Trim(), out int value) && value == parentA * parentB && parentA > 0)
            ShowParents();
        else
            ShowTitle();
    }

    internal void ShowParents(ParentChoice? focus = null)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots)
            return;
        ui.ParentSlots(
            Enumerable
                .Range(1, SaveSlots.Count)
                .Select(slot => new ParentSlotRow(
                    Card(slots.Describe(slot)),
                    slots.History(slot).Count,
                    slots.Describe(slot).State != SlotState.Empty
                ))
                .ToArray(),
            slots.Archive().Count,
            SaveStore.Options,
            focus
        );
    }

    /// <summary>
    /// A choice of the parents' panel switched the other way: it is kept for all the games at once and holds in the
    /// valley behind the title screen as well as in the game chosen next.
    /// </summary>
    private void ToggleParentOption(ParentChoice choice)
    {
        if (State != GameState.Title || SaveStore.Slots == null || !Enum.IsDefined(choice))
            return;
        SaveStore.Options = SaveStore.Options.Toggled(choice);
        ApplyParentOptions();
        ShowParents(choice);
    }

    /// <summary>
    /// The page of the parents' panel with the kinds of questions and the level of the sums of one game, which used to
    /// be in the garage, where a child could switch them; <paramref name="focus"/> names the button just pressed.
    /// </summary>
    internal void ShowSlotQuizzes(int slot, string? focus = null)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        if (slots.Describe(slot) is { State: SlotState.Ready, Data: { } data })
            ui.ParentQuizzes(slot, data.Quiz.EnabledTypes(), data.Quiz.ThreeTermMath, focus);
        else
            ShowParents();
    }

    private void ToggleSlotQuiz(int slot, QuizType type) =>
        ChangeSlotQuizzes(slot, (types, threeTerms) => (types ^ type, threeTerms), GameUi.QuizButtonName(type));

    private void SetSlotMathLevel(int slot, bool advanced) =>
        ChangeSlotQuizzes(slot, (types, _) => (types, advanced), GameUi.MathLevelButtonName(advanced));

    /// <summary>
    /// Writes a change of the questions into the save of the game (<see cref="SaveSlots.SetQuizzes"/>), which refuses
    /// to switch the last kind off; the game shown behind the title reads its save again before it goes on.
    /// </summary>
    private void ChangeSlotQuizzes(int slot, Func<QuizType, bool, (QuizType, bool)> change, string focus)
    {
        if (
            State != GameState.Title
            || SaveStore.Slots is not { } slots
            || !SaveSlots.IsSlot(slot)
            || slots.Describe(slot).Data is not { } data
        )
            return;
        var (types, threeTerms) = change(data.Quiz.EnabledTypes(), data.Quiz.ThreeTermMath);
        if (slots.SetQuizzes(slot, types, threeTerms) && slot == SaveStore.ActiveSlot)
            SaveStore.Forget();
        ShowSlotQuizzes(slot, focus);
    }

    /// <summary>Gives the parents' choices to the weather of the valley (<see cref="ParentOptions"/>).</summary>
    private void ApplyParentOptions()
    {
        var options = SaveStore.Options;
        Weather.DayCycle = options.DayCycle;
        Weather.SeasonCycle = options.SeasonCycle;
        Weather.Storms = options.Storms;
        Weather.MorningIfDayHeld();
    }

    internal void ShowSlotHistory(int slot)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        ui.SavedCopies(Texts.StarsiVerzeHry(slot), slot, slots.History(slot).Select(CopyRow).ToArray());
    }

    private void ShowArchive()
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots)
            return;
        int? empty = slots.FirstEmpty();
        ui.SavedCopies(
            empty is { } slot ? Texts.ArchivVratitDo(slot) : Texts.ArchivPlno,
            empty ?? 0,
            slots.Archive().Select(CopyRow).ToArray()
        );
    }

    private static SavedCopyRow CopyRow(SavedCopy copy) =>
        new(copy.Path, Texts.SavedWhen(copy.Saved, DateTime.Now), copy.Data?.Economy.Coins, copy.Data != null);

    /// <summary>Puts a kept copy into a slot; a slot taken from the archive must be empty.</summary>
    private void RestoreCopy(int slot, string path)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        bool fromHistory = slots.History(slot).Any(copy => copy.Path == path);
        if (!fromHistory && !(slots.IsEmpty(slot) && slots.Archive().Any(copy => copy.Path == path)))
            return;
        bool restored = slots.Restore(slot, path);
        if (slot == SaveStore.ActiveSlot)
            SaveStore.Forget();
        Speak(restored ? Texts.HraVracena(slot) : Texts.HruNejdeOtevrit);
        ShowParents();
    }

    private void DeleteSlot(int slot)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        if (slots.IsEmpty(slot) && !System.IO.Directory.Exists(slots.Folder(slot)))
            ShowParents();
        else
            ui.ConfirmDelete(slot);
    }

    private void ConfirmDeleteSlot(int slot)
    {
        if (State != GameState.Title || SaveStore.Slots is not { } slots || !SaveSlots.IsSlot(slot))
            return;
        slots.Delete(slot);
        if (slot == SaveStore.ActiveSlot)
            SaveStore.Forget();
        ShowParents();
    }
}
