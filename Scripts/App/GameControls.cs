using Godot;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The actions of the game and their keys, buttons and sticks. Each action also has a copy for each device of the
/// split screen (<see cref="DriveControls"/>): all its keys, all its buttons and sticks, and the keys of the left hand
/// (W A S D) and of the right hand (the arrows) for two players at one keyboard.
/// </summary>
internal static class GameControls
{
    public static void Setup()
    {
        Keys("accelerate", Key.W, Key.Up);
        Keys("reverse", Key.S, Key.Down);
        Keys("left", Key.A, Key.Left);
        Keys("right", Key.D, Key.Right);
        Keys("brake", Key.Space);
        Keys("reset", Key.R);
        Keys("talk", Key.E, Key.Space);
        Keys("pause", Key.Escape);
        Keys("back");
        Axis("accelerate", JoyAxis.TriggerRight, 1, .08f);
        Axis("reverse", JoyAxis.TriggerLeft, 1, .08f);
        Axis("stick_forward", JoyAxis.LeftY, -1);
        Axis("stick_reverse", JoyAxis.LeftY, 1);
        Axis("left", JoyAxis.LeftX, -1);
        Axis("right", JoyAxis.LeftX, 1);
        Button("brake", JoyButton.X);
        Button("reset", JoyButton.Y);
        Button("talk", JoyButton.A);
        Button("pause", JoyButton.Start);
        Button("back", JoyButton.B);
        Axis("camera_left", JoyAxis.RightX, -1);
        Axis("camera_right", JoyAxis.RightX, 1);
        Axis("camera_up", JoyAxis.RightY, -1);
        Axis("camera_down", JoyAxis.RightY, 1);
        Hand(DriveDevice.Wasd, "accelerate", Key.W);
        Hand(DriveDevice.Wasd, "reverse", Key.S);
        Hand(DriveDevice.Wasd, "left", Key.A);
        Hand(DriveDevice.Wasd, "right", Key.D);
        Hand(DriveDevice.Wasd, "brake", Key.Space);
        Hand(DriveDevice.Wasd, "reset", Key.R);
        Hand(DriveDevice.Wasd, "talk", Key.E, Key.Space);
        Hand(DriveDevice.Arrows, "accelerate", Key.Up);
        Hand(DriveDevice.Arrows, "reverse", Key.Down);
        Hand(DriveDevice.Arrows, "left", Key.Left);
        Hand(DriveDevice.Arrows, "right", Key.Right);
        // Enter talks and confirms a panel, so the brake is the right Ctrl or the 0 of the number pad, under the arrows.
        Hand(DriveDevice.Arrows, "talk", Key.Enter, Key.KpEnter);
        Hand(DriveDevice.Arrows, "brake", Key.Kp0);
        InputMap.ActionAddEvent(
            DriveControls.Name(DriveDevice.Arrows, "brake"),
            new InputEventKey { PhysicalKeycode = Key.Ctrl, Location = KeyLocation.Right }
        );
        Hand(DriveDevice.Arrows, "reset", Key.Backspace);
        // Keep keyboard navigation, but make the Xbox menu mapping explicit.
        foreach (var action in new[] { "ui_accept", "ui_up", "ui_down", "ui_left", "ui_right" })
        foreach (var e in InputMap.ActionGetEvents(action))
            if (e is InputEventJoypadButton or InputEventJoypadMotion)
                InputMap.ActionEraseEvent(action, e);
        Keys("ui_accept", Key.E, Key.Space);
        Button("ui_accept", JoyButton.A);
        Button("ui_up", JoyButton.DpadUp);
        Button("ui_down", JoyButton.DpadDown);
        Button("ui_left", JoyButton.DpadLeft);
        Button("ui_right", JoyButton.DpadRight);
        Axis("ui_up", JoyAxis.LeftY, -1, .5f);
        Axis("ui_down", JoyAxis.LeftY, 1, .5f);
        Axis("ui_left", JoyAxis.LeftX, -1, .5f);
        Axis("ui_right", JoyAxis.LeftX, 1, .5f);
    }

    private static void Keys(string action, params Key[] keys)
    {
        Ensure(action, .2f);
        foreach (var key in keys)
        {
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
            InputMap.ActionAddEvent(
                DriveControls.Name(DriveDevice.Keyboard, action),
                new InputEventKey { PhysicalKeycode = key }
            );
        }
    }

    /// <summary>Keys of one hand of the keyboard, for its car only; the action itself keeps the keys it has.</summary>
    private static void Hand(DriveDevice hand, string action, params Key[] keys)
    {
        Ensure(action, .2f);
        foreach (var key in keys)
            InputMap.ActionAddEvent(DriveControls.Name(hand, action), new InputEventKey { PhysicalKeycode = key });
    }

    private static void Button(string action, JoyButton button)
    {
        Ensure(action, .2f);
        foreach (var name in new[] { action, DriveControls.Name(DriveDevice.Pad, action) })
            InputMap.ActionAddEvent(name, new InputEventJoypadButton { Device = -1, ButtonIndex = button });
    }

    private static void Axis(string action, JoyAxis axis, float value, float deadzone = .2f)
    {
        Ensure(action, deadzone);
        InputMap.ActionSetDeadzone(action, deadzone);
        foreach (var device in DriveControls.Devices)
            InputMap.ActionSetDeadzone(DriveControls.Name(device, action), deadzone);
        foreach (var name in new[] { action, DriveControls.Name(DriveDevice.Pad, action) })
            InputMap.ActionAddEvent(
                name,
                new InputEventJoypadMotion
                {
                    Device = -1,
                    Axis = axis,
                    AxisValue = value,
                }
            );
    }

    /// <summary>
    /// Makes the action with its copies, so that a car driven by one device can read every action, even one that
    /// device has nothing for (the keyboard has no stick).
    /// </summary>
    private static void Ensure(string action, float deadzone)
    {
        if (!InputMap.HasAction(action))
            InputMap.AddAction(action, deadzone);
        foreach (var device in DriveControls.Devices)
            if (!InputMap.HasAction(DriveControls.Name(device, action)))
                InputMap.AddAction(DriveControls.Name(device, action), deadzone);
    }
}
