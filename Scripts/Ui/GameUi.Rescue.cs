using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The St. Bernard's rescue station (<c>docs/RESCUE_PLAN.md</c>): his panel, the little rescuer's card with a picture and
/// a stamp for each of the seven lessons and a green check mark under each lesson that is open, and the beacon of a full
/// card; the phone of a call, with a picture of what happened, the digits dialled, the keys from 0 to 9 (those of the
/// number lit gold while the lesson helps) and the green and red handsets; and the corner panel of a lesson, with its
/// picture, what it wants now, a ring for each call and a note. Nothing of it needs reading but the numbers.
/// </summary>
public partial class GameUi
{
    private PanelContainer rescueHud = null!;
    private RescuePicture rescueHudLesson = null!;
    private RescuePicture rescueHudWanted = null!;
    private TrafficDots rescueDots = null!;
    private Label rescueNote = null!;

    internal void RescuerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + RescueTexts.RescuerHint;
    }

    private void SetupRescue()
    {
        rescueHud = new PanelContainer
        {
            Name = "RescueHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("7a1f1a", .9f);
        rescueHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(rescueHud);
        rescueHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        rescueHud.OffsetLeft = 32;
        rescueHud.OffsetRight = 32 + 400;
        rescueHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        rescueHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        rescueHudLesson = new RescuePicture
        {
            Name = "RescueHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(rescueHudLesson);
        rescueHudWanted = new RescuePicture
        {
            Name = "RescueHudWanted",
            CustomMinimumSize = new(110, 96),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(rescueHudWanted);
        rescueDots = new TrafficDots { Name = "RescueDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(rescueDots);
        rescueNote = HudLabel("RescueNote", 19);
        rescueNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        rescueNote.CustomMinimumSize = new(320, 0);
        column.AddChild(rescueNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now (<paramref name="wanted"/>, drawn for <paramref name="call"/> with <paramref name="landmark"/> and
    /// <paramref name="level"/>; none when null), a ring for each of the <paramref name="goal"/> calls with
    /// <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void RescueHud(
        bool visible,
        RescuePictureKind? lesson,
        RescuePictureKind? wanted,
        RescueCall? call,
        int landmark,
        float level,
        int done,
        int goal,
        string note
    )
    {
        rescueHud.Visible = visible && !modal.Visible;
        if (!rescueHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        rescueHud.OffsetTop = top;
        rescueHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            rescueHudLesson.Kind = shown;
        rescueHudWanted.Visible = wanted != null;
        if (wanted is { } want)
        {
            rescueHudWanted.Kind = want;
            rescueHudWanted.Service = call?.Service ?? RescueService.Fire;
            rescueHudWanted.Animal = call?.Animal ?? RescueAnimal.Hedgehog;
            rescueHudWanted.Landmark = landmark;
            rescueHudWanted.Level = level;
        }
        rescueDots.Visible = lesson != null && goal > 0;
        rescueDots.Show(done, goal);
        rescueNote.Text = note;
        rescueNote.Visible = note != "";
        rescueHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool RescueHudShown => rescueHud.Visible;

    internal string RescueHudNote => rescueHud.Visible ? rescueNote.Text : "";

    internal RescuePictureKind? RescueHudWanted =>
        rescueHud.Visible && rescueHudWanted.Visible ? rescueHudWanted.Kind : null;

    /// <summary>
    /// The St. Bernard's panel: the card of seven lessons, each with its picture, its stamp once done and a green check
    /// mark that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and
    /// none has one while the trailer is busy elsewhere. With a full card, the beacon goes onto the car or comes off.
    /// Below, the stamps that bring the puppy.
    /// </summary>
    internal void RescuePanel(
        Character dog,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        bool beacon,
        CollectorPet? puppy,
        bool resettable
    )
    {
        Clear();
        Text(dog.DisplayName, 30);
        var card = new PanelContainer { Name = "RescueCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("c0392b");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "RescueLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"RescueLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new RescuePicture
                {
                    Name = $"RescueStamp{i}",
                    Kind = RescuePicture.OfLesson(i),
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
                () => Send(new UiIntent.RescueLesson(lesson)),
                $"RescueStart{i}",
                RescueTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        if (full && free)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "RescueBeaconRow" };
            content.AddChild(row);
            var button = Button("", () => Send(new UiIntent.RescueBeacon()), row);
            button.Name = "RescueBeacon";
            button.CustomMinimumSize = new(140, 100);
            button.AccessibilityName = beacon ? RescueTexts.BeaconOffSpoken : RescueTexts.BeaconOnSpoken;
            button.TooltipText = button.AccessibilityName;
            if (beacon)
                TintAnswer(button, "c9d8ff", "dae4ff", "b3c8ff");
            var picture = new RescuePicture
            {
                Kind = RescuePictureKind.Beacon,
                Faded = !beacon,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            button.AddChild(picture);
            picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        PetGoal(puppy, new RescuePicture { Kind = RescuePictureKind.Card });
        CardResetButton(LessonCard.Rescue, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }

    /// <summary>
    /// The phone of a call: what happened (and the wonder seen by the caller), the digits dialled so far, the keys from
    /// 0 to 9 (those of <paramref name="lit"/> gold) and the green handset that calls and the red one that wipes the
    /// digits or, with none, puts the phone down.
    /// </summary>
    internal void RescuePhone(RescueCall call, string dialled, string lit)
    {
        Clear();
        var phone = new VBoxContainer { Name = "RescuePhone", Alignment = BoxContainer.AlignmentMode.Center };
        phone.AddThemeConstantOverride("separation", 10);
        content.AddChild(phone);
        var top = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        top.AddThemeConstantOverride("separation", 24);
        phone.AddChild(top);
        top.AddChild(
            new RescuePicture
            {
                Name = "RescueSituation",
                Kind = RescuePictureKind.Situation,
                Service = call.Service,
                Animal = call.Animal,
                Landmark = call.AtLandmark ? call.Place : -1,
                CustomMinimumSize = new(190, 170),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var screen = new PanelContainer { Name = "RescueScreen" };
        var glass = Style("bfe3f5", 16);
        glass.BorderColor = new Color("2a2c30");
        glass.BorderWidthLeft = glass.BorderWidthRight = glass.BorderWidthTop = glass.BorderWidthBottom = 6;
        screen.AddThemeStyleboxOverride("panel", glass);
        screen.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        top.AddChild(screen);
        var display = new Label
        {
            Name = "RescueDisplay",
            Text = dialled.PadRight(RescuePlans.MaxDigits, '_').Replace("_", " _").Trim(),
            HorizontalAlignment = HorizontalAlignment.Center,
            CustomMinimumSize = new(200, 0),
        };
        display.AddThemeFontSizeOverride("font_size", 64);
        display.AddThemeColorOverride("font_color", new Color("2a2c30"));
        screen.AddChild(display);
        var keys = new GridContainer { Columns = 3, Name = "RescueKeys" };
        keys.AddThemeConstantOverride("h_separation", 12);
        keys.AddThemeConstantOverride("v_separation", 10);
        var middle = new CenterContainer();
        phone.AddChild(middle);
        middle.AddChild(keys);
        // The key the child is led to: the next digit of a lit number, else the one.
        int next = lit.Length > dialled.Length && lit.StartsWith(dialled) ? lit[dialled.Length] - '0' : -1;
        Button? focus = null;
        foreach (int digit in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, -1, 0, -2 })
        {
            if (digit == -1)
            {
                var clear = HandsetButton(RescuePictureKind.HangUp, "RescueClear", RescueTexts.ClearSpoken, keys);
                clear.Pressed += () => Send(new UiIntent.RescueClear());
                continue;
            }
            if (digit == -2)
            {
                var call112 = HandsetButton(RescuePictureKind.Call, "RescueDial", RescueTexts.DialSpoken, keys);
                call112.Pressed += () => Send(new UiIntent.RescueDial());
                if (lit != "" && dialled == lit)
                    focus = call112;
                continue;
            }
            int d = digit;
            var key = Button(d.ToString(), () => Send(new UiIntent.RescueKey(d)), keys, narrate: false);
            key.Name = $"RescueKey{d}";
            key.CustomMinimumSize = new(120, 76);
            key.AddThemeFontSizeOverride("font_size", 44);
            bool gold = lit.Contains((char)('0' + d));
            if (gold)
            {
                TintAnswer(key, "ffd54a", "ffe07a", "f2c22e");
                key.AddThemeColorOverride("font_color", new Color("2a2c30"));
                key.AddThemeColorOverride("font_hover_color", new Color("2a2c30"));
                key.AddThemeColorOverride("font_focus_color", new Color("2a2c30"));
            }
            if (d == next || next < 0 && d == 1)
                focus = key;
        }
        focus?.GrabFocus();
    }

    /// <summary>A handset of the phone, read aloud with <paramref name="spoken"/>; the caller adds its press.</summary>
    private Button HandsetButton(RescuePictureKind kind, string name, string spoken, Container parent)
    {
        var button = new Button
        {
            Name = name,
            ActionMode = BaseButton.ActionModeEnum.Press,
            CustomMinimumSize = new(120, 76),
            AccessibilityName = spoken,
            TooltipText = spoken,
        };
        button.Pressed += () => GetViewport().SetInputAsHandled();
        parent.AddChild(button);
        NarrateHighlight(button, () => spoken);
        var picture = new RescuePicture { Kind = kind, MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return button;
    }
}
