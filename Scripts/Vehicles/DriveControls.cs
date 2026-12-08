using Godot;

namespace MathRacer.Vehicles;

/// <summary>
/// Which controls drive a car: every device while one player plays, and in the game for two (the split screen) the
/// keyboard for one car and the controllers for the other, or the letters W A S D for one and the arrows for the other.
/// </summary>
public enum DriveDevice
{
    Any,

    /// <summary>Every key, as for one player.</summary>
    Keyboard,

    /// <summary>Every controller.</summary>
    Pad,

    /// <summary>The left hand of the keyboard: W A S D, the space bar to brake, E to talk and R to reset.</summary>
    Wasd,

    /// <summary>
    /// The right hand of the keyboard: the arrows, Enter to talk, the right Ctrl (or 0 of the number pad) to brake and
    /// Backspace to reset.
    /// </summary>
    Arrows,
}

/// <summary>
/// Reads the driving actions of one <see cref="DriveDevice"/>. Every action of <c>GameControls</c> has a copy for each
/// device but <see cref="DriveDevice.Any"/> (<see cref="Prefix"/>), with only the keys or buttons of that device;
/// <see cref="DriveDevice.Any"/> reads the action itself, so the game for one player reads what it always read.
/// </summary>
internal static class DriveControls
{
    internal static readonly DriveDevice[] Devices =
    {
        DriveDevice.Keyboard,
        DriveDevice.Pad,
        DriveDevice.Wasd,
        DriveDevice.Arrows,
    };

    internal static string Prefix(DriveDevice device) =>
        device switch
        {
            DriveDevice.Keyboard => "kb_",
            DriveDevice.Pad => "pad_",
            DriveDevice.Wasd => "wasd_",
            DriveDevice.Arrows => "arrows_",
            _ => "",
        };

    internal static string Name(DriveDevice device, string action) => Prefix(device) + action;

    internal static float Strength(DriveDevice device, string action) => Input.GetActionStrength(Name(device, action));

    internal static bool Pressed(DriveDevice device, string action) => Input.IsActionPressed(Name(device, action));

    internal static float Axis(DriveDevice device, string negative, string positive) =>
        Input.GetAxis(Name(device, negative), Name(device, positive));

    internal static Vector2 Vector(DriveDevice device, string left, string right, string up, string down) =>
        Input.GetVector(Name(device, left), Name(device, right), Name(device, up), Name(device, down));

    /// <summary>The pedal: forward from the trigger, the key or the stick, less the reverse; from -1 to 1.</summary>
    internal static float Throttle(DriveDevice device) =>
        Mathf.Max(Strength(device, "accelerate"), Strength(device, "stick_forward"))
        - Mathf.Max(Strength(device, "reverse"), Strength(device, "stick_reverse"));

    /// <summary>Whether <paramref name="e"/> presses <paramref name="action"/> on the controls of <paramref name="device"/>.</summary>
    internal static bool IsPressed(InputEvent e, DriveDevice device, string action) =>
        e.IsActionPressed(Name(device, action));

    /// <summary>Whether the mouse turns the camera of a car driven by <paramref name="device"/>: the hand on the mouse is free.</summary>
    internal static bool UsesMouse(DriveDevice device) =>
        device is DriveDevice.Any or DriveDevice.Keyboard or DriveDevice.Wasd;
}
