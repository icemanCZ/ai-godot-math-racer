using System;
using Godot;
using MathRacer.Vehicles;

namespace MathRacer.Ui;

/// <summary>
/// The pictures of the two buttons of the game for two, for children who do not read: a screen with one car (back to
/// one player) or divided with two cars (two players), and the controls of the two halves side by side: a keyboard, a
/// controller, the keys W A S D or the arrows.
/// </summary>
public partial class SplitPicture : Control
{
    private static readonly Color Ink = new("3c5960");
    private static readonly Color Screen = new("dff3f7");
    private static readonly Color FirstPaint = new("f54257");
    private static readonly Color SecondPaint = new("4976ed");
    private static readonly Color Key = new("fff5df");

    /// <summary>Whether the screen is divided now: the picture then offers the screen for one.</summary>
    internal bool Divided { get; set; }

    /// <summary>The controls of the left and the right half; null draws the screen button instead.</summary>
    internal (DriveDevice First, DriveDevice Second)? Controls { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        // Drawn in a box of 100 × 60, scaled into the control.
        float s = Math.Min(Size.X / 100, Size.Y / 60);
        DrawSetTransform((Size - new Vector2(100, 60) * s) / 2, 0, Vector2.One * s);
        if (Controls is { } controls)
        {
            DrawDevice(controls.First, new Vector2(25, 30), FirstPaint);
            DrawDevice(controls.Second, new Vector2(75, 30), SecondPaint);
            DrawLine(new Vector2(50, 8), new Vector2(50, 52), Ink, 2, true);
            return;
        }
        DrawRect(new Rect2(6, 6, 88, 48), Screen);
        DrawRect(new Rect2(6, 6, 88, 48), Ink, false, 3);
        if (Divided)
        {
            // Back to one: a whole screen with one car in the middle.
            DrawCar(new Vector2(50, 33), 1.3f, FirstPaint);
            return;
        }
        DrawLine(new Vector2(50, 6), new Vector2(50, 54), Ink, 3);
        DrawCar(new Vector2(28, 33), 1, FirstPaint);
        DrawCar(new Vector2(72, 33), 1, SecondPaint);
    }

    /// <summary>A small car seen from the side, its middle at <paramref name="at"/>.</summary>
    private void DrawCar(Vector2 at, float size, Color paint)
    {
        var body = new Rect2(at + new Vector2(-14, -6) * size, new Vector2(28, 10) * size);
        DrawRect(body, paint);
        DrawRect(new Rect2(at + new Vector2(-8, -13) * size, new Vector2(15, 8) * size), paint);
        DrawRect(new Rect2(at + new Vector2(-5, -11) * size, new Vector2(9, 5) * size), Screen);
        DrawCircle(at + new Vector2(-8, 5) * size, 4 * size, Ink);
        DrawCircle(at + new Vector2(8, 5) * size, 4 * size, Ink);
    }

    private void DrawDevice(DriveDevice device, Vector2 at, Color paint)
    {
        switch (device)
        {
            case DriveDevice.Pad:
                DrawPad(at, paint);
                break;
            case DriveDevice.Wasd:
                DrawKeys(at, paint, arrows: false);
                break;
            case DriveDevice.Arrows:
                DrawKeys(at, paint, arrows: true);
                break;
            default:
                DrawKeyboard(at, paint);
                break;
        }
    }

    /// <summary>A whole keyboard: three rows of keys and the space bar.</summary>
    private void DrawKeyboard(Vector2 at, Color paint)
    {
        var frame = new Rect2(at + new Vector2(-20, -13), new Vector2(40, 26));
        DrawRect(frame, paint);
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 6; column++)
            DrawRect(new Rect2(at + new Vector2(-18 + column * 6.2f, -11 + row * 6), new Vector2(4.6f, 4.4f)), Key);
        DrawRect(new Rect2(at + new Vector2(-10, 7), new Vector2(20, 4)), Key);
    }

    /// <summary>A controller: a body with two handles, a cross on the left and four buttons on the right.</summary>
    private void DrawPad(Vector2 at, Color paint)
    {
        DrawCircle(at + new Vector2(-12, 3), 9, paint);
        DrawCircle(at + new Vector2(12, 3), 9, paint);
        DrawRect(new Rect2(at + new Vector2(-12, -8), new Vector2(24, 15)), paint);
        DrawRect(new Rect2(at + new Vector2(-16, -1), new Vector2(9, 3)), Key);
        DrawRect(new Rect2(at + new Vector2(-13, -4), new Vector2(3, 9)), Key);
        DrawCircle(at + new Vector2(12, -3), 2, Key);
        DrawCircle(at + new Vector2(12, 4), 2, Key);
        DrawCircle(at + new Vector2(8.5f, .5f), 2, Key);
        DrawCircle(at + new Vector2(15.5f, .5f), 2, Key);
    }

    /// <summary>Four keys in a T, with W A S D or with arrows on them.</summary>
    private void DrawKeys(Vector2 at, Color paint, bool arrows)
    {
        var offsets = new[] { new Vector2(0, -8), new Vector2(-11, 4), new Vector2(0, 4), new Vector2(11, 4) };
        string[] letters = { "W", "A", "S", "D" };
        float[] turns = { -Mathf.Pi / 2, Mathf.Pi, Mathf.Pi / 2, 0 };
        var font = ThemeDB.FallbackFont;
        for (int i = 0; i < 4; i++)
        {
            var middle = at + offsets[i];
            DrawRect(new Rect2(middle - new Vector2(5, 5), new Vector2(10, 10)), paint);
            if (arrows)
            {
                var ahead = Vector2.Right.Rotated(turns[i]);
                var side = ahead.Orthogonal();
                DrawColoredPolygon(
                    new[] { middle + ahead * 3.5f, middle - ahead * 2.5f + side * 3, middle - ahead * 2.5f - side * 3 },
                    Key
                );
            }
            else
                DrawString(font, middle + new Vector2(-5, 3.5f), letters[i], HorizontalAlignment.Center, 10, 10, Key);
        }
    }
}
