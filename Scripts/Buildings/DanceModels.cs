using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of the dance meadow (<c>docs/DANCE_PLAN.md</c>) built in code, each in its left and its right form rather
/// than turned by a negative scale (which turns the faces of a mesh inside out): a shoe whose toe bulges toward the
/// other foot, a glove with its thumb on the inner side, a sock and a cap that have no side, a board with a number the
/// right way or back to front, a wing of the butterfly, a ribbon, the pictures of the stories, the signs of the heart
/// and the pencil, and a cone with its balloon. A thing looks along +Z and its left is +X, as a character's is.
/// </summary>
internal static class DanceModels
{
    public const string Heart = "e0433a",
        Pencil = "f2c933",
        Floor = "e2c28e",
        FloorDark = "c99d62",
        Wood = "b07a45",
        Leather = "8a4b2a",
        Lace = "fbfbf7";

    /// <summary>A shoe, a glove, a sock, a cap, a number, a wing or a ribbon, about <paramref name="size"/> long.</summary>
    internal static Node3D Thing(DanceThing thing, float size, int number = 0, bool mirrored = false)
    {
        return thing switch
        {
            DanceThing.ShoeLeft => Shoe(true, size),
            DanceThing.ShoeRight => Shoe(false, size),
            DanceThing.GloveLeft => Glove(true, size),
            DanceThing.GloveRight => Glove(false, size),
            DanceThing.Sock => Sock(size),
            DanceThing.Cap => Cap(size),
            DanceThing.Number => NumberBoard(number, mirrored, size),
            DanceThing.Wing => Wing(!mirrored, size),
            _ => Ribbon(size),
        };
    }

    /// <summary>
    /// A shoe seen pointing along +Z: the sole with its toe bulging toward the other foot (for a left shoe to −X, where the
    /// right foot is), a red upper, white laces and a buckle on the outer side.
    /// </summary>
    internal static Node3D Shoe(bool left, float size)
    {
        var shoe = new Node3D { Name = left ? "ShoeLeft" : "ShoeRight", Scale = Vector3.One * size };
        // The inner side, toward the other foot: −X for a left shoe, +X for a right one.
        float inner = left ? -1 : 1;
        Art.Block(shoe, new(0, .04f, -.12f), new(.32f, .08f, .5f), "3a3028");
        Art.Ball(shoe, new(inner * .06f, .04f, .2f), new(.22f, .08f, .26f), "3a3028");
        Art.Ball(shoe, new(0, .17f, -.15f), new(.3f, .22f, .42f), Leather);
        // The toe leans toward the inner side, with the big toe's bump.
        Art.Ball(shoe, new(inner * .05f, .13f, .16f), new(.26f, .16f, .3f), Leather);
        Art.Ball(shoe, new(inner * .1f, .15f, .28f), new(.12f, .11f, .12f), "a65d34");
        for (int i = 0; i < 3; i++)
            Art.Block(shoe, new(inner * .02f, .29f, -.02f - i * .09f), new(.18f, .02f, .03f), Lace);
        // A golden buckle on the outer side.
        Art.Block(shoe, new(-inner * .16f, .18f, -.1f), new(.03f, .08f, .1f), "e2b13c");
        return shoe;
    }

    /// <summary>A glove lying palm down with its fingers along +Z: the thumb on the inner side (−X for a left one).</summary>
    internal static Node3D Glove(bool left, float size)
    {
        var glove = new Node3D { Name = left ? "GloveLeft" : "GloveRight", Scale = Vector3.One * size };
        const string wool = "3a74d8";
        float inner = left ? -1 : 1;
        Art.Ball(glove, new(0, .06f, -.05f), new(.3f, .08f, .32f), wool);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * .065f - inner * .02f;
            Art.Ball(glove, new(x, .06f, .2f + (i is 1 or 2 ? .03f : 0)), new(.05f, .05f, .14f), wool);
        }
        var thumb = Art.Ball(glove, new(inner * .17f, .06f, .05f), new(.05f, .05f, .12f), wool);
        thumb.RotationDegrees = new Vector3(0, inner * -35, 0);
        Art.Block(glove, new(0, .06f, -.26f), new(.3f, .09f, .08f), "fbfbf7");
        return glove;
    }

    /// <summary>A striped sock: it fits either foot.</summary>
    internal static Node3D Sock(float size)
    {
        var sock = new Node3D { Name = "Sock", Scale = Vector3.One * size };
        Art.Ball(sock, new(0, .07f, .1f), new(.16f, .08f, .3f), "f59ac0");
        Art.Block(sock, new(0, .07f, -.18f), new(.15f, .1f, .34f), "f59ac0");
        for (int i = 0; i < 3; i++)
            Art.Block(sock, new(0, .07f, -.08f - i * .1f), new(.16f, .11f, .03f), Lace);
        return sock;
    }

    /// <summary>A knitted cap with a bobble: it has no side either.</summary>
    internal static Node3D Cap(float size)
    {
        var cap = new Node3D { Name = "Cap", Scale = Vector3.One * size };
        Art.Ball(cap, new(0, .1f, 0), new(.32f, .26f, .32f), "4f9a3c");
        Art.Cylinder(cap, new(0, .05f, 0), .33f, .33f, .1f, "fbfbf7");
        Art.Ball(cap, new(0, .38f, 0), new(.1f, .1f, .1f), "fbfbf7");
        return cap;
    }

    /// <summary>A white board with a number on its front (+Z), the right way or back to front.</summary>
    internal static Node3D NumberBoard(int number, bool mirrored, float size)
    {
        var board = new Node3D { Name = $"Number{number}", Scale = Vector3.One * size };
        Art.Block(board, new(0, .4f, 0), new(.7f, .7f, .06f), "fbf6ea");
        Art.Block(board, new(0, .4f, -.02f), new(.76f, .76f, .04f), Wood);
        var label = new Label3D
        {
            Text = number.ToString(),
            FontSize = 160,
            PixelSize = .0032f,
            Modulate = new Color("2a2c30"),
            OutlineSize = 0,
            Position = new Vector3(0, .4f, .035f),
            DoubleSided = false,
            Shaded = false,
        };
        // A digit back to front is the label seen from behind: turned about Y it shows its back.
        if (mirrored)
        {
            label.Rotation = new Vector3(0, Mathf.Pi, 0);
            label.DoubleSided = true;
        }
        board.AddChild(label);
        return board;
    }

    /// <summary>A wing of the butterfly, spreading to the left (+X) of its body or to the right.</summary>
    internal static Node3D Wing(bool left, float size)
    {
        var wing = new Node3D { Name = left ? "WingLeft" : "WingRight", Scale = Vector3.One * size };
        float side = left ? 1 : -1;
        var upper = Art.Ball(wing, new(side * .32f, .12f, 0), new(.34f, .3f, .04f), "f28b2c");
        upper.RotationDegrees = new Vector3(0, 0, side * 20);
        var lower = Art.Ball(wing, new(side * .24f, -.22f, 0), new(.22f, .2f, .04f), "f2c933");
        lower.RotationDegrees = new Vector3(0, 0, side * -15);
        // Spots that are not the same on the upper and the lower wing, so that the turn shows.
        Art.Ball(wing, new(side * .42f, .2f, .03f), new(.08f, .08f, .02f), "2a2c30");
        Art.Ball(wing, new(side * .26f, -.24f, .03f), new(.05f, .05f, .02f), Heart);
        return wing;
    }

    /// <summary>A pink ribbon bow.</summary>
    internal static Node3D Ribbon(float size)
    {
        var ribbon = new Node3D { Name = "Ribbon", Scale = Vector3.One * size };
        foreach (int side in new[] { -1, 1 })
        {
            var loop = Art.Ball(ribbon, new(side * .14f, .1f, 0), new(.14f, .09f, .05f), "f59ac0");
            loop.RotationDegrees = new Vector3(0, 0, side * 20);
            var tail = Art.Block(ribbon, new(side * .06f, -.02f, 0), new(.04f, .16f, .03f), "f59ac0");
            tail.RotationDegrees = new Vector3(0, 0, side * 15);
        }
        Art.Ball(ribbon, new(0, .1f, 0), new(.06f, .06f, .06f), "e0609a");
        return ribbon;
    }

    /// <summary>A red heart standing up, facing +Z.</summary>
    internal static Node3D HeartSign(float size)
    {
        var heart = new Node3D { Name = "HeartSign", Scale = Vector3.One * size };
        foreach (int side in new[] { -1, 1 })
            Art.Ball(heart, new(side * .14f, .1f, 0), new(.2f, .2f, .08f), Heart);
        var tip = Art.Block(heart, new(0, -.06f, 0), new(.26f, .26f, .08f), Heart);
        tip.RotationDegrees = new Vector3(0, 0, 45);
        return heart;
    }

    /// <summary>A yellow pencil standing up, its point down, as it is held to write.</summary>
    internal static Node3D PencilSign(float size)
    {
        var pencil = new Node3D { Name = "PencilSign", Scale = Vector3.One * size };
        pencil.RotationDegrees = new Vector3(0, 0, -25);
        Art.Cylinder(pencil, new(0, .1f, 0), .08f, .08f, .6f, Pencil);
        Art.Cylinder(pencil, new(0, -.28f, 0), .005f, .08f, .16f, "e8c39e");
        Art.Ball(pencil, new(0, .42f, 0), new(.08f, .08f, .08f), "f59ac0");
        return pencil;
    }

    /// <summary>A traffic cone with a balloon tied to it.</summary>
    internal static (Node3D Cone, Node3D Balloon) Cone(Node3D parent, Vector3 at, string balloon)
    {
        var cone = new Node3D { Name = "Cone", Position = at };
        parent.AddChild(cone);
        Art.Cylinder(cone, new(0, .45f, 0), .38f, .06f, .9f, "f28b2c");
        Art.Cylinder(cone, new(0, .5f, 0), .26f, .2f, .14f, Lace);
        Art.Block(cone, new(0, .03f, 0), new(.9f, .06f, .9f), "f28b2c");
        var tied = new Node3D { Name = "Balloon" };
        cone.AddChild(tied);
        Art.Cylinder(tied, new(0, 1.7f, 0), .01f, .01f, 1.6f, Lace);
        Art.Ball(tied, new(0, 2.8f, 0), new(.5f, .62f, .5f), balloon);
        return (cone, tied);
    }

    /// <summary>
    /// One picture of a story, a few flat shapes on a board's face (+Z): a seed growing into an apple tree, a chick
    /// hatching into a hen, or a snowman built and melting.
    /// </summary>
    internal static Node3D StoryPicture(int story, int picture)
    {
        var p = new Node3D { Name = $"Story{story}_{picture}" };
        const float z = .05f;
        switch (story)
        {
            case 0:
                Art.Block(p, new(0, -.5f, z), new(1.4f, .18f, .02f), "6b4a2e");
                switch (picture)
                {
                    case 0:
                        Art.Ball(p, new(0, -.32f, z + .01f), new(.12f, .08f, .02f), "a0783c");
                        break;
                    case 1:
                        Art.Block(p, new(0, -.2f, z + .01f), new(.05f, .4f, .02f), "5fae3e");
                        Art.Ball(p, new(-.1f, -.05f, z + .01f), new(.12f, .06f, .02f), "5fae3e");
                        break;
                    case 2:
                        Art.Block(p, new(0, -.08f, z + .01f), new(.06f, .7f, .02f), "5fae3e");
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * Mathf.Tau / 5;
                            Art.Ball(
                                p,
                                new(Mathf.Sin(a) * .16f, .3f + Mathf.Cos(a) * .16f, z + .01f),
                                new(.1f, .1f, .02f),
                                "f59ac0"
                            );
                        }
                        Art.Ball(p, new(0, .3f, z + .02f), new(.08f, .08f, .02f), Pencil);
                        break;
                    default:
                        Art.Block(p, new(0, -.2f, z + .01f), new(.1f, .5f, .02f), "7a5232");
                        Art.Ball(p, new(0, .2f, z + .01f), new(.5f, .4f, .02f), "4f9a3c");
                        foreach (var at in new[] { new Vector2(-.2f, .2f), new(.18f, .28f), new(.05f, .05f) })
                            Art.Ball(p, new(at.X, at.Y, z + .02f), new(.1f, .1f, .02f), Heart);
                        break;
                }
                break;
            case 1:
                Art.Block(p, new(0, -.5f, z), new(1.4f, .14f, .02f), "d9c38e");
                switch (picture)
                {
                    case 0:
                        Art.Ball(p, new(0, -.15f, z + .01f), new(.26f, .34f, .02f), "fbf6ea");
                        break;
                    case 1:
                        Art.Ball(p, new(-.14f, -.25f, z + .01f), new(.2f, .2f, .02f), "fbf6ea");
                        Art.Ball(p, new(.16f, -.25f, z + .01f), new(.2f, .2f, .02f), "fbf6ea");
                        Art.Ball(p, new(0, 0, z + .02f), new(.16f, .16f, .02f), Pencil);
                        break;
                    case 2:
                        Art.Ball(p, new(0, -.2f, z + .01f), new(.26f, .24f, .02f), Pencil);
                        Art.Ball(p, new(.08f, .08f, z + .01f), new(.16f, .16f, .02f), Pencil);
                        Art.Ball(p, new(.22f, .08f, z + .02f), new(.06f, .04f, .02f), "f28b2c");
                        break;
                    default:
                        Art.Ball(p, new(0, -.15f, z + .01f), new(.42f, .32f, .02f), "fbfbf7");
                        Art.Ball(p, new(.3f, .2f, z + .01f), new(.18f, .18f, .02f), "fbfbf7");
                        Art.Ball(p, new(.3f, .38f, z + .02f), new(.06f, .08f, .02f), Heart);
                        Art.Ball(p, new(.46f, .2f, z + .02f), new(.08f, .04f, .02f), "f28b2c");
                        break;
                }
                break;
            default:
                Art.Block(p, new(0, -.5f, z), new(1.4f, .14f, .02f), "e8f1f8");
                switch (picture)
                {
                    case 0:
                        Art.Ball(p, new(0, -.25f, z + .01f), new(.3f, .3f, .02f), "fbfbf7");
                        break;
                    case 1:
                        Art.Ball(p, new(0, -.25f, z + .01f), new(.3f, .3f, .02f), "fbfbf7");
                        Art.Ball(p, new(0, .1f, z + .01f), new(.22f, .22f, .02f), "fbfbf7");
                        break;
                    case 2:
                        Art.Ball(p, new(0, -.25f, z + .01f), new(.3f, .3f, .02f), "fbfbf7");
                        Art.Ball(p, new(0, .1f, z + .01f), new(.22f, .22f, .02f), "fbfbf7");
                        Art.Ball(p, new(.1f, .12f, z + .02f), new(.12f, .04f, .02f), "f28b2c");
                        Art.Block(p, new(0, .34f, z + .02f), new(.26f, .16f, .02f), "2a2c30");
                        break;
                    default:
                        Art.Ball(p, new(0, -.42f, z + .01f), new(.5f, .08f, .02f), "a9cfee");
                        Art.Ball(p, new(.1f, -.36f, z + .02f), new(.12f, .04f, .02f), "f28b2c");
                        Art.Block(p, new(-.15f, -.36f, z + .02f), new(.2f, .1f, .02f), "2a2c30");
                        break;
                }
                break;
        }
        return p;
    }
}
