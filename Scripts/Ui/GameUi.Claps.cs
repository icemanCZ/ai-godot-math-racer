using System.Collections.Generic;
using Godot;
using MathRacer.Quizzes;

namespace MathRacer.Ui;

/// <summary>The panel of a word to clap: its picture, which says the word again, and the buttons of one to four claps.</summary>
public partial class GameUi
{
    private void ClapQuestion(ClapChallenge question, IReadOnlySet<int> rejected)
    {
        // The picture is a button: a child who has forgotten the word presses it, or only points at it, to hear it.
        var hear = new Button
        {
            Name = "HearWord",
            CustomMinimumSize = new(250, 160),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            AccessibilityName = question.Word,
            ActionMode = BaseButton.ActionModeEnum.Press,
        };
        hear.AddThemeStyleboxOverride("normal", Style("ffffff", 20));
        hear.AddThemeStyleboxOverride("hover", Style("e2f3e7", 20));
        hear.AddThemeStyleboxOverride("pressed", Style("c4e4d3", 20));
        hear.Pressed += () =>
        {
            GetViewport().SetInputAsHandled();
            Send(new UiIntent.Speak(question.Word));
        };
        content.AddChild(hear);
        var picture = new WordPicture { PictureId = question.PictureId, MouseFilter = Control.MouseFilterEnum.Ignore };
        hear.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var speaker = new SpeakerMark { MouseFilter = Control.MouseFilterEnum.Ignore };
        hear.AddChild(speaker);
        speaker.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        speaker.OffsetLeft = -44;
        speaker.OffsetTop = 6;
        speaker.OffsetRight = -6;
        speaker.OffsetBottom = 44;
        NarrateHighlight(hear, () => question.Word);
        // The word in letters is for a grown-up looking on.
        Text(question.Word, 22);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        content.AddChild(row);
        Button? first = null;
        foreach (int choice in question.Choices)
        {
            int answer = choice;
            var button = Button("", () => Send(new UiIntent.Answer(answer)), row, narrate: false);
            button.Name = $"Answer{answer}";
            button.CustomMinimumSize = new(150, 130);
            button.AccessibilityName = question.Spoken(answer);
            button.Disabled = rejected.Contains(answer);
            button.AddThemeStyleboxOverride("normal", Style("ffffff", 20));
            button.AddThemeStyleboxOverride("hover", Style("e2f3e7", 20));
            button.AddThemeStyleboxOverride("pressed", Style("c4e4d3", 20));
            var claps = new ClapPicture
            {
                Count = answer,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Modulate = button.Disabled ? new Color(1, 1, 1, .3f) : Colors.White,
            };
            button.AddChild(claps);
            claps.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            if (!button.Disabled)
                first ??= button;
        }
        BackButton("LeaveChallenge");
        first?.GrabFocus();
        NarrateAnswerButtons(row, question);
    }
}
