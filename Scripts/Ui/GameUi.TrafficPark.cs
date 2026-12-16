using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The stork warden's traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>): his panel, the driving licence with a picture and
/// a stamp for each of the six lessons and a green check mark under each lesson that is open; and the corner panel of a
/// lesson, with its sign, a ring for each time its rule must be kept, the speedometer from the snail to the hare, the hand
/// with an arrow after a wrong turn and a note. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer trafficHud = null!;
    private TrafficPicture trafficSign = null!;
    private TrafficRule? trafficSignShown;
    private TrafficDots trafficDots = null!;
    private TrafficDial trafficDial = null!;
    private TrafficPicture trafficHand = null!;
    private Label trafficNote = null!;

    internal void TrafficWardenHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + OutlandTexts.TrafficWardenHint;
    }

    private void SetupTrafficPark()
    {
        trafficHud = new PanelContainer
        {
            Name = "TrafficHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("3b5f3a", .92f);
        trafficHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(trafficHud);
        trafficHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        trafficHud.OffsetLeft = 32;
        trafficHud.OffsetRight = 32 + 400;
        trafficHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        trafficHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        trafficSign = new TrafficPicture
        {
            Name = "TrafficSign",
            CustomMinimumSize = new(72, 72),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(trafficSign);
        trafficDots = new TrafficDots
        {
            Name = "TrafficDots",
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(trafficDots);
        var tools = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        tools.AddThemeConstantOverride("separation", 14);
        column.AddChild(tools);
        trafficDial = new TrafficDial
        {
            Name = "TrafficDial",
            CustomMinimumSize = new(150, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        tools.AddChild(trafficDial);
        trafficHand = new TrafficPicture
        {
            Name = "TrafficHand",
            CustomMinimumSize = new(110, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        tools.AddChild(trafficHand);
        trafficNote = HudLabel("TrafficNote", 19);
        trafficNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        trafficNote.CustomMinimumSize = new(320, 0);
        column.AddChild(trafficNote);
    }

    /// <summary>
    /// The corner panel of a lesson (none for a note alone): the sign of <paramref name="rule"/>, a ring for each of the
    /// <paramref name="goal"/> times its rule must be kept, the speedometer at <paramref name="speed"/> (its green part
    /// glowing in the street of the nursery, <paramref name="slow"/>), the hand of <paramref name="hint"/> after a wrong
    /// turn and a note.
    /// </summary>
    internal void TrafficParkHud(
        bool visible,
        TrafficRule? rule,
        int kept,
        int goal,
        float speed,
        bool slow,
        TrafficMove? hint,
        string note
    )
    {
        trafficHud.Visible = visible && !modal.Visible;
        if (!trafficHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        trafficHud.OffsetTop = top;
        if (rule != trafficSignShown)
        {
            trafficSignShown = rule;
            if (rule is { } shown)
            {
                trafficSign.Kind = TrafficPicture.OfLesson((int)shown);
                trafficSign.QueueRedraw();
            }
        }
        trafficSign.Visible = rule != null;
        trafficDots.Visible = rule != null;
        trafficDots.Show(kept, goal);
        trafficDial.Visible = rule is TrafficRule.Slow or TrafficRule.Final;
        trafficDial.Show(speed, slow);
        trafficHand.Visible = hint != null;
        if (hint is { } move && trafficHand.Kind != TrafficPicture.OfMove(move))
        {
            trafficHand.Kind = TrafficPicture.OfMove(move);
            trafficHand.QueueRedraw();
        }
        trafficNote.Text = note;
        trafficNote.Visible = note != "";
        trafficHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note, for the checks.</summary>
    internal bool TrafficHudShown => trafficHud.Visible;

    internal string TrafficHudNote => trafficHud.Visible ? trafficNote.Text : "";

    /// <summary>
    /// The warden's panel: the driving licence, a card of six lessons, each with its picture, its stamp once done and a
    /// green check mark that begins it while it is open (read aloud with its name); a lesson not open yet is pale and
    /// has none, and none has one while the car pulls a trailer. Below, the stamps that bring the snail.
    /// </summary>
    internal void TrafficParkPanel(
        Character warden,
        bool[] stamps,
        bool[] open,
        bool free,
        CollectorPet? snail,
        bool resettable
    )
    {
        Clear();
        Text(warden.DisplayName, 30);
        var card = new PanelContainer { Name = "TrafficLicence" };
        var frame = Style("f3d9e6", 18);
        frame.BorderColor = new Color("b04a7a");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 3, Name = "TrafficLessons" };
        grid.AddThemeConstantOverride("h_separation", 26);
        grid.AddThemeConstantOverride("v_separation", 12);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"TrafficLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new TrafficPicture
                {
                    Name = $"TrafficStamp{i}",
                    Kind = TrafficPicture.OfLesson(i),
                    Faded = !open[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(96, 96),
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
                () => Send(new UiIntent.TrafficLesson(lesson)),
                $"TrafficStart{i}",
                OutlandTexts.TrafficLessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        PetGoal(snail, new TrafficPicture { Kind = TrafficPictureKind.Licence });
        CardResetButton(LessonCard.TrafficPark, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
