using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of the music glade (<c>docs/MUSIC_PLAN.md</c>) made of simple shapes, as the animals of the rescue station
/// are: the five instruments, the five musicians of the forest band (the woodpecker with the drum, the mouse with the
/// triangle, the nightingale with the flute, the drake with the trumpet and the frog with the double bass), the six
/// singing animals (three that sing high, three low), the music box, the nest with the blackbird's chicks, a bush, the
/// tortoise, the hare and a card of rhythm. Each looks along +Z, its foot at the origin, <c>size</c> metres high
/// or so.
/// </summary>
internal static class MusicModels
{
    private static Node3D Root(string name, float size) => new() { Name = name, Scale = Vector3.One * size };

    // ---- The instruments ----

    internal static Node3D Instrument(Instrument instrument, float size)
    {
        var root = Root(instrument.ToString(), size);
        switch (instrument)
        {
            case Buildings.Instrument.Drum:
                Art.Cylinder(root, new(0, .25f, 0), .32f, .32f, .5f, "d23b37");
                Art.Cylinder(root, new(0, .505f, 0), .3f, .3f, .02f, "f6efe0");
                Art.Cylinder(root, new(0, -.005f, 0), .33f, .33f, .03f, "f2c933");
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.Tau / 6;
                    var round = new Vector3(Mathf.Sin(a) * .32f, .25f, Mathf.Cos(a) * .32f);
                    var cord = Art.Block(root, round, new(.02f, .5f, .02f), "f2c933");
                    cord.RotationDegrees = new(0, Mathf.RadToDeg(a), 25);
                }
                foreach (int side in new[] { -1, 1 })
                {
                    var stick = Art.Cylinder(root, new(side * .15f, .62f, .05f), .02f, .02f, .4f, "c98a4b");
                    stick.RotationDegrees = new(0, 0, side * 60);
                    Art.Ball(root, new(side * .32f, .72f, .05f), new(.07f, .07f, .07f), "f6efe0");
                }
                break;
            case Buildings.Instrument.Triangle:
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.Tau / 3;
                    var from = new Vector3(Mathf.Sin(a) * .3f, .4f + Mathf.Cos(a) * .3f, 0);
                    float b = a + Mathf.Tau / 3;
                    var to = new Vector3(Mathf.Sin(b) * .3f, .4f + Mathf.Cos(b) * .3f, 0);
                    Art.Beam(root, from, to, .04f, "c9ccd2");
                }
                Art.Cylinder(root, new(0, .85f, 0), .01f, .01f, .2f, "d23b37");
                var beater = Art.Cylinder(root, new(.3f, .3f, .08f), .015f, .015f, .45f, "c9ccd2");
                beater.RotationDegrees = new(0, 0, 40);
                break;
            case Buildings.Instrument.Flute:
                var flute = Art.Cylinder(root, new(0, .3f, 0), .04f, .04f, .9f, "b9c3cf");
                flute.RotationDegrees = new(0, 0, 90);
                for (int i = 0; i < 5; i++)
                    Art.Ball(root, new(-.25f + i * .12f, .34f, 0), new(.03f, .02f, .03f), "3a3d44");
                Art.Ball(root, new(.36f, .34f, 0), new(.05f, .03f, .05f), "3a3d44");
                break;
            case Buildings.Instrument.Trumpet:
                var pipe = Art.Cylinder(root, new(-.05f, .35f, 0), .04f, .04f, .7f, "f2c933");
                pipe.RotationDegrees = new(0, 0, 90);
                var bell = Art.Cylinder(root, new(.38f, .35f, 0), .06f, .2f, .24f, "f2c933");
                bell.RotationDegrees = new(0, 0, -90);
                foreach (int i in new[] { -1, 0, 1 })
                    Art.Cylinder(root, new(-.05f + i * .09f, .45f, 0), .025f, .025f, .16f, "e0b020");
                Art.Ball(root, new(-.4f, .35f, 0), new(.06f, .06f, .06f), "e0b020");
                break;
            default:
                Art.Ball(root, new(0, .45f, 0), new(.55f, .7f, .25f), "a0582c");
                Art.Ball(root, new(0, .78f, 0), new(.42f, .45f, .24f), "a0582c");
                Art.Ball(root, new(0, .55f, .1f), new(.08f, .14f, .06f), "2a1a10");
                Art.Block(root, new(0, 1.3f, .03f), new(.08f, .9f, .06f), "2a1a10");
                Art.Block(root, new(0, 1.78f, .03f), new(.12f, .14f, .08f), "6b3a1c");
                for (int i = 0; i < 3; i++)
                    Art.Block(root, new(-.03f + i * .03f, .95f, .14f), new(.008f, 1.1f, .008f), "e8e4d8");
                Art.Cylinder(root, new(0, .02f, 0), .02f, .02f, .1f, "3a3d44");
                break;
        }
        return root;
    }

    // ---- Animals ----

    /// <summary>A round little animal: a body, a head with eyes and, as it is, ears, a beak or a snout.</summary>
    private static Node3D Critter(
        string name,
        float size,
        string fur,
        string belly,
        string? ears,
        string? beak,
        float bodyScale = 1
    )
    {
        var root = Root(name, size);
        Art.Ball(root, new(0, .3f * bodyScale, 0), new Vector3(.5f, .55f, .45f) * bodyScale, fur);
        Art.Ball(root, new(0, .27f * bodyScale, .12f * bodyScale), new Vector3(.36f, .42f, .26f) * bodyScale, belly);
        float head = .7f * bodyScale;
        Art.Ball(root, new(0, head, .04f), new(.38f, .36f, .36f), fur);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(root, new(side * .09f, head + .05f, .2f), new(.08f, .09f, .04f), "fbfbf7");
            Art.Ball(root, new(side * .09f, head + .05f, .22f), new(.045f, .05f, .03f), "1f1a17");
            if (ears != null)
                Art.Ball(root, new(side * .15f, head + .2f, 0), new(.16f, .18f, .06f), ears);
        }
        if (beak != null)
        {
            var bill = Art.Cylinder(root, new(0, head - .03f, .26f), .06f, .01f, .16f, beak);
            bill.RotationDegrees = new(90, 0, 0);
        }
        else
            Art.Ball(root, new(0, head - .05f, .2f), new(.07f, .05f, .05f), "3a2a24");
        return root;
    }

    /// <summary>A musician of the forest band, without his instrument (<see cref="Instrument"/> is put in his hands).</summary>
    internal static Node3D Musician(Instrument instrument, float size)
    {
        var root = instrument switch
        {
            Buildings.Instrument.Drum => Critter("Woodpecker", size, "2f2f35", "f6efe0", null, "3a3d44"),
            Buildings.Instrument.Triangle => Critter("Mouse", size, "a9a4a0", "e8dcd6", "e7a7b0", null),
            Buildings.Instrument.Flute => Critter("Nightingale", size, "9c7a52", "e8d9be", null, "d9a03a"),
            Buildings.Instrument.Trumpet => Critter("Drake", size, "f6efe0", "f6efe0", null, "f0a52a"),
            _ => Critter("Frog", size, "5fae3e", "c9e39a", null, null),
        };
        if (instrument == Buildings.Instrument.Drum)
            Art.Ball(root, new(0, .9f, -.05f), new(.22f, .1f, .26f), "d23b37");
        if (instrument == Buildings.Instrument.Trumpet)
            Art.Ball(root, new(0, .74f, -.02f), new(.39f, .22f, .37f), "2f7a4a");
        return root;
    }

    /// <summary>A singing animal: the mouse, the chick and the bird sing high, the cow, the bear and the frog low.</summary>
    internal static Node3D Animal(SingingAnimal animal, float size)
    {
        switch (animal)
        {
            case SingingAnimal.Mouse:
                return Critter("Mouse", size * .7f, "a9a4a0", "e8dcd6", "e7a7b0", null);
            case SingingAnimal.Chick:
                return Critter("Chick", size * .6f, "f5d63c", "f8e27a", null, "f08a24");
            case SingingAnimal.Bird:
                return Critter("Bird", size * .7f, "3f8fd1", "f2c933", null, "3a3d44");
            case SingingAnimal.Cow:
            {
                var cow = Critter("Cow", size * 1.2f, "fbfbf7", "fbfbf7", "fbfbf7", null, 1.2f);
                Art.Ball(cow, new(.15f, .45f, -.1f), new(.2f, .18f, .2f), "2a2a2e");
                Art.Ball(cow, new(-.12f, .3f, .1f), new(.18f, .16f, .2f), "2a2a2e");
                Art.Ball(cow, new(0, .76f, .2f), new(.2f, .14f, .14f), "e7a7b0");
                foreach (int side in new[] { -1, 1 })
                    Art.Cylinder(cow, new(side * .12f, 1.06f, 0), .03f, .01f, .14f, "e8dcc0");
                return cow;
            }
            case SingingAnimal.Bear:
                return Critter("Bear", size * 1.15f, "8a5a32", "c79a68", "8a5a32", null, 1.2f);
            default:
            {
                var frog = Root("Frog", size * .8f);
                Art.Ball(frog, new(0, .2f, 0), new(.6f, .36f, .56f), "5fae3e");
                Art.Ball(frog, new(0, .16f, .12f), new(.42f, .22f, .3f), "c9e39a");
                foreach (int side in new[] { -1, 1 })
                {
                    Art.Ball(frog, new(side * .15f, .4f, .16f), new(.16f, .16f, .16f), "5fae3e");
                    Art.Ball(frog, new(side * .15f, .44f, .23f), new(.08f, .08f, .04f), "1f1a17");
                    Art.Ball(frog, new(side * .3f, .06f, -.1f), new(.22f, .1f, .36f), "4a8f30");
                }
                return frog;
            }
        }
    }

    /// <summary>The music box of the lullaby: a little chest with a crank and a dancer on its lid.</summary>
    internal static Node3D MusicBox(float size)
    {
        var root = Root("MusicBox", size);
        Art.Block(root, new(0, .18f, 0), new(.5f, .36f, .36f), "c0396b");
        Art.Block(root, new(0, .38f, 0), new(.54f, .06f, .4f), "f2c933");
        Art.Ball(root, new(0, .5f, 0), new(.08f, .2f, .08f), "f6efe0");
        Art.Ball(root, new(0, .62f, 0), new(.08f, .08f, .08f), "f3c7a0");
        Art.Cylinder(root, new(.3f, .2f, 0), .02f, .02f, .12f, "f2c933").RotationDegrees = new(0, 0, 90);
        Art.Ball(root, new(.36f, .26f, 0), new(.05f, .05f, .05f), "f6efe0");
        return root;
    }

    /// <summary>The nest of the blackbird's chicks, with their three open beaks.</summary>
    internal static Node3D Nest(float size, out Node3D[] chicks)
    {
        var root = Root("Nest", size);
        Art.Cylinder(root, new(0, .15f, 0), .5f, .36f, .3f, "8a6a42");
        Art.Cylinder(root, new(0, .3f, 0), .42f, .42f, .04f, "5c4428");
        chicks = new Node3D[3];
        for (int i = 0; i < 3; i++)
        {
            var chick = new Node3D { Name = $"Chick{i}", Position = new((i - 1) * .22f, .32f, (i % 2) * .08f) };
            Art.Ball(chick, new(0, .08f, 0), new(.16f, .16f, .16f), "3a3438");
            var beak = Art.Cylinder(chick, new(0, .2f, 0), .05f, .01f, .1f, "f2c933");
            beak.RotationDegrees = new(-20, 0, 0);
            root.AddChild(chick);
            chicks[i] = chick;
        }
        return root;
    }

    /// <summary>A round bush, where the music box may hide.</summary>
    internal static Node3D Bush(float size, int kind)
    {
        var root = Root($"Bush{kind}", size);
        string green = kind % 2 == 0 ? "4f9a3c" : "5fae43";
        Art.Ball(root, new(0, .55f, 0), new(1.4f, 1.1f, 1.3f), green);
        Art.Ball(root, new(.45f, .45f, .2f), new(.9f, .8f, .9f), green);
        Art.Ball(root, new(-.4f, .5f, -.1f), new(.9f, .85f, .9f), green);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.3f + kind;
            var berry = new Vector3(Mathf.Sin(a) * .6f, .7f + (i % 2) * .3f, Mathf.Cos(a) * .55f);
            Art.Ball(root, berry, new(.1f, .1f, .1f), "e2463b");
        }
        return root;
    }

    /// <summary>The tortoise: slowly.</summary>
    internal static Node3D Tortoise(float size)
    {
        var root = Root("Tortoise", size);
        Art.Ball(root, new(0, .25f, 0), new(.8f, .42f, .95f), "7a9a3c");
        Art.Ball(root, new(0, .32f, 0), new(.6f, .3f, .7f), "9cbc52");
        Art.Ball(root, new(0, .22f, .52f), new(.24f, .22f, .26f), "b9c486");
        foreach (int side in new[] { -1, 1 })
            Art.Ball(root, new(side * .06f, .28f, .62f), new(.05f, .05f, .03f), "1f1a17");
        foreach (var (x, z) in new[] { (-.3f, .3f), (.3f, .3f), (-.3f, -.3f), (.3f, -.3f) })
            Art.Ball(root, new(x, .08f, z), new(.16f, .16f, .2f), "b9c486");
        return root;
    }

    /// <summary>The hare: fast.</summary>
    internal static Node3D Hare(float size)
    {
        var root = Root("Hare", size);
        var body = Art.Ball(root, new(0, .32f, 0), new(.4f, .38f, .7f), "b08a5c");
        body.RotationDegrees = new(-15, 0, 0);
        Art.Ball(root, new(0, .58f, .34f), new(.3f, .28f, .32f), "b08a5c");
        foreach (int side in new[] { -1, 1 })
        {
            var ear = Art.Ball(root, new(side * .07f, .9f, .26f), new(.09f, .42f, .06f), "b08a5c");
            ear.RotationDegrees = new(-25, 0, side * 8);
            Art.Ball(root, new(side * .09f, .62f, .48f), new(.05f, .05f, .03f), "1f1a17");
            Art.Ball(root, new(side * .14f, .1f, -.2f), new(.12f, .12f, .4f), "b08a5c");
        }
        Art.Ball(root, new(0, .36f, -.38f), new(.14f, .14f, .14f), "fbfbf7");
        return root;
    }

    /// <summary>A card of rhythm: a board with the beats as dots, a big one for <i>ta</i> and two small for <i>ti-ti</i>.</summary>
    internal static Node3D RhythmCard(int[] rhythm, float width)
    {
        var root = new Node3D { Name = "RhythmCard" };
        Art.Block(root, new(0, 0, 0), new(width, width * .42f, .06f), "f6efe0");
        Art.Block(root, new(0, 0, -.02f), new(width + .14f, width * .42f + .14f, .04f), "8a5a32");
        float step = width / (rhythm.Length + 1);
        for (int i = 0; i < rhythm.Length; i++)
        {
            float r = rhythm[i] == 2 ? width * .085f : width * .05f;
            var dot = Art.Cylinder(root, new(-width / 2 + step * (i + 1), 0, .04f), r, r, .03f, "2a2a2e");
            dot.RotationDegrees = new(90, 0, 0);
        }
        return root;
    }
}
