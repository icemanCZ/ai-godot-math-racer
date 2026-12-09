using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): the referee's panel with the matches played and a green
/// check mark that begins a match, and the panel of a match at the top in the middle, over both halves of the divided
/// screen, with the score in the cars' colours and a note.
/// </summary>
public partial class GameUi
{
    private PanelContainer footballHud = null!;
    private FootballPicture footballScore = null!;
    private Label footballNote = null!;

    internal void RefereeHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + FootballTexts.RefereeHint;
    }

    private void SetupFootball()
    {
        footballHud = new PanelContainer
        {
            Name = "FootballHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("8a2a24", .9f);
        footballHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(footballHud);
        footballHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        footballHud.OffsetLeft = -230;
        footballHud.OffsetRight = 230;
        footballHud.OffsetTop = 16;
        footballHud.GrowHorizontal = Control.GrowDirection.Both;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        footballHud.AddChild(column);
        footballScore = new FootballPicture
        {
            Name = "FootballScore",
            CustomMinimumSize = new(420, 110),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        column.AddChild(footballScore);
        footballNote = HudLabel("FootballNote", 19);
        footballNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        footballNote.HorizontalAlignment = HorizontalAlignment.Center;
        footballNote.CustomMinimumSize = new(420, 0);
        column.AddChild(footballNote);
    }

    /// <summary>The panel of a match (a note alone when <paramref name="score"/> is null): the score and a note.</summary>
    internal void FootballHud(bool visible, (int First, int Second)? score, string note)
    {
        footballHud.Visible = visible && !modal.Visible;
        if (!footballHud.Visible)
            return;
        footballScore.Visible = score != null;
        if (score != null && footballScore.Score != score)
            footballScore.Score = score;
        footballNote.Text = note;
        footballNote.Visible = note != "";
        footballHud.AccessibilityName = note;
    }

    /// <summary>Whether the panel of the match shows, and its note, for the checks.</summary>
    internal bool FootballHudShown => footballHud.Visible;

    internal string FootballHudNote => footballHud.Visible ? footballNote.Text : "";

    /// <summary>
    /// The referee's panel: a ball, the matches played and the last result, and a green check mark that begins a match
    /// while two play and nothing else is on. Below, the match that brings the chick.
    /// </summary>
    internal void FootballPanel(Character referee, string played, bool startable, CollectorPet? pet)
    {
        Clear();
        Text(referee.DisplayName, 30);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(
            new FootballPicture
            {
                Name = "FootballBall",
                CustomMinimumSize = new(110, 110),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        Text(FootballTexts.PanelTitle, 24);
        Text(played, 20);
        Button? start = null;
        if (startable)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            content.AddChild(row);
            start = AcceptButton(
                () => Send(new UiIntent.FootballStart()),
                "FootballStart",
                FootballTexts.StartButton,
                row
            );
            start.CustomMinimumSize = new(130, 64);
        }
        PetGoal(pet, new FootballPicture());
        var back = BackButton();
        (start ?? back).GrabFocus();
    }
}
