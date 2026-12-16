using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>): their panel, the card for two with a picture and a stamp for each
/// of the six lessons and a green check mark under each lesson that is open, and with a full card the free play; and the
/// panel of a lesson at the top in the middle, over both halves of the divided screen, with the round, a ring for each
/// round and a note.
/// </summary>
public partial class GameUi
{
    private PanelContainer duoHud = null!;
    private DuoPicture duoHudRound = null!;
    private TrafficDots duoDots = null!;
    private Label duoNote = null!;

    internal void AntsHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + DuoTexts.AntsHint;
    }

    private void SetupDuo()
    {
        duoHud = new PanelContainer
        {
            Name = "DuoHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("8a2a24", .9f);
        duoHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(duoHud);
        duoHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        duoHud.OffsetLeft = -230;
        duoHud.OffsetRight = 230;
        duoHud.OffsetTop = 16;
        duoHud.GrowHorizontal = Control.GrowDirection.Both;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        duoHud.AddChild(column);
        duoHudRound = new DuoPicture
        {
            Name = "DuoHudRound",
            CustomMinimumSize = new(420, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        column.AddChild(duoHudRound);
        duoDots = new TrafficDots { Name = "DuoDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(duoDots);
        duoNote = HudLabel("DuoNote", 19);
        duoNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        duoNote.HorizontalAlignment = HorizontalAlignment.Center;
        duoNote.CustomMinimumSize = new(420, 0);
        column.AddChild(duoNote);
    }

    /// <summary>
    /// The panel of a lesson for two (a note alone when <paramref name="round"/> is null): the round, a ring for each of
    /// the <paramref name="goal"/> rounds with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void DuoHud(bool visible, DuoSketch? round, int done, int goal, string note)
    {
        duoHud.Visible = visible && !modal.Visible;
        if (!duoHud.Visible)
            return;
        duoHudRound.Visible = round != null;
        if (round != null)
            duoHudRound.Sketch = round;
        duoDots.Visible = round != null && goal > 0;
        duoDots.Show(done, goal);
        duoNote.Text = note;
        duoNote.Visible = note != "";
        duoHud.AccessibilityName = note;
    }

    /// <summary>Whether the panel of the lesson shows, and its note, for the checks.</summary>
    internal bool DuoHudShown => duoHud.Visible;

    internal string DuoHudNote => duoHud.Visible ? duoNote.Text : "";

    /// <summary>
    /// The ants' panel: the card of six lessons, each with its picture, its stamp once done and a green check mark that
    /// begins it while it is open and two play (read aloud with its name); a lesson not open yet is pale and has none.
    /// With a full card, a big button begins the free play. Below, the stamps that bring the little ant.
    /// </summary>
    internal void DuoPanel(
        Character ants,
        bool[] stamps,
        bool[] open,
        bool startable,
        CollectorPet? pet,
        bool resettable
    )
    {
        Clear();
        Text(ants.DisplayName, 30);
        var card = new PanelContainer { Name = "DuoCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color(DuoPlans.Red);
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 3, Name = "DuoLessons" };
        grid.AddThemeConstantOverride("h_separation", 26);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"DuoLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new DuoPicture
                {
                    Name = $"DuoStamp{i}",
                    Lesson = i,
                    Faded = !open[i] && !stamps[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(96, 96),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            if (!open[i] || !startable)
            {
                cell.AddChild(new Control { CustomMinimumSize = new(110, 58) });
                continue;
            }
            int lesson = i;
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddChild(row);
            var go = AcceptButton(
                () => Send(new UiIntent.DuoLesson(lesson)),
                $"DuoStart{i}",
                DuoTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        int free = (int)DuoLessonKind.Free;
        if (open.Length > free && open[free] && startable)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "DuoFreeRow" };
            content.AddChild(row);
            var button = Button("", () => Send(new UiIntent.DuoLesson(free)), row);
            button.Name = "DuoFree";
            button.CustomMinimumSize = new(140, 100);
            button.AccessibilityName = DuoTexts.FreeSpoken;
            button.TooltipText = button.AccessibilityName;
            var picture = new DuoPicture { Lesson = free, MouseFilter = Control.MouseFilterEnum.Ignore };
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            first ??= button;
        }
        PetGoal(pet, new DuoPicture { Lesson = -1 });
        CardResetButton(LessonCard.Duo, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
