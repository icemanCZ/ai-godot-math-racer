using System.Collections.Generic;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Quizzes;

namespace MathRacer.Ui;

/// <summary>
/// The panel of a question of left and right: what is asked, a button that says the question again, and the pictures to
/// tap. The side asked is shown as on the dance meadow, the heart for the left and the pencil for the right, beside the
/// number of a picture to count to; the girl of <see cref="SideTask.Figure"/> is shown instead, and her answers are the
/// heart and the pencil.
/// </summary>
public partial class GameUi
{
    private void SideQuestion(SideChallenge question, IReadOnlySet<int> rejected)
    {
        string spoken = SideTexts.Question(question);
        bool figure = question.Task == SideTask.Figure;
        // The question is a button: a child who has forgotten it presses it, or only points at it, to hear it again.
        var hear = new Button
        {
            Name = "HearQuestion",
            CustomMinimumSize = figure ? new(250, 220) : new(250, 130),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            AccessibilityName = spoken,
            ActionMode = BaseButton.ActionModeEnum.Press,
        };
        PlainLook(hear);
        hear.Pressed += () =>
        {
            GetViewport().SetInputAsHandled();
            Send(new UiIntent.Speak(spoken));
        };
        content.AddChild(hear);
        Control asked = figure
            ? new SidePicture
            {
                Kind = SidePictureKind.Figure,
                Back = question.Back,
                HeldLeft = question.Left,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
            : AskedSide(question);
        hear.AddChild(asked);
        asked.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var speaker = new SpeakerMark { MouseFilter = Control.MouseFilterEnum.Ignore };
        hear.AddChild(speaker);
        speaker.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        speaker.OffsetLeft = -44;
        speaker.OffsetTop = 6;
        speaker.OffsetRight = -6;
        speaker.OffsetBottom = 44;
        NarrateHighlight(hear, () => spoken);
        // The question in letters is for a grown-up looking on.
        Text(spoken, 22);

        var row = new HBoxContainer { Name = "SideChoices", Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 12);
        content.AddChild(row);
        Vector2 size = question.Task switch
        {
            SideTask.Row => new(128, 118),
            SideTask.Turn => new(160, 160),
            SideTask.Pair => new(180, 180),
            _ => new(170, 140),
        };
        Button? first = null;
        foreach (int choice in question.Choices)
        {
            int answer = choice;
            var button = Button("", () => Send(new UiIntent.Answer(answer)), row, narrate: false);
            button.Name = $"Answer{answer}";
            button.CustomMinimumSize = size;
            button.AccessibilityName = SideTexts.Choice(question, answer);
            button.Disabled = rejected.Contains(answer);
            PlainLook(button);
            var picture = ChoicePicture(question, answer);
            picture.MouseFilter = Control.MouseFilterEnum.Ignore;
            picture.Modulate = button.Disabled ? new Color(1, 1, 1, .3f) : Colors.White;
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            picture.OffsetLeft = picture.OffsetTop = 8;
            picture.OffsetRight = picture.OffsetBottom = -8;
            if (!button.Disabled)
            {
                first ??= button;
                NarrateHighlight(button, () => SideTexts.Choice(question, answer));
            }
        }
        BackButton("LeaveChallenge");
        first?.GrabFocus();
    }

    private void PlainLook(Button button)
    {
        button.AddThemeStyleboxOverride("normal", Style("ffffff", 20));
        button.AddThemeStyleboxOverride("hover", Style("e2f3e7", 20));
        button.AddThemeStyleboxOverride("pressed", Style("c4e4d3", 20));
    }

    /// <summary>
    /// The side asked: the heart or the pencil, and in a row the number of the picture counted from that side, which
    /// stands on the side of the number the counting starts from.
    /// </summary>
    private static Control AskedSide(SideChallenge question)
    {
        var box = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        box.AddThemeConstantOverride("separation", 4);
        var side = new DancePicture
        {
            Sketch = new DanceSketch(DancePictureKind.Side)
            {
                Side = question.Left ? DanceSide.Heart : DanceSide.Pencil,
            },
            CustomMinimumSize = new(110, 110),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        box.AddChild(side);
        if (question.Task == SideTask.Row)
        {
            var number = new Label
            {
                Text = $"{question.Ordinal}.",
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            number.AddThemeFontSizeOverride("font_size", 64);
            number.AddThemeColorOverride("font_color", new Color("2a2c30"));
            box.AddChild(number);
            if (!question.Left)
                box.MoveChild(number, 0);
        }
        return box;
    }

    /// <summary>The picture of a choice: a picture of the row, a shoe or a glove, a sign, or the heart and the pencil.</summary>
    private static Control ChoicePicture(SideChallenge question, int choice) =>
        question.Task switch
        {
            SideTask.Row => new WordPicture { PictureId = question.Items[choice] },
            // The shoe of the dance meadow tells its foot by a small bulge only; this one leans its whole toe.
            SideTask.Pair when question.Thing == "shoe" => new SidePicture
            {
                Kind = SidePictureKind.Shoe,
                HeldLeft = question.Items[choice] == "shoe-left",
            },
            SideTask.Pair => new DancePicture
            {
                Sketch = new DanceSketch(DancePictureKind.Thing) { Thing = Thing(question.Items[choice]) },
            },
            SideTask.Turn => new SidePicture
            {
                Kind = SidePictureKind.Arrow,
                Turn = question.Items[choice] switch
                {
                    SideChallenge.TurnLeft => -1,
                    SideChallenge.TurnRight => 1,
                    _ => 0,
                },
            },
            _ => new DancePicture
            {
                Sketch = new DanceSketch(DancePictureKind.Side)
                {
                    Side = choice == 0 ? DanceSide.Heart : DanceSide.Pencil,
                },
            },
        };

    private static DanceThing Thing(string item) =>
        item switch
        {
            "shoe-left" => DanceThing.ShoeLeft,
            "shoe-right" => DanceThing.ShoeRight,
            "glove-left" => DanceThing.GloveLeft,
            _ => DanceThing.GloveRight,
        };
}
