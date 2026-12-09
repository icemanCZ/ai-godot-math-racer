using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Vehicles;

namespace MathRacer.Ui;

/// <summary>
/// The two buttons of the game for two in the top right corner, under the coins: one divides the screen or makes it
/// whole again, the other (only while it is divided) changes who drives with what. They are pressed with the mouse
/// only and never take the focus, so that the keys and the controller that drive the cars cannot press them.
/// </summary>
public partial class GameUi
{
    private Button splitButton = null!;
    private Button splitControlsButton = null!;
    private SplitPicture splitPicture = null!;
    private SplitPicture splitControlsPicture = null!;

    /// <summary>The controls of the first car while the screen is divided, which the hints of the keys follow.</summary>
    private bool? splitController;

    /// <summary>
    /// The controls of the leading car, which answers the panels, and of the other one while the screen is divided, or
    /// null.
    /// </summary>
    private DriveDevice? splitLead,
        splitOther;

    /// <summary>The keys and buttons that move round a panel and press its buttons.</summary>
    private static readonly string[] PanelActions = { "ui_accept", "ui_up", "ui_down", "ui_left", "ui_right", "back" };

    /// <summary>The driving actions of a car, whose keys tell which hand of the keyboard a key belongs to.</summary>
    private static readonly string[] DrivingActions =
    {
        "accelerate",
        "reverse",
        "left",
        "right",
        "brake",
        "reset",
        "talk",
    };

    /// <summary>
    /// A panel belongs to the leading car: while the screen is divided, the other player cannot move round it or press
    /// its buttons (the space bar that brakes a car on W A S D would otherwise press the button in focus).
    /// </summary>
    private bool BlockSecondPlayer(InputEvent e)
    {
        if (splitOther is not { } second || !modal.Visible || !PanelActions.Any(action => e.IsAction(action)))
            return false;
        bool fromSecond = second switch
        {
            DriveDevice.Pad => e is InputEventJoypadButton or InputEventJoypadMotion,
            DriveDevice.Keyboard => e is InputEventKey,
            _ => e is InputEventKey
                && DrivingActions.Any(action => e.IsAction(DriveControls.Name(second, action)))
                && !DrivingActions.Any(action => e.IsAction(DriveControls.Name(splitLead!.Value, action))),
        };
        if (fromSecond)
            GetViewport().SetInputAsHandled();
        return fromSecond;
    }

    /// <summary>
    /// Whether the car was last driven with a controller (true) or the keyboard (false), or null before either was
    /// touched. The mouse does not count: it presses the button of the game for two, and the player who drives on with
    /// the first car is the one who drove it just before (<c>Game.BeginSplitScreen</c>).
    /// </summary>
    internal bool? DrivenWithController { get; private set; }

    private void RememberDriving(InputEvent e)
    {
        if (
            e is InputEventJoypadButton { Pressed: true }
            || e is InputEventJoypadMotion motion && Mathf.Abs(motion.AxisValue) > .25f
        )
            DrivenWithController = true;
        else if (e is InputEventKey { Pressed: true })
            DrivenWithController = false;
    }

    internal bool SplitButtonShown => splitButton.Visible;
    internal bool SplitControlsShown => splitControlsButton.Visible;

    private void SetupSplitScreen()
    {
        splitButton = SplitCornerButton("SplitButton", -132, out splitPicture);
        splitButton.Pressed += () => Send(new UiIntent.ToggleSplitScreen());
        splitControlsButton = SplitCornerButton("SplitControlsButton", -264, out splitControlsPicture);
        splitControlsButton.Pressed += () => Send(new UiIntent.NextSplitControls());
        splitControlsButton.OffsetLeft = -264;
        splitControlsButton.OffsetRight = -144;
        splitControlsButton.Visible = false;
        SplitScreen(null);
    }

    private Button SplitCornerButton(string name, float left, out SplitPicture picture)
    {
        var button = new Button
        {
            Name = name,
            FocusMode = Control.FocusModeEnum.None,
            ButtonMask = MouseButtonMask.Left,
            ActionMode = BaseButton.ActionModeEnum.Press,
        };
        var normal = CoinPanelStyle();
        var hover = CoinPanelStyle();
        hover.BgColor = new Color("fffaf0");
        var pressed = CoinPanelStyle();
        pressed.BgColor = new Color("f7e6bf");
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", hover);
        button.AddThemeStyleboxOverride("pressed", pressed);
        root.AddChild(button);
        button.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        button.OffsetLeft = left;
        button.OffsetRight = -32;
        button.OffsetTop = 100;
        button.OffsetBottom = 160;
        picture = new SplitPicture { Name = "Picture" };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        picture.OffsetLeft = picture.OffsetTop = 6;
        picture.OffsetRight = picture.OffsetBottom = -6;
        return button;
    }

    /// <summary>
    /// <summary>How often the button of the game for two blinked to be found, for the checks.</summary>
    internal int SplitButtonBlinks { get; private set; }

    /// <summary>The button of the game for two blinks red a few times, where a task for two asks for a second car.</summary>
    internal void BlinkSplitButton()
    {
        SplitButtonBlinks++;
        var tween = splitButton.CreateTween();
        for (int i = 0; i < 3; i++)
        {
            tween.TweenProperty(splitButton, "modulate", new Color(1, .35f, .3f), .25f);
            tween.TweenProperty(splitButton, "modulate", Colors.White, .25f);
        }
    }

    /// <summary>
    /// Shows the buttons as the game for two is: <paramref name="controls"/> are the controls of the left and the right
    /// half while the screen is divided, null while it is whole.
    /// </summary>
    internal void SplitScreen((DriveDevice First, DriveDevice Second)? controls)
    {
        bool divided = controls != null;
        splitPicture.Divided = divided;
        splitPicture.QueueRedraw();
        splitButton.TooltipText = splitButton.AccessibilityName = divided ? Texts.HraProJednoho : Texts.HraProDva;
        splitControlsPicture.Controls = controls;
        splitControlsPicture.QueueRedraw();
        splitControlsButton.TooltipText = splitControlsButton.AccessibilityName = controls is { } shown
            ? $"{Texts.ProhoditOvladani}: {Texts.SplitControls(DeviceName(shown.First), DeviceName(shown.Second))}"
            : Texts.ProhoditOvladani;
        if (controls == null)
            SplitLead(null, null);
        TickSplitButtons();
    }

    /// <summary>
    /// The controls of the leading car (<paramref name="lead"/>), which the panels and the hints of the keys follow,
    /// and of the other car; both null while the screen is whole.
    /// </summary>
    internal void SplitLead(DriveDevice? lead, DriveDevice? other)
    {
        splitLead = lead;
        splitOther = other;
        splitController =
            lead == DriveDevice.Pad ? true
            : lead == null ? null
            : false;
        if (splitController is { } pad)
            controller = pad;
        UpdateControls();
    }

    internal DriveDevice? SplitLeadControls => splitLead;

    private static string DeviceName(DriveDevice device) =>
        device switch
        {
            DriveDevice.Pad => Texts.Ovladac,
            DriveDevice.Wasd => Texts.Wasd,
            DriveDevice.Arrows => Texts.Sipky,
            _ => Texts.Klavesnice,
        };

    /// <summary>The buttons show while the cars drive, not over a panel.</summary>
    private void TickSplitButtons()
    {
        splitButton.Visible = !modal.Visible;
        splitControlsButton.Visible = !modal.Visible && splitControlsPicture.Controls != null;
        // The leading car on the arrows talks with Enter; the hints of the game name E.
        if (splitLead == DriveDevice.Arrows && talkButton.Visible)
            talkButton.Text = ArrowsHint(talkButton.Text);
    }

    private static string ArrowsHint(string text)
    {
        foreach (string key in new[] { Texts.EMezernik + " · ", "E · " })
            if (text.StartsWith(key))
                return $"{Texts.Enter} · {text[key.Length..]}";
        return text;
    }
}
