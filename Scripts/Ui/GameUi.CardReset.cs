using Godot;
using MathRacer.App;

namespace MathRacer.Ui;

public partial class GameUi
{
    /// <summary>
    /// The round arrow at the foot of a character's panel of lessons, which begins the card of stamps again so that the
    /// lessons can be driven for their stamps once more. It shows only when the game offers it (a stamp on the card and
    /// no lesson under way) and asks first (<see cref="ConfirmCardReset"/>). The panel gives the focus to a lesson.
    /// </summary>
    private void CardResetButton(LessonCard card, bool offered)
    {
        if (!offered)
            return;
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, Name = "CardResetRow" };
        content.AddChild(row);
        var button = Button("", () => Send(new UiIntent.ResetCard(card)), row);
        button.Name = "CardReset";
        button.CustomMinimumSize = new(96, 70);
        button.AccessibilityName = Texts.ZacitZnovuTlacitko;
        button.TooltipText = Texts.ZacitZnovuTlacitko;
        var picture = new DeliveryPicture { Icon = "again", MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    /// <summary>
    /// Whether the card is begun again: the round arrow, the question read aloud, the green check mark that begins it
    /// and the red X, which has the focus and goes back to the panel with the card as it was.
    /// </summary>
    internal void ConfirmCardReset(LessonCard card, string name, string question)
    {
        Clear();
        Text(name, 30);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(
            new DeliveryPicture
            {
                Icon = "again",
                CustomMinimumSize = new(150, 125),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var words = new Label
        {
            Text = question,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(520, 0),
        };
        words.AddThemeFontSizeOverride("font_size", 22);
        content.AddChild(words);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 40);
        content.AddChild(row);
        AcceptButton(() => Send(new UiIntent.ConfirmResetCard(card)), "CardResetYes", Texts.ZacitZnovuAno, row);
        var keep = IconButton("cross", () => Send(new UiIntent.KeepCard(card)), "CardResetNo", row);
        keep.AccessibilityName = Texts.Zpet;
        keep.GrabFocus();
        Send(new UiIntent.Speak(question));
    }
}
