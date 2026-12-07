using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The raccoon dustman's collection yard (<c>docs/RECYCLING_PLAN.md</c>): his panel, the eco card with a container and
/// two stamps for each of the seven kinds (the second row under its tarp until it opens), the cup of the big clean-up and
/// a green check mark for the run or the clean-up; and the corner panel of a run, with the pictures of what the trailer
/// carries and, after a mistake, the colour where it belongs. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer recyclingHud = null!;
    private HBoxContainer recyclingThings = null!;
    private Label recyclingNote = null!;
    private (WasteKind, int)[] recyclingShown = System.Array.Empty<(WasteKind, int)>();
    private bool recyclingHintShown;

    internal void RecyclerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + OutlandTexts.RecyclerHint;
    }

    private void SetupRecycling()
    {
        recyclingHud = new PanelContainer
        {
            Name = "RecyclingHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("3b5f3a", .92f);
        recyclingHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(recyclingHud);
        recyclingHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        recyclingHud.OffsetLeft = 32;
        recyclingHud.OffsetRight = 32 + 400;
        recyclingHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        recyclingHud.AddChild(column);
        recyclingThings = new HBoxContainer { Name = "RecyclingThings", MouseFilter = Control.MouseFilterEnum.Ignore };
        recyclingThings.AddThemeConstantOverride("separation", 10);
        column.AddChild(recyclingThings);
        recyclingNote = HudLabel("RecyclingNote", 19);
        recyclingNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        recyclingNote.CustomMinimumSize = new(320, 0);
        column.AddChild(recyclingNote);
    }

    /// <summary>
    /// The corner panel of a run (none for a note alone): a picture of each thing on the trailer and, with
    /// <paramref name="hint"/> after a mistake, the container of its colour beside it; and a note.
    /// </summary>
    internal void RecyclingHud(bool visible, (WasteKind Kind, int Item)[] things, bool hint, string note)
    {
        recyclingHud.Visible = visible && !modal.Visible;
        if (!recyclingHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        recyclingHud.OffsetTop = top;
        if (!SameThings(things) || hint != recyclingHintShown)
        {
            recyclingShown = things;
            recyclingHintShown = hint;
            foreach (var child in recyclingThings.GetChildren())
                child.QueueFree();
            foreach (var (kind, item) in things)
            {
                var pair = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                recyclingThings.AddChild(pair);
                pair.AddChild(
                    new WastePicture
                    {
                        Name = $"RecyclingThing{kind}",
                        Kind = WastePictureKind.Thing,
                        Waste = kind,
                        Item = item,
                        CustomMinimumSize = new(68, 68),
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                    }
                );
                if (hint)
                    pair.AddChild(
                        new WastePicture
                        {
                            Name = $"RecyclingHint{kind}",
                            Kind = WastePictureKind.Container,
                            Waste = kind,
                            CustomMinimumSize = new(68, 52),
                            MouseFilter = Control.MouseFilterEnum.Ignore,
                        }
                    );
            }
        }
        recyclingThings.Visible = things.Length > 0;
        recyclingNote.Text = note;
        recyclingNote.Visible = note != "";
        recyclingHud.AccessibilityName = note;
    }

    private bool SameThings((WasteKind, int)[] things)
    {
        if (things.Length != recyclingShown.Length)
            return false;
        for (int i = 0; i < things.Length; i++)
            if (things[i] != recyclingShown[i])
                return false;
        return true;
    }

    /// <summary>Whether the corner panel of the run shows, and its note, for the checks.</summary>
    internal bool RecyclingHudShown => recyclingHud.Visible;

    internal string RecyclingHudNote => recyclingHud.Visible ? recyclingNote.Text : "";

    /// <summary>The pictures of the things on the trailer that the corner panel shows, for the checks.</summary>
    internal int RecyclingHudThings => recyclingHud.Visible ? recyclingShown.Length : 0;

    /// <summary>
    /// The raccoon's panel: the eco card, seven columns of a container and its two stamps in the order of
    /// <see cref="WasteKind"/> (the second row's under the tarp until it opens), the cup of the big clean-up, and a green
    /// check mark that begins the run (<paramref name="canRun"/>) or the big clean-up (<paramref name="canCleanup"/>).
    /// Below, the stamps that bring the cub.
    /// </summary>
    internal void RecyclingPanel(
        Character raccoon,
        bool[] cleared,
        bool[] firstTry,
        bool cup,
        bool rowTwoOpen,
        bool canRun,
        bool canCleanup,
        CollectorPet? cub
    )
    {
        Clear();
        Text(raccoon.DisplayName, 30);
        var card = new PanelContainer { Name = "RecyclingCard" };
        var frame = Style("e3f1dc", 18);
        frame.BorderColor = new Color("3f7a4a");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        frame.ContentMarginLeft = frame.ContentMarginRight = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var columns = new HBoxContainer { Name = "RecyclingColumns" };
        columns.AddThemeConstantOverride("separation", 12);
        card.AddChild(columns);
        foreach (var spec in RecyclingPlans.Kinds)
        {
            bool open = rowTwoOpen || !RecyclingPlans.InRowTwo(spec.Kind);
            var column = new VBoxContainer { Name = $"RecyclingKind{spec.Kind}" };
            column.AddThemeConstantOverride("separation", 4);
            columns.AddChild(column);
            int stamps = 0;
            column.AddChild(
                new WastePicture
                {
                    Name = $"RecyclingContainer{spec.Kind}",
                    Kind = open ? WastePictureKind.Container : WastePictureKind.Covered,
                    Waste = spec.Kind,
                    CustomMinimumSize = new(72, 66),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            foreach (int pile in RecyclingPlans.PilesOf(spec.Kind))
            {
                stamps += cleared[pile] ? 1 : 0;
                column.AddChild(
                    new WastePicture
                    {
                        Name = $"RecyclingStamp{pile}",
                        Kind = WastePictureKind.Stamp,
                        Waste = spec.Kind,
                        Done = cleared[pile],
                        Star = cleared[pile] && firstTry[pile],
                        CustomMinimumSize = new(72, 44),
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                        Modulate = open ? Colors.White : new Color(1, 1, 1, .35f),
                    }
                );
            }
            column.AccessibilityName = OutlandTexts.RecyclingColumnSpoken(spec.Name, stamps);
        }
        var bottom = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "RecyclingBottom" };
        bottom.AddThemeConstantOverride("separation", 24);
        content.AddChild(bottom);
        bottom.AddChild(
            new WastePicture
            {
                Name = "RecyclingCup",
                Kind = WastePictureKind.Cup,
                Done = cup,
                CustomMinimumSize = new(86, 86),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        Button? go = null;
        if (canRun)
            go = AcceptButton(
                () => Send(new UiIntent.RecyclingStart()),
                "RecyclingStart",
                OutlandTexts.RecyclingStart,
                bottom
            );
        else if (canCleanup)
            go = AcceptButton(
                () => Send(new UiIntent.RecyclingCleanup()),
                "RecyclingCleanupStart",
                OutlandTexts.RecyclingCleanupStart,
                bottom
            );
        if (go != null)
            go.CustomMinimumSize = new(110, 58);
        PetGoal(cub, new WastePicture { Kind = WastePictureKind.Container, Waste = WasteKind.Glass });
        var back = BackButton();
        (go ?? back).GrabFocus();
    }
}
