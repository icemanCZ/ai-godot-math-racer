using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The garden maze for two (<c>docs/MAZE_PLAN.md</c>): the goat gardener's panel, the card of three gardens with a
/// picture and a stamp for each and a green check mark under each garden that is open, and with a full card the free
/// garden; and the panel of a garden at the top in the middle, over both halves of the divided screen, with the gate
/// that waits, a ring for each gate and a note.
/// </summary>
public partial class GameUi
{
    private PanelContainer mazeHud = null!;
    private MazePicture mazeHudGate = null!;
    private TrafficDots mazeDots = null!;
    private Label mazeNote = null!;

    internal void MazeGardenerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + MazeTexts.GardenerHint;
    }

    private void SetupMaze()
    {
        mazeHud = new PanelContainer
        {
            Name = "MazeHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("8a2a24", .9f);
        mazeHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(mazeHud);
        mazeHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        mazeHud.OffsetLeft = -230;
        mazeHud.OffsetRight = 230;
        mazeHud.OffsetTop = 16;
        mazeHud.GrowHorizontal = Control.GrowDirection.Both;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        mazeHud.AddChild(column);
        mazeHudGate = new MazePicture
        {
            Name = "MazeHudGate",
            CustomMinimumSize = new(420, 110),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        column.AddChild(mazeHudGate);
        mazeDots = new TrafficDots { Name = "MazeDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(mazeDots);
        mazeNote = HudLabel("MazeNote", 19);
        mazeNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        mazeNote.HorizontalAlignment = HorizontalAlignment.Center;
        mazeNote.CustomMinimumSize = new(420, 0);
        column.AddChild(mazeNote);
    }

    /// <summary>
    /// The panel of a garden (a note alone when nothing is under way): the gate that waits (none once all are open), a
    /// ring for each of the <paramref name="goal"/> gates with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void MazeHud(bool visible, MazeSketch? gate, int done, int goal, string note)
    {
        mazeHud.Visible = visible && !modal.Visible;
        if (!mazeHud.Visible)
            return;
        mazeHudGate.Visible = gate != null;
        if (gate != null && mazeHudGate.Sketch != gate)
            mazeHudGate.Sketch = gate;
        mazeDots.Visible = goal > 0;
        mazeDots.Show(done, goal);
        mazeNote.Text = note;
        mazeNote.Visible = note != "";
        mazeHud.AccessibilityName = note;
    }

    /// <summary>Whether the panel of the garden shows, and its note, for the checks.</summary>
    internal bool MazeHudShown => mazeHud.Visible;

    internal string MazeHudNote => mazeHud.Visible ? mazeNote.Text : "";

    /// <summary>
    /// The gardener's panel: the card of three gardens, each with its picture, its stamp once done and a green check mark
    /// that begins it while it is open and two play (read aloud with its name); a garden not open yet is pale and has
    /// none. With a full card, a big button begins the free garden. Below, the stamps that bring the goat kid.
    /// </summary>
    internal void MazePanel(
        Character gardener,
        bool[] stamps,
        bool[] open,
        bool startable,
        CollectorPet? pet,
        bool resettable
    )
    {
        Clear();
        Text(gardener.DisplayName, 30);
        var card = new PanelContainer { Name = "MazeCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color(MazePlans.Red);
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var row = new HBoxContainer { Name = "MazeGardens", Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 26);
        card.AddChild(row);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"MazeGarden{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            row.AddChild(cell);
            cell.AddChild(
                new MazePicture
                {
                    Name = $"MazeStamp{i}",
                    Garden = i,
                    Faded = !open[i] && !stamps[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(110, 110),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            if (!open[i] || !startable)
            {
                cell.AddChild(new Control { CustomMinimumSize = new(110, 58) });
                continue;
            }
            int garden = i;
            var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddChild(buttons);
            var go = AcceptButton(
                () => Send(new UiIntent.MazeGarden(garden)),
                $"MazeStart{i}",
                MazeTexts.GardenSpoken((MazeGardenKind)i, stamps[i]),
                buttons
            );
            go.CustomMinimumSize = new(110, 58);
            // The first garden without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        int free = (int)MazeGardenKind.Free;
        if (open.Length > free && open[free] && startable)
        {
            var freeRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "MazeFreeRow" };
            content.AddChild(freeRow);
            var button = Button("", () => Send(new UiIntent.MazeGarden(free)), freeRow);
            button.Name = "MazeFree";
            button.CustomMinimumSize = new(140, 100);
            button.AccessibilityName = MazeTexts.FreeSpoken;
            button.TooltipText = button.AccessibilityName;
            var picture = new MazePicture { Garden = free, MouseFilter = Control.MouseFilterEnum.Ignore };
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            first ??= button;
        }
        PetGoal(pet, new MazePicture { Garden = -1 });
        CardResetButton(LessonCard.Maze, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
