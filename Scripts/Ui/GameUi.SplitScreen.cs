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

    /// <summary>Whether the player last used a controller, for the game to choose who drives with what.</summary>
    internal bool UsesController => controller;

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
        splitController =
            controls?.First == DriveDevice.Pad ? true
            : controls == null ? null
            : false;
        if (splitController is { } pad && controller != pad)
        {
            controller = pad;
            UpdateControls();
        }
        TickSplitButtons();
    }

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
    }
}
