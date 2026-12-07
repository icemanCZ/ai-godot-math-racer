using System;
using Godot;

namespace MathRacer.Ui;

/// <summary>A small loudspeaker with two waves: the picture it sits on says its word again when it is pressed.</summary>
public partial class SpeakerMark : Control
{
    private static readonly Color Ink = new("3c5960");

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        float s = Math.Min(Size.X, Size.Y) / 40;
        DrawSetTransform((Size - new Vector2(40, 40) * s) / 2, 0, Vector2.One * s);
        DrawColoredPolygon(
            new Vector2[] { new(5, 15), new(12, 15), new(21, 7), new(21, 33), new(12, 25), new(5, 25) },
            Ink
        );
        DrawArc(new(21, 20), 7, -.9f, .9f, 12, Ink, 3, true);
        DrawArc(new(21, 20), 13, -.9f, .9f, 16, Ink, 3, true);
    }
}
