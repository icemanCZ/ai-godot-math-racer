using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The cat clockmaker's clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>): his panel, the clockmaker's card with a picture and
/// a stamp for each of the seven lessons and a green check mark under each lesson that is open, the sun and the moon that
/// set the valley's time once the card is full; and the corner panel of a lesson, with its picture, the hour wanted as a
/// dial or a number with its dots, a ring for each hour to set and a note. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer clockHud = null!;
    private ClockPicture clockHudLesson = null!;
    private ClockPicture clockHudWanted = null!;
    private TrafficDots clockDots = null!;
    private Label clockNote = null!;

    internal void ClockmakerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + OutlandTexts.ClockmakerHint;
    }

    private void SetupClockTower()
    {
        clockHud = new PanelContainer
        {
            Name = "ClockHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("5a3d24", .92f);
        clockHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(clockHud);
        clockHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        clockHud.OffsetLeft = 32;
        clockHud.OffsetRight = 32 + 400;
        clockHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        clockHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        clockHudLesson = new ClockPicture
        {
            Name = "ClockHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(clockHudLesson);
        clockHudWanted = new ClockPicture
        {
            Name = "ClockHudWanted",
            CustomMinimumSize = new(96, 96),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(clockHudWanted);
        clockDots = new TrafficDots { Name = "ClockDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(clockDots);
        clockNote = HudLabel("ClockNote", 19);
        clockNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        clockNote.CustomMinimumSize = new(320, 0);
        column.AddChild(clockNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now (<paramref name="wanted"/> with its hour or scene; none when null), a ring for each of the
    /// <paramref name="goal"/> hours with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void ClockHud(
        bool visible,
        ClockPictureKind? lesson,
        ClockPictureKind? wanted,
        int hour,
        DayActivity scene,
        int done,
        int goal,
        string note
    )
    {
        clockHud.Visible = visible && !modal.Visible;
        if (!clockHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        clockHud.OffsetTop = top;
        clockHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            clockHudLesson.Kind = shown;
        clockHudWanted.Visible = wanted != null;
        if (wanted is { } want)
        {
            clockHudWanted.Kind = want;
            clockHudWanted.Hour = hour;
            clockHudWanted.Activity = scene;
        }
        clockDots.Visible = lesson != null && goal > 0;
        clockDots.Show(done, goal);
        clockNote.Text = note;
        clockNote.Visible = note != "";
        clockHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool ClockHudShown => clockHud.Visible;

    internal string ClockHudNote => clockHud.Visible ? clockNote.Text : "";

    internal ClockPictureKind? ClockHudWanted =>
        clockHud.Visible && clockHudWanted.Visible ? clockHudWanted.Kind : null;

    /// <summary>
    /// The clockmaker's panel: the card of seven lessons, each with its picture, its stamp once done and a green check
    /// mark that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and
    /// none has one while the trailer is busy elsewhere. With a full card, the sun and the moon set the valley's time.
    /// Below, the stamps that bring the cuckoo.
    /// </summary>
    internal void ClockPanel(
        Character cat,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        CollectorPet? cuckoo,
        bool resettable
    )
    {
        Clear();
        Text(cat.DisplayName, 30);
        var card = new PanelContainer { Name = "ClockCard" };
        var frame = Style("fbf0d4", 18);
        frame.BorderColor = new Color("8a5a2b");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "ClockLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"ClockLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new ClockPicture
                {
                    Name = $"ClockStamp{i}",
                    Kind = ClockPicture.OfLesson(i),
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
                () => Send(new UiIntent.ClockLesson(lesson)),
                $"ClockStart{i}",
                OutlandTexts.ClockLessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        if (full && free)
        {
            var times = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "ClockSetTime" };
            times.AddThemeConstantOverride("separation", 24);
            content.AddChild(times);
            foreach (bool night in new[] { false, true })
            {
                bool moon = night;
                var button = Button("", () => Send(new UiIntent.ClockSetTime(moon)), times);
                button.Name = night ? "ClockSetNight" : "ClockSetDay";
                button.CustomMinimumSize = new(120, 100);
                button.AccessibilityName = night ? OutlandTexts.ClockSetNightSpoken : OutlandTexts.ClockSetDaySpoken;
                button.TooltipText = button.AccessibilityName;
                var picture = new ClockPicture
                {
                    Kind = night ? ClockPictureKind.Moon : ClockPictureKind.Sun,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                button.AddChild(picture);
                picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            }
        }
        PetGoal(cuckoo, new ClockPicture { Kind = ClockPictureKind.Card });
        CardResetButton(LessonCard.Clock, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
