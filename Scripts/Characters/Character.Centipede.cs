using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the centipede dancer of the dance meadow (<c>docs/DANCE_PLAN.md</c>): a long green body of round segments
    /// behind her with a pair of little legs in red shoes on each, a pink bow on the head and a ruffled skirt, a red heart
    /// on her left side (the side of the waving arm) and a yellow pencil in her right hand, so that her sides can be "read"
    /// from wherever she is seen.
    /// </summary>
    internal void DressAsCentipede()
    {
        const string body = "7cc24a",
            belly = "c9e8a6",
            shoe = "d8352a";
        // The segments of her body trail behind her, each with a pair of legs and shoes.
        for (int i = 0; i < 7; i++)
        {
            float z = -.55f - i * .42f;
            float y = .38f - i * .02f;
            Art.Ball(model, new(0, y, z), new(.42f - i * .02f, .36f, .3f), i % 2 == 0 ? body : "6ab33c");
            foreach (int side in new[] { -1, 1 })
            {
                var leg = Art.Cylinder(model, new(side * .42f, .2f, z), .05f, .05f, .32f, body);
                leg.RotationDegrees = new Vector3(0, 0, side * 30);
                Art.Ball(model, new(side * .52f, .05f, z + .04f), new(.1f, .06f, .14f), shoe);
            }
        }
        // Two feelers with little balls.
        foreach (int side in new[] { -1, 1 })
        {
            var feeler = Art.Cylinder(model, new(side * .22f, 2.75f, .05f), .025f, .025f, .6f, "3d7a2e");
            feeler.RotationDegrees = new Vector3(-10, 0, side * -20);
            Art.Ball(model, new(side * .33f, 3.05f, 0), new(.09f, .09f, .09f), "f59ac0");
        }
        // A pink bow and a ruffled skirt.
        foreach (int side in new[] { -1, 1 })
        {
            var loop = Art.Ball(model, new(side * .22f, 2.5f, -.3f), new(.22f, .14f, .08f), "f59ac0");
            loop.RotationDegrees = new Vector3(0, 0, side * 20);
        }
        Art.Ball(model, new(0, 2.5f, -.32f), new(.08f, .08f, .08f), "e0609a");
        Art.Cylinder(model, new(0, .72f, 0), .78f, .55f, .3f, "f59ac0");
        Art.Ball(model, new(0, 1.05f, .45f), new(.4f, .45f, .12f), belly);
        // The heart on her left side (+X, where the waving arm is) and the pencil in her right hand (−X).
        var heart = new Node3D { Name = "Heart", Position = new(.5f, 1.45f, .42f) };
        model.AddChild(heart);
        foreach (int side in new[] { -1, 1 })
            Art.Ball(heart, new(side * .07f, .04f, 0), new(.1f, .1f, .05f), "e0433a");
        var tip = Art.Block(heart, new(0, -.05f, 0), new(.13f, .13f, .05f), "e0433a");
        tip.RotationDegrees = new Vector3(0, 0, 45);
        var pencil = new Node3D { Name = "Pencil", Position = new(-.72f, .95f, .25f) };
        model.AddChild(pencil);
        pencil.RotationDegrees = new Vector3(-30, 0, 10);
        Art.Cylinder(pencil, new(0, .2f, 0), .05f, .05f, .5f, "f2c933");
        Art.Cylinder(pencil, new(0, .5f, 0), .05f, .005f, .12f, "e8c39e");
        Art.Ball(pencil, new(0, -.07f, 0), new(.05f, .05f, .05f), "f59ac0");
    }
}
