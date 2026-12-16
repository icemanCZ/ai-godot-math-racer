using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The giraffe's shape yard (<c>docs/SHAPES_PLAN.md</c>): her panel, the little builder's card with a picture and a stamp
/// for each of the eight lessons and a green check mark under each lesson that is open, and with a full card the free
/// building; and the corner panel of a lesson, with its picture, what it wants now, a ring for each task and a note.
/// Nothing of it needs reading but the numbers of a plan.
/// </summary>
public partial class GameUi
{
    private PanelContainer shapesHud = null!;
    private ShapePicture shapesHudLesson = null!;
    private ShapePicture shapesHudWanted = null!;
    private TrafficDots shapesDots = null!;
    private Label shapesNote = null!;

    internal void CraneHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + ShapeTexts.CraneHint;
    }

    private void SetupShapes()
    {
        shapesHud = new PanelContainer
        {
            Name = "ShapesHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("8a5a1c", .9f);
        shapesHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(shapesHud);
        shapesHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        shapesHud.OffsetLeft = 32;
        shapesHud.OffsetRight = 32 + 420;
        shapesHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        shapesHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        shapesHudLesson = new ShapePicture
        {
            Name = "ShapesHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(shapesHudLesson);
        shapesHudWanted = new ShapePicture
        {
            Name = "ShapesHudWanted",
            CustomMinimumSize = new(220, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(shapesHudWanted);
        shapesDots = new TrafficDots { Name = "ShapesDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(shapesDots);
        shapesNote = HudLabel("ShapesNote", 19);
        shapesNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        shapesNote.CustomMinimumSize = new(340, 0);
        column.AddChild(shapesNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now (none when <paramref name="wanted"/> is null), a ring for each of the <paramref name="goal"/> tasks
    /// with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void ShapesHud(
        bool visible,
        ShapePictureKind? lesson,
        ShapeSketch? wanted,
        int done,
        int goal,
        string note
    )
    {
        shapesHud.Visible = visible && !modal.Visible;
        if (!shapesHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        shapesHud.OffsetTop = top;
        shapesHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            shapesHudLesson.Kind = shown;
        shapesHudWanted.Visible = wanted != null;
        if (wanted != null)
            shapesHudWanted.Sketch = wanted;
        shapesDots.Visible = lesson != null && goal > 0;
        shapesDots.Show(done, goal);
        shapesNote.Text = note;
        shapesNote.Visible = note != "";
        shapesHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool ShapesHudShown => shapesHud.Visible;

    internal string ShapesHudNote => shapesHud.Visible ? shapesNote.Text : "";

    internal ShapePictureKind? ShapesHudWanted =>
        shapesHud.Visible && shapesHudWanted.Visible ? shapesHudWanted.Kind : null;

    /// <summary>
    /// The giraffe's panel: the card of eight lessons, each with its picture, its stamp once done and a green check mark
    /// that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and none
    /// has one while the trailer is busy elsewhere. With a full card, a big button begins the free building. Below, the
    /// stamps that bring the calf.
    /// </summary>
    internal void ShapesPanel(
        Character giraffe,
        bool[] stamps,
        bool[] open,
        bool free,
        CollectorPet? calf,
        bool resettable
    )
    {
        Clear();
        Text(giraffe.DisplayName, 30);
        var card = new PanelContainer { Name = "ShapesCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("e0a028");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "ShapesLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"ShapesLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new ShapePicture
                {
                    Name = $"ShapesStamp{i}",
                    Kind = ShapePicture.OfLesson(i),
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
                () => Send(new UiIntent.ShapesLesson(lesson)),
                $"ShapesStart{i}",
                ShapeTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        int freeLesson = (int)ShapeLessonKind.Free;
        if (open.Length > freeLesson && open[freeLesson] && free)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "ShapesFreeRow" };
            content.AddChild(row);
            var button = Button("", () => Send(new UiIntent.ShapesLesson(freeLesson)), row);
            button.Name = "ShapesFree";
            button.CustomMinimumSize = new(140, 100);
            button.AccessibilityName = ShapeTexts.FreeSpoken;
            button.TooltipText = button.AccessibilityName;
            var picture = new ShapePicture
            {
                Kind = ShapePictureKind.Free,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            first ??= button;
        }
        PetGoal(calf, new ShapePicture { Kind = ShapePictureKind.Card });
        CardResetButton(LessonCard.Shapes, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
