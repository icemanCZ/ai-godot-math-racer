using System.Collections.Generic;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>What the panel of the pup's strip shows: the floor with the pup, the flower and the pots, and the cards.</summary>
internal sealed record DanceStripView(DanceSketch Floor, DanceCard[] Cards, int Slots, bool Free);

/// <summary>
/// The centipede's dance meadow (<c>docs/DANCE_PLAN.md</c>): her panel, the dance card with a picture and a stamp for
/// each of the eight lessons and a green check mark under each lesson that is open, and with a full card the free dances;
/// the panel of the pup's strip, with the floor from above, the cards tapped in, the three cards to tap, a card taken
/// back and the green "go"; and the corner panel of a lesson. Nothing of it needs reading but numbers.
/// </summary>
public partial class GameUi
{
    private PanelContainer danceHud = null!;
    private DancePicture danceHudLesson = null!;
    private DancePicture danceHudWanted = null!;
    private TrafficDots danceDots = null!;
    private Label danceNote = null!;

    internal void DancerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + DanceTexts.DancerHint;
    }

    private void SetupDance()
    {
        danceHud = new PanelContainer
        {
            Name = "DanceHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("9a3a6a", .9f);
        danceHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(danceHud);
        danceHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        danceHud.OffsetLeft = 32;
        danceHud.OffsetRight = 32 + 460;
        danceHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        danceHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        danceHudLesson = new DancePicture
        {
            Name = "DanceHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(danceHudLesson);
        danceHudWanted = new DancePicture
        {
            Name = "DanceHudWanted",
            CustomMinimumSize = new(300, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(danceHudWanted);
        danceDots = new TrafficDots { Name = "DanceDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(danceDots);
        danceNote = HudLabel("DanceNote", 19);
        danceNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        danceNote.CustomMinimumSize = new(360, 0);
        column.AddChild(danceNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now, a ring for each of the <paramref name="goal"/> tasks with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void DanceHud(bool visible, DancePictureKind? lesson, DanceSketch? wanted, int done, int goal, string note)
    {
        danceHud.Visible = visible && !modal.Visible;
        if (!danceHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        danceHud.OffsetTop = top;
        danceHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            danceHudLesson.Kind = shown;
        danceHudWanted.Visible = wanted != null;
        if (wanted != null)
            danceHudWanted.Sketch = wanted;
        danceDots.Visible = lesson != null && goal > 0;
        danceDots.Show(done, goal);
        danceNote.Text = note;
        danceNote.Visible = note != "";
        danceHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool DanceHudShown => danceHud.Visible;

    internal string DanceHudNote => danceHud.Visible ? danceNote.Text : "";

    internal DancePictureKind? DanceHudWanted =>
        danceHud.Visible && danceHudWanted.Visible ? danceHudWanted.Kind : null;

    /// <summary>
    /// The dancer's panel: the dance card of eight lessons, each with its picture, its stamp once done and a green check
    /// mark that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and
    /// none has one while the trailer is busy elsewhere. With a full card, a big button begins the free dances. Below, the
    /// stamps that bring the pup.
    /// </summary>
    internal void DancePanel(
        Character dancer,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        CollectorPet? pup,
        bool resettable
    )
    {
        Clear();
        Text(dancer.DisplayName, 30);
        var card = new PanelContainer { Name = "DanceCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("e0609a");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "DanceLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"DanceLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new DancePicture
                {
                    Name = $"DanceStamp{i}",
                    Kind = DancePicture.OfLesson(i),
                    Faded = !open[i] && !stamps[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(92, 92),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            if (!open[i] || !free)
            {
                cell.AddChild(new Control { CustomMinimumSize = new(110, 58) });
                continue;
            }
            int lesson = i;
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddChild(row);
            var go = AcceptButton(
                () => Send(new UiIntent.DanceLesson(lesson)),
                $"DanceStart{i}",
                DanceTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        int freeLesson = (int)DanceLessonKind.Free;
        if (full && open.Length > freeLesson && open[freeLesson] && free)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "DanceFreeRow" };
            content.AddChild(row);
            var button = DanceButton(
                new DanceSketch(DancePictureKind.Free),
                "DanceFree",
                DanceTexts.FreeSpoken,
                () => Send(new UiIntent.DanceLesson(freeLesson)),
                row
            );
            button.CustomMinimumSize = new(140, 100);
            first ??= button;
        }
        PetGoal(pup, new DancePicture { Kind = DancePictureKind.Card });
        CardResetButton(LessonCard.Dance, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }

    /// <summary>
    /// The panel of the pup's strip: the floor from above as the car sees it from the gate, with the pup, which way it
    /// looks, the flower and the pots; the strip of cards tapped in with an empty frame for each place left; the three
    /// cards to tap (straight on, the heart, the pencil); a card taken back, and the green "go".
    /// </summary>
    internal void DanceStrip(Character dancer, DanceStripView view)
    {
        Clear();
        Text(dancer.DisplayName, 26);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "DanceStripRow" };
        row.AddThemeConstantOverride("separation", 24);
        content.AddChild(row);
        row.AddChild(
            new DancePicture
            {
                Name = "DanceFloor",
                Sketch = view.Floor,
                CustomMinimumSize = new(300, 300),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 16);
        row.AddChild(column);
        column.AddChild(
            new DancePicture
            {
                Name = "DanceStripCards",
                Sketch = new DanceSketch(DancePictureKind.Strip)
                {
                    Cards = view.Cards,
                    Slots = view.Slots,
                    Done = -1,
                },
                CustomMinimumSize = new(520, 110),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var cards = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "DanceCards" };
        cards.AddThemeConstantOverride("separation", 18);
        column.AddChild(cards);
        Button? first = null;
        foreach (var card in new[] { DanceCard.Heart, DanceCard.Forward, DanceCard.Pencil })
        {
            int value = (int)card;
            var button = DanceButton(
                new DanceSketch(DancePictureKind.OneCard) { Card = card },
                $"DanceCard{card}",
                DanceTexts.CardSpokenName(card),
                () => Send(new UiIntent.DanceCard(value)),
                cards
            );
            button.CustomMinimumSize = new(96, 120);
            button.Disabled = view.Cards.Length >= view.Slots;
            first ??= button;
        }
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "DanceActions" };
        actions.AddThemeConstantOverride("separation", 24);
        column.AddChild(actions);
        var undo = DanceButton(
            new DanceSketch(DancePictureKind.Undo),
            "DanceCardBack",
            DanceTexts.BackSpoken,
            () => Send(new UiIntent.DanceCardBack()),
            actions
        );
        undo.CustomMinimumSize = new(96, 80);
        undo.Disabled = view.Cards.Length == 0;
        var go = DanceButton(
            new DanceSketch(DancePictureKind.Go),
            "DanceGo",
            DanceTexts.GoSpoken,
            () => Send(new UiIntent.DanceGo()),
            actions
        );
        go.CustomMinimumSize = new(120, 80);
        go.Disabled = view.Cards.Length == 0;
        var back = BackButton();
        (view.Cards.Length > 0 && view.Cards.Length >= view.Slots ? go : first ?? back).GrabFocus();
    }

    /// <summary>The cards of the strip shown, for the checks.</summary>
    internal IReadOnlyList<DanceCard> DanceStripShown =>
        modal.Visible && content.FindChild("DanceStripCards", true, false) is DancePicture strip
            ? strip.Sketch.Cards
            : System.Array.Empty<DanceCard>();

    /// <summary>A button that is a picture of the dance meadow, read aloud with <paramref name="spoken"/>.</summary>
    private Button DanceButton(DanceSketch sketch, string name, string spoken, System.Action action, Container parent)
    {
        var button = Button("", action, parent, narrate: false);
        button.Name = name;
        button.AccessibilityName = spoken;
        button.TooltipText = spoken;
        NarrateHighlight(button, () => spoken);
        var picture = new DancePicture { Sketch = sketch, MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return button;
    }
}
