using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the dormouse of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>): big black eyes with dark rings round
    /// them, a white belly, a bushy grey tail curled up behind her higher than her head, a knitted scarf of the four
    /// colours of the seasons and a little round calendar with four quarters in the waving hand.
    /// </summary>
    internal void DressAsDormouse()
    {
        const string fur = "a39b92",
            tail = "8f867c",
            belly = "f1ebe2";
        // The dark rings round the eyes and the white belly.
        foreach (int side in new[] { -1, 1 })
            Art.Ball(model, new(side * .3f, 1.95f, .58f), new(.3f, .26f, .1f), "4a433d");
        Art.Ball(model, new(0, .85f, .42f), new(.5f, .64f, .2f), belly);
        // The bushy tail curls up behind her, over her head.
        for (int i = 0; i < 7; i++)
        {
            float a = i * .45f;
            Art.Ball(
                model,
                new(0, .35f + Mathf.Sin(a) * 1.9f, -.55f - Mathf.Cos(a) * .55f + i * .05f),
                new(.5f + i * .05f, .5f + i * .05f, .5f),
                i % 2 == 0 ? tail : fur
            );
        }
        // A knitted scarf with the colours of spring, summer, autumn and winter.
        string[] colours = { "7cc24a", "f2c933", "e07a2c", "6fa8dc" };
        for (int i = 0; i < 4; i++)
        {
            float a = -1.2f + i * .8f;
            Art.Ball(
                model,
                new(Mathf.Sin(a) * .5f, 1.38f, Mathf.Cos(a) * .35f + .05f),
                new(.36f, .2f, .3f),
                colours[i]
            );
        }
        var end = Art.Block(model, new(.25f, 1.05f, .5f), new(.16f, .5f, .06f), colours[2]);
        end.RotationDegrees = new Vector3(0, 0, 10);
        // A round calendar of four quarters in the waving hand.
        var wheel = new Node3D { Name = "Calendar", Position = new(.9f, -.45f, .1f) };
        wavingArm.AddChild(wheel);
        for (int i = 0; i < 4; i++)
        {
            var quarter = Art.Block(
                wheel,
                new(i % 2 == 0 ? -.09f : .09f, i < 2 ? .09f : -.09f, 0),
                new(.18f, .18f, .04f),
                colours[i]
            );
            quarter.Name = $"Quarter{i}";
        }
        Art.Ball(wheel, new(0, 0, .03f), new(.08f, .08f, .04f), "7a5232");
    }
}
