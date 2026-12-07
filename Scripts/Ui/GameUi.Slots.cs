using System;
using Godot;
using MathRacer.App;
using MathRacer.Garage;
using MathRacer.Saves;

namespace MathRacer.Ui;

/// <summary>A game on the title screen: its car as the child knows it, its coins and when it was played.</summary>
internal sealed record SlotCard(
    int Slot,
    SlotState State,
    CarLook Look,
    string Model,
    string[] Accessories,
    int Coins,
    string When
);

/// <summary>A game in the parents' panel, with how many older versions of it are kept.</summary>
internal sealed record ParentSlotRow(SlotCard Card, int HistoryCount, bool CanDelete);

/// <summary>A kept copy in a list: when it was saved, its coins, and whether it loads.</summary>
internal sealed record SavedCopyRow(string Path, string When, int? Coins, bool Loads);

public partial class GameUi
{
    /// <summary>How long the parents' button is held before it asks its question.</summary>
    private const double ParentHold = 3;

    /// <summary>
    /// The title screen with a card for each game. A child who does not read knows a game by its car; the card says
    /// its number aloud. An empty card starts a new game there, so no game is ever replaced by one.
    /// </summary>
    internal void SlotTitle(SlotCard[] cards, int active)
    {
        Clear();
        Text(Texts.KouzelneUdoli, 34);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 16);
        content.AddChild(row);
        Button? focus = null;
        foreach (var card in cards)
        {
            var button = SlotButton(card, row);
            if (card.Slot == active && card.State != SlotState.Empty || focus == null && card.State == SlotState.Ready)
                focus = button;
        }
        ParentHoldButton();
        (focus ?? (Button)row.GetChild(0)).GrabFocus();
        Send(new UiIntent.Speak(Texts.KouzelneUdoli));
    }

    private Button SlotButton(SlotCard card, Container parent)
    {
        string spoken = card.State switch
        {
            SlotState.Empty => Texts.NovaHra,
            SlotState.Broken => $"{Texts.HraCislo(card.Slot)}, {Texts.NejdeNacist}",
            _ => Texts.HraCislo(card.Slot),
        };
        var button = new Button
        {
            Name = $"Slot{card.Slot}",
            CustomMinimumSize = new Vector2(230, 300),
            AccessibilityName = spoken,
            ActionMode = BaseButton.ActionModeEnum.Press,
        };
        if (card.State == SlotState.Empty)
            button.AddThemeStyleboxOverride("normal", Style("b9d3c8", 20));
        else if (card.State == SlotState.Broken)
            button.AddThemeStyleboxOverride("normal", Style("c9a99a", 20));
        button.Pressed += () =>
        {
            GetViewport().SetInputAsHandled();
            Send(new UiIntent.ChooseSlot(card.Slot));
        };
        parent.AddChild(button);
        NarrateHighlight(button, () => spoken);
        var inside = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        inside.AddThemeConstantOverride("separation", 4);
        button.AddChild(inside);
        inside.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        CardLabel(inside, card.Slot.ToString(), 34);
        if (card.State == SlotState.Ready)
        {
            inside.AddChild(
                new CarLookPreview
                {
                    Look = card.Look,
                    ModelId = card.Model,
                    Accessories = card.Accessories,
                }
            );
            var coins = new HBoxContainer
            {
                Alignment = BoxContainer.AlignmentMode.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            inside.AddChild(coins);
            coins.AddChild(
                new DeliveryPicture
                {
                    Icon = "coin",
                    CustomMinimumSize = new(40, 36),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            CardLabel(coins, card.Coins.ToString(), 26);
            CardLabel(inside, card.When, 17);
        }
        else
            CardLabel(inside, card.State == SlotState.Empty ? "+" : "?", 90);
        if (card.State == SlotState.Empty)
            CardLabel(inside, Texts.NovaHra, 22);
        return button;
    }

    private static void CardLabel(Container parent, string text, int size)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", Colors.White);
        parent.AddChild(label);
    }

    /// <summary>
    /// A small button that opens the parents' question only after it is held for <see cref="ParentHold"/> seconds, so
    /// a child who taps everything does not get there. It is not read aloud.
    /// </summary>
    private void ParentHoldButton()
    {
        var button = new Button
        {
            Name = "Parents",
            Text = Texts.ProRodiceDrz,
            CustomMinimumSize = new Vector2(0, 44),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 18);
        button.AddThemeStyleboxOverride("normal", Style("9fb8b0", 14));
        content.AddChild(button);
        var timer = new Timer { OneShot = true, WaitTime = ParentHold };
        button.AddChild(timer);
        timer.Timeout += () => Send(new UiIntent.AskParents());
        button.ButtonDown += () =>
        {
            button.Text = Texts.DrzDal;
            timer.Start();
        };
        button.ButtonUp += () =>
        {
            button.Text = Texts.ProRodiceDrz;
            timer.Stop();
        };
    }

    /// <summary>The question that keeps the parents' panel from a child: a product of two numbers from 12 to 19.</summary>
    internal void ParentLock(int a, int b)
    {
        Clear();
        Text(Texts.ProRodice, 30);
        Text($"{a} × {b} =", 28);
        var answer = new LineEdit
        {
            Name = "ParentAnswer",
            CustomMinimumSize = new Vector2(0, 56),
            Alignment = HorizontalAlignment.Center,
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
        };
        answer.AddThemeColorOverride("font_color", new Color("3c5960"));
        content.AddChild(answer);
        answer.TextSubmitted += text => Send(new UiIntent.AnswerParents(text));
        Button(Texts.Otevrit, () => Send(new UiIntent.AnswerParents(answer.Text)), narrate: false);
        Button(Texts.Zpet, () => Send(new UiIntent.ShowTitle()), narrate: false);
        answer.GrabFocus();
    }

    /// <summary>The parents' panel: each game with its older versions and a way to delete it, and the archive.</summary>
    internal void ParentSlots(ParentSlotRow[] rows, int archiveCount)
    {
        Clear();
        Text(Texts.ProRodice, 30);
        foreach (var row in rows)
        {
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 12);
            content.AddChild(line);
            var card = row.Card;
            string what = card.State switch
            {
                SlotState.Empty => Texts.Prazdna,
                SlotState.Broken => $"{Texts.NejdeNacist} · {card.When}",
                _ => $"{Texts.Minci(card.Coins)} · {card.When}",
            };
            var label = new Label
            {
                Text = $"{Texts.HraCislo(card.Slot)}: {what}",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                VerticalAlignment = VerticalAlignment.Center,
            };
            label.AddThemeFontSizeOverride("font_size", 21);
            line.AddChild(label);
            if (row.HistoryCount > 0)
                SmallButton(
                    line,
                    $"{Texts.StarsiVerze} ({row.HistoryCount})",
                    new UiIntent.SlotHistory(card.Slot),
                    $"History{card.Slot}"
                );
            if (row.CanDelete)
                SmallButton(line, Texts.Smazat, new UiIntent.DeleteSlot(card.Slot), $"Delete{card.Slot}");
        }
        if (archiveCount > 0)
            Button(Texts.ArchivTlacitko(archiveCount), () => Send(new UiIntent.SlotArchive()), narrate: false).Name =
                "Archive";
        Button(Texts.Zpet, () => Send(new UiIntent.ShowTitle()), narrate: false).GrabFocus();
    }

    /// <summary>
    /// Kept copies to bring back into <paramref name="slot"/>: the older versions of a game or the archive. With no
    /// slot to bring them into (a full archive's case) they are only listed.
    /// </summary>
    internal void SavedCopies(string title, int slot, SavedCopyRow[] copies)
    {
        Clear();
        Text(title, 24);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(620, Math.Min(440, Math.Max(1, copies.Length) * 62)),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        content.AddChild(scroll);
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(list);
        if (copies.Length == 0)
        {
            var empty = new Label { Text = Texts.ZadneKopie, HorizontalAlignment = HorizontalAlignment.Center };
            list.AddChild(empty);
        }
        for (int i = 0; i < copies.Length; i++)
        {
            var copy = copies[i];
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 12);
            list.AddChild(line);
            var label = new Label
            {
                Text = $"{copy.When} · {(copy.Coins is { } coins ? Texts.Minci(coins) : Texts.NejdeNacist)}",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                VerticalAlignment = VerticalAlignment.Center,
            };
            label.AddThemeFontSizeOverride("font_size", 20);
            line.AddChild(label);
            if (copy.Loads && SaveSlots.IsSlot(slot))
                SmallButton(line, Texts.Vratit, new UiIntent.RestoreCopy(slot, copy.Path), $"Restore{i}");
        }
        Button(Texts.Zpet, () => Send(new UiIntent.ShowParents()), narrate: false).GrabFocus();
    }

    internal void ConfirmDelete(int slot)
    {
        Clear();
        var question = new Label
        {
            Text = Texts.SmazatHru(slot),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(520, 0),
        };
        question.AddThemeFontSizeOverride("font_size", 22);
        content.AddChild(question);
        Button(Texts.Smazat, () => Send(new UiIntent.ConfirmDeleteSlot(slot)), narrate: false).Name = "ConfirmDelete";
        Button(Texts.Zpet, () => Send(new UiIntent.ShowParents()), narrate: false).GrabFocus();
    }

    private void SmallButton(Container parent, string text, UiIntent intent, string name)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            CustomMinimumSize = new Vector2(0, 48),
        };
        button.AddThemeFontSizeOverride("font_size", 19);
        button.Pressed += () =>
        {
            GetViewport().SetInputAsHandled();
            Send(intent);
        };
        parent.AddChild(button);
    }
}
