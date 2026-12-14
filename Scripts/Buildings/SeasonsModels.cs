using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>) built in code from balls, blocks and cylinders: the
/// twelve things of the year's basket, the animals that get ready for the winter, the signs of the weather board, the
/// clothes of the wardrobe, the thermometer, the kite, the bird box, the seeds, the apples, the leaves, the schoolbag and
/// the houses of the week. Each looks along +Z, about <c>size</c> metres big, standing on its origin.
/// </summary>
internal static class SeasonsModels
{
    public const string Wood = "b07a45",
        DarkWood = "7a5232",
        Snow = "f4f7fb",
        Leaf = "4f9a3c";

    /// <summary>The colours of the days of the week, Monday first.</summary>
    public static readonly string[] DayColors =
    {
        "e0433a",
        "f08a2c",
        "f2c933",
        "4f9a3c",
        "3a74d8",
        "9a5ad0",
        "e0609a",
    };

    /// <summary>The colours of the seasons' quarters: the ground and its sign.</summary>
    public static string GroundOf(Season season) =>
        season switch
        {
            Season.Spring => "a8d977",
            Season.Summer => "d8d46c",
            Season.Autumn => "c98a4b",
            _ => "eef2f6",
        };

    public static string ColorOf(Season season) =>
        season switch
        {
            Season.Spring => "7cc24a",
            Season.Summer => "f2c933",
            Season.Autumn => "e07a2c",
            _ => "6fa8dc",
        };

    private static Node3D Root(string name, float size) => new() { Name = name, Scale = Vector3.One * size };

    // ---- The year's basket ----

    /// <summary>A thing of the year's basket, about <paramref name="size"/> big.</summary>
    internal static Node3D Thing(YearThing thing, float size)
    {
        var root = Root(thing.ToString(), size);
        switch (thing)
        {
            case YearThing.Snowdrop:
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * .18f;
                    Art.Cylinder(root, new(x, .25f, 0), .02f, .02f, .5f, Leaf);
                    var bell = Art.Ball(root, new(x + .05f, .48f, 0), new(.1f, .14f, .1f), "fbfbf7");
                    bell.RotationDegrees = new(0, 0, -30);
                    Art.Ball(root, new(x - .06f, .2f, 0), new(.04f, .2f, .02f), Leaf);
                }
                break;
            case YearThing.EasterEgg:
                Art.Ball(root, new(0, .3f, 0), new(.4f, .55f, .4f), "e0609a");
                Art.Block(root, new(0, .3f, 0), new(.42f, .07f, .42f), "f2c933");
                Art.Block(root, new(0, .42f, 0), new(.38f, .04f, .38f), "3a74d8");
                Art.Block(root, new(0, .18f, 0), new(.36f, .04f, .36f), "fbfbf7");
                break;
            case YearThing.Chick:
                Art.Ball(root, new(0, .22f, 0), new(.4f, .36f, .4f), "f8dc3a");
                Art.Ball(root, new(0, .5f, .08f), new(.26f, .26f, .26f), "f8dc3a");
                Art.Ball(root, new(0, .5f, .24f), new(.08f, .06f, .1f), "f08a2c");
                foreach (int side in new[] { -1, 1 })
                    Art.Ball(root, new(side * .07f, .56f, .19f), new(.04f, .05f, .03f), "1f1a17");
                break;
            case YearThing.Strawberries:
                Art.Cylinder(root, new(0, .08f, 0), .35f, .3f, .16f, "fbfbf7");
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.Tau / 5;
                    var at = new Vector3(Mathf.Sin(a) * .16f, .24f, Mathf.Cos(a) * .16f);
                    Art.Ball(root, at, new(.16f, .2f, .16f), "e0433a");
                    Art.Ball(root, at + new Vector3(0, .1f, 0), new(.1f, .04f, .1f), Leaf);
                }
                break;
            case YearThing.IceCream:
                Art.Cylinder(root, new(0, .2f, 0), .02f, .14f, .4f, "e2b06a");
                Art.Ball(root, new(0, .45f, 0), new(.28f, .24f, .28f), "f59ac0");
                Art.Ball(root, new(0, .63f, 0), new(.24f, .2f, .24f), "fbf1e0");
                Art.Ball(root, new(0, .76f, 0), new(.08f, .08f, .08f), "e0433a");
                break;
            case YearThing.Bucket:
                Art.Cylinder(root, new(0, .2f, 0), .2f, .26f, .4f, "3a74d8");
                Art.Cylinder(root, new(0, .41f, 0), .27f, .27f, .03f, "f2c933");
                var spade = Art.Block(root, new(.22f, .45f, 0), new(.04f, .6f, .04f), "e0433a");
                spade.RotationDegrees = new(0, 0, -20);
                Art.Block(root, new(.3f, .18f, 0), new(.16f, .18f, .03f), "e0433a");
                break;
            case YearThing.Kite:
                Kite(root);
                break;
            case YearThing.Pumpkin:
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.Tau / 5;
                    Art.Ball(root, new(Mathf.Sin(a) * .1f, .24f, Mathf.Cos(a) * .1f), new(.3f, .42f, .3f), "f08a2c");
                }
                Art.Cylinder(root, new(0, .5f, 0), .04f, .03f, .14f, "5a7a2e");
                break;
            case YearThing.Chestnuts:
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.Tau / 4;
                    var at = new Vector3(Mathf.Sin(a) * .16f, .14f + (i == 0 ? .12f : 0), Mathf.Cos(a) * .16f);
                    Art.Ball(root, at, new(.22f, .2f, .2f), "6b3a1f");
                    Art.Ball(root, at + new Vector3(0, .08f, 0), new(.12f, .04f, .12f), "d9b98a");
                }
                break;
            case YearThing.Sled:
                foreach (int side in new[] { -1, 1 })
                {
                    Art.Block(root, new(side * .2f, .05f, 0), new(.05f, .05f, .9f), "8a8f96");
                    Art.Block(root, new(side * .2f, .12f, .45f), new(.05f, .2f, .05f), "8a8f96");
                }
                Art.Block(root, new(0, .2f, -.05f), new(.5f, .06f, .7f), "c9482c");
                break;
            case YearThing.Snowman:
                Snowman(root, 1);
                break;
            default:
                Art.Cylinder(root, new(0, .08f, 0), .1f, .1f, .16f, DarkWood);
                for (int i = 0; i < 3; i++)
                    Art.Cylinder(root, new(0, .25f + i * .2f, 0), .32f - i * .09f, .06f, .3f, "2f6b34");
                Art.Ball(root, new(0, .9f, 0), new(.1f, .1f, .1f), "f2c933");
                foreach (
                    var (x, y, c) in new[] { (.14f, .3f, "e0433a"), (-.12f, .45f, "3a74d8"), (.06f, .6f, "f59ac0") }
                )
                    Art.Ball(root, new(x, y, .12f), new(.06f, .06f, .06f), c);
                break;
        }
        return root;
    }

    /// <summary>A snowman of three balls with a carrot nose, coal eyes, a pot hat and a broom, one unit tall.</summary>
    internal static void Snowman(Node3D parent, float size)
    {
        var root = new Node3D { Name = "Snowman", Scale = Vector3.One * size };
        parent.AddChild(root);
        Art.Ball(root, new(0, .22f, 0), new(.46f, .44f, .46f), Snow);
        Art.Ball(root, new(0, .55f, 0), new(.34f, .32f, .34f), Snow);
        Art.Ball(root, new(0, .8f, 0), new(.24f, .24f, .24f), Snow);
        var nose = Art.Cylinder(root, new(0, .8f, .17f), .03f, .005f, .16f, "f08a2c");
        nose.RotationDegrees = new(90, 0, 0);
        foreach (int side in new[] { -1, 1 })
            Art.Ball(root, new(side * .06f, .85f, .11f), new(.04f, .04f, .03f), "1f1a17");
        Art.Cylinder(root, new(0, .97f, 0), .12f, .1f, .14f, "c9482c");
        for (int i = 0; i < 3; i++)
            Art.Ball(root, new(0, .47f + i * .08f, .16f), new(.03f, .03f, .02f), "1f1a17");
    }

    /// <summary>A kite: a diamond of two colours with a tail of bows.</summary>
    internal static void Kite(Node3D root)
    {
        var face = new Node3D { Position = new(0, .55f, 0) };
        root.AddChild(face);
        var top = Art.Block(face, new(0, .12f, 0), new(.32f, .32f, .02f), "e0433a");
        top.RotationDegrees = new(0, 0, 45);
        var bottom = Art.Block(face, new(0, -.14f, 0), new(.26f, .26f, .021f), "f2c933");
        bottom.RotationDegrees = new(0, 0, 45);
        Art.Block(face, new(0, -.02f, .01f), new(.02f, .6f, .02f), DarkWood);
        for (int i = 0; i < 3; i++)
            Art.Ball(face, new(.05f * (i % 2 == 0 ? 1 : -1), -.42f - i * .14f, 0), new(.08f, .05f, .03f), "3a74d8");
    }

    // ---- The tree's jobs ----

    internal static Node3D BirdBox(float size)
    {
        var root = Root("BirdBox", size);
        Art.Block(root, new(0, .3f, 0), new(.4f, .5f, .4f), Wood);
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(root, new(side * .12f, .6f, 0), new(.3f, .04f, .5f), "c9482c");
            roof.RotationDegrees = new(0, 0, side * -35);
        }
        Art.Cylinder(root, new(0, .36f, .2f), .07f, .07f, .02f, "2a1d12").RotationDegrees = new(90, 0, 0);
        return root;
    }

    internal static Node3D Apples(float size)
    {
        var root = Root("Apples", size);
        Art.Block(root, new(0, .12f, 0), new(.7f, .24f, .5f), Wood);
        for (int i = 0; i < 6; i++)
            Art.Ball(root, new(-.22f + (i % 3) * .22f, .3f, -.1f + (i / 3) * .2f), new(.18f, .18f, .18f), "e0433a");
        return root;
    }

    internal static Node3D Leaves(int count, float size)
    {
        var root = Root("Leaves", size);
        for (int i = 0; i < count; i++)
            Art.Ball(
                root,
                new(-.2f + i * .2f, .14f + (i % 2) * .05f, 0),
                new(.4f, .26f, .4f),
                i % 2 == 0 ? "e07a2c" : "c9482c"
            );
        return root;
    }

    internal static Node3D Seeds(float size)
    {
        var root = Root("Seeds", size);
        Art.Cylinder(root, new(0, .2f, 0), .22f, .26f, .4f, "d9b98a");
        Art.Ball(root, new(0, .42f, 0), new(.4f, .12f, .4f), "8a6a3a");
        for (int i = 0; i < 5; i++)
            Art.Ball(root, new(-.1f + i * .05f, .48f, (i % 2) * .05f), new(.05f, .03f, .04f), "2a1d12");
        return root;
    }

    internal static Node3D Schoolbag(float size)
    {
        var root = Root("Schoolbag", size);
        Art.Block(root, new(0, .3f, 0), new(.5f, .6f, .24f), "3a74d8");
        Art.Block(root, new(0, .42f, .13f), new(.52f, .3f, .04f), "f2c933");
        Art.Block(root, new(0, .66f, 0), new(.2f, .06f, .06f), "1f1a17");
        return root;
    }

    /// <summary>A big thermometer on a stand: its red column rises with <paramref name="warmth"/> (0 to 1).</summary>
    internal static Node3D Thermometer(float warmth, float size)
    {
        var root = Root("Thermometer", size);
        Art.Block(root, new(0, .55f, -.04f), new(.3f, 1.1f, .04f), "fbfbf7");
        Art.Ball(root, new(0, .12f, 0), new(.16f, .16f, .1f), "e0433a");
        Art.Block(root, new(0, .62f, 0), new(.06f, .9f, .04f), "dfe6ec");
        float column = Mathf.Clamp(warmth, .05f, 1) * .88f;
        Art.Block(root, new(0, .18f + column / 2, .01f), new(.05f, column, .04f), "e0433a");
        Art.Ball(root, new(.12f, 1.0f, 0), new(.08f, .08f, .02f), "f2c933");
        Art.Ball(root, new(.12f, .22f, 0), new(.08f, .08f, .02f), "6fa8dc");
        return root;
    }

    // ---- The animals ----

    /// <summary>An animal that gets ready for the winter, about <paramref name="size"/> big.</summary>
    internal static Node3D Animal(WinterAnimal animal, float size)
    {
        var root = Root(animal.ToString(), size);
        switch (animal)
        {
            case WinterAnimal.Hedgehog:
                Art.Ball(root, new(0, .2f, -.05f), new(.5f, .36f, .6f), "6b4a2e");
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8;
                    var spike = Art.Cylinder(
                        root,
                        new(Mathf.Sin(a) * .2f, .32f, -.1f + Mathf.Cos(a) * .2f),
                        .05f,
                        .005f,
                        .2f,
                        "3a2a1c"
                    );
                    spike.RotationDegrees = new(Mathf.Cos(a) * -40, 0, Mathf.Sin(a) * 40);
                }
                Art.Ball(root, new(0, .16f, .26f), new(.22f, .2f, .26f), "d9b98a");
                Art.Ball(root, new(0, .16f, .4f), new(.06f, .06f, .06f), "1f1a17");
                break;
            case WinterAnimal.Frog:
                Art.Ball(root, new(0, .14f, 0), new(.5f, .28f, .5f), "5fae3e");
                foreach (int side in new[] { -1, 1 })
                {
                    Art.Ball(root, new(side * .12f, .3f, .14f), new(.13f, .13f, .13f), "5fae3e");
                    Art.Ball(root, new(side * .12f, .33f, .2f), new(.06f, .06f, .04f), "1f1a17");
                    Art.Ball(root, new(side * .24f, .06f, -.1f), new(.18f, .08f, .3f), "4a8f30");
                }
                break;
            case WinterAnimal.Swallow:
            case WinterAnimal.Tit:
            {
                bool tit = animal == WinterAnimal.Tit;
                string back = tit ? "4f9a3c" : "1f2a4a";
                string belly = tit ? "f2c933" : "fbfbf7";
                Art.Ball(root, new(0, .25f, 0), new(.24f, .24f, .36f), back);
                Art.Ball(root, new(0, .22f, .04f), new(.2f, .2f, .28f), belly);
                Art.Ball(root, new(0, .38f, .16f), new(.18f, .18f, .18f), tit ? "1f1a17" : back);
                if (tit)
                    foreach (int side in new[] { -1, 1 })
                        Art.Ball(root, new(side * .07f, .38f, .2f), new(.06f, .06f, .04f), "fbfbf7");
                else
                    Art.Ball(root, new(0, .34f, .24f), new(.08f, .06f, .04f), "c9482c");
                Art.Ball(root, new(0, .38f, .27f), new(.04f, .03f, .06f), "2a2c30");
                foreach (int side in new[] { -1, 1 })
                {
                    var wing = Art.Ball(root, new(side * .14f, .28f, -.04f), new(.06f, .16f, .3f), back);
                    wing.RotationDegrees = new(0, 0, side * 20);
                }
                var tail = Art.Block(root, new(0, .24f, -.26f), new(tit ? .1f : .16f, .02f, .24f), back);
                tail.RotationDegrees = new(-15, 0, 0);
                break;
            }
            case WinterAnimal.Stork:
                foreach (int side in new[] { -1, 1 })
                    Art.Cylinder(root, new(side * .08f, .3f, 0), .02f, .02f, .6f, "e0433a");
                Art.Ball(root, new(0, .75f, 0), new(.36f, .34f, .56f), "fbfbf7");
                Art.Ball(root, new(0, .78f, -.16f), new(.38f, .2f, .3f), "1f1a17");
                var neck = Art.Cylinder(root, new(0, 1.0f, .2f), .05f, .05f, .4f, "fbfbf7");
                neck.RotationDegrees = new(25, 0, 0);
                Art.Ball(root, new(0, 1.2f, .28f), new(.14f, .14f, .16f), "fbfbf7");
                var beak = Art.Cylinder(root, new(0, 1.18f, .46f), .03f, .005f, .3f, "e0433a");
                beak.RotationDegrees = new(90, 0, 0);
                break;
            case WinterAnimal.Deer:
                foreach (var (x, z) in new[] { (-.12f, .2f), (.12f, .2f), (-.12f, -.22f), (.12f, -.22f) })
                    Art.Cylinder(root, new(x, .25f, z), .035f, .03f, .5f, "8a5a32");
                Art.Ball(root, new(0, .62f, 0), new(.3f, .3f, .62f), "a66a3a");
                Art.Ball(root, new(0, .6f, -.28f), new(.14f, .14f, .1f), "fbfbf7");
                var head = Art.Cylinder(root, new(0, .86f, .3f), .07f, .07f, .3f, "a66a3a");
                head.RotationDegrees = new(30, 0, 0);
                Art.Ball(root, new(0, 1.02f, .38f), new(.16f, .16f, .24f), "a66a3a");
                foreach (int side in new[] { -1, 1 })
                    Art.Ball(root, new(side * .1f, 1.12f, .32f), new(.06f, .12f, .04f), "8a5a32");
                Art.Ball(root, new(0, 1.0f, .5f), new(.05f, .05f, .05f), "1f1a17");
                break;
            default:
                Art.Ball(root, new(0, .22f, -.04f), new(.36f, .36f, .5f), "a3907a");
                Art.Ball(root, new(0, .42f, .2f), new(.24f, .24f, .26f), "a3907a");
                foreach (int side in new[] { -1, 1 })
                {
                    var ear = Art.Ball(root, new(side * .06f, .66f, .16f), new(.07f, .28f, .05f), "a3907a");
                    ear.RotationDegrees = new(-10, 0, side * 10);
                    Art.Ball(root, new(side * .08f, .46f, .3f), new(.04f, .05f, .03f), "1f1a17");
                }
                Art.Ball(root, new(0, .24f, -.3f), new(.12f, .12f, .12f), "fbfbf7");
                break;
        }
        return root;
    }

    // ---- The weather ----

    /// <summary>A sign of the weather board, a picture on a round white board.</summary>
    internal static Node3D WeatherSign(SkyWeather sky, float size)
    {
        var root = Root($"Weather{sky}", size);
        Art.Cylinder(root, new(0, 0, -.03f), .5f, .5f, .04f, "fbfbf7").RotationDegrees = new(90, 0, 0);
        switch (sky)
        {
            case SkyWeather.Sun:
                Art.Ball(root, new(0, 0, .02f), new(.4f, .4f, .06f), "f2c933");
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8;
                    var ray = Art.Block(
                        root,
                        new(Mathf.Sin(a) * .32f, Mathf.Cos(a) * .32f, .02f),
                        new(.05f, .14f, .03f),
                        "f08a2c"
                    );
                    ray.RotationDegrees = new(0, 0, -a * 180 / Mathf.Pi);
                }
                break;
            case SkyWeather.Rain:
            case SkyWeather.Storm:
            case SkyWeather.Snow:
            {
                string cloud = sky == SkyWeather.Storm ? "6b6f76" : "a9b4c0";
                foreach (var (x, y, r) in new[] { (-.16f, .08f, .2f), (.06f, .14f, .24f), (.22f, .06f, .17f) })
                    Art.Ball(root, new(x, y, .02f), new(r * 1.4f, r, .06f), cloud);
                if (sky == SkyWeather.Rain)
                    for (int i = 0; i < 3; i++)
                        Art.Ball(
                            root,
                            new(-.15f + i * .15f, -.2f - (i % 2) * .06f, .03f),
                            new(.05f, .09f, .03f),
                            "3a74d8"
                        );
                else if (sky == SkyWeather.Storm)
                {
                    var bolt = Art.Block(root, new(.02f, -.2f, .04f), new(.06f, .26f, .03f), "f2c933");
                    bolt.RotationDegrees = new(0, 0, 25);
                }
                else
                    for (int i = 0; i < 3; i++)
                        Snowflake(root, new(-.15f + i * .15f, -.22f - (i % 2) * .06f, .03f), .09f);
                break;
            }
            default:
                for (int i = 0; i < 3; i++)
                {
                    var swirl = Art.Block(
                        root,
                        new(-.04f + (i == 1 ? .08f : 0), .16f - i * .16f, .02f),
                        new(.6f - i * .1f, .05f, .03f),
                        "3a74d8"
                    );
                    Art.Ball(
                        root,
                        new(.26f - i * .05f + (i == 1 ? .08f : 0), .2f - i * .16f, .02f),
                        new(.08f, .08f, .03f),
                        "3a74d8"
                    );
                    swirl.RotationDegrees = new(0, 0, 0);
                }
                break;
        }
        return root;
    }

    /// <summary>A six-armed snowflake of thin blocks.</summary>
    internal static void Snowflake(Node3D parent, Vector3 at, float radius, string color = "6fa8dc")
    {
        for (int i = 0; i < 3; i++)
        {
            var arm = Art.Block(parent, at, new(radius * .25f, radius * 2, .02f), color);
            arm.RotationDegrees = new(0, 0, i * 60);
        }
    }

    // ---- The clothes ----

    /// <summary>The colour of a piece of clothing.</summary>
    public static string ColorOf(Clothes clothes) =>
        clothes switch
        {
            Clothes.WinterHat => "c9482c",
            Clothes.Scarf => "e0609a",
            Clothes.Mittens => "c9482c",
            Clothes.WinterJacket => "3a74d8",
            Clothes.SnowBoots => "6b4a2e",
            Clothes.Cap => "f2c933",
            Clothes.TShirt => "f08a2c",
            Clothes.Shorts => "4f9a3c",
            Clothes.Sandals => "b07a45",
            Clothes.Raincoat => "f2c933",
            Clothes.Umbrella => "9a5ad0",
            Clothes.Wellies => "2f8a4a",
            Clothes.Joggers => "6b6f76",
            Clothes.Hoodie => "7cc24a",
            Clothes.Trainers => "fbfbf7",
            _ => "3a74d8",
        };

    /// <summary>A piece of clothing as it lies on the trailer or hangs in the wardrobe.</summary>
    internal static Node3D Piece(Clothes clothes, float size)
    {
        var root = Root(clothes.ToString(), size);
        string c = ColorOf(clothes);
        switch (SeasonsPlans.SlotOf(clothes))
        {
            case ClothesSlot.Head:
                Art.Ball(root, new(0, .15f, 0), new(.4f, .3f, .4f), c);
                if (clothes == Clothes.WinterHat)
                    Art.Ball(root, new(0, .33f, 0), new(.14f, .14f, .14f), "fbfbf7");
                if (clothes == Clothes.Cap)
                    Art.Block(root, new(0, .06f, .24f), new(.3f, .03f, .22f), c);
                break;
            case ClothesSlot.Neck:
                Art.Block(root, new(0, .06f, 0), new(.8f, .1f, .16f), c);
                Art.Block(root, new(.3f, .06f, .2f), new(.14f, .1f, .3f), "fbfbf7");
                break;
            case ClothesSlot.Hands:
                if (clothes == Clothes.Umbrella)
                {
                    Art.Cylinder(root, new(0, .5f, 0), .02f, .02f, 1, DarkWood);
                    Art.Cylinder(root, new(0, .95f, 0), .55f, .02f, .3f, c);
                }
                else
                    foreach (int side in new[] { -1, 1 })
                    {
                        Art.Ball(root, new(side * .16f, .12f, 0), new(.2f, .24f, .1f), c);
                        Art.Ball(root, new(side * .25f, .16f, 0), new(.07f, .1f, .07f), c);
                    }
                break;
            case ClothesSlot.Body:
                Art.Block(root, new(0, .3f, 0), new(.5f, .55f, .2f), c);
                foreach (int side in new[] { -1, 1 })
                {
                    var sleeve = Art.Block(
                        root,
                        new(side * .32f, .4f, 0),
                        new(.16f, clothes == Clothes.TShirt ? .16f : .4f, .16f),
                        c
                    );
                    sleeve.RotationDegrees = new(0, 0, side * 25);
                }
                if (clothes == Clothes.Hoodie || clothes == Clothes.Raincoat)
                    Art.Ball(root, new(0, .62f, -.06f), new(.26f, .16f, .2f), c);
                break;
            case ClothesSlot.Legs:
                Art.Block(root, new(0, .52f, 0), new(.44f, .12f, .2f), c);
                foreach (int side in new[] { -1, 1 })
                    Art.Block(
                        root,
                        new(side * .12f, clothes == Clothes.Shorts ? .36f : .24f, 0),
                        new(.18f, clothes == Clothes.Shorts ? .24f : .5f, .18f),
                        c
                    );
                break;
            default:
                foreach (int side in new[] { -1, 1 })
                {
                    float high = clothes is Clothes.SnowBoots or Clothes.Wellies ? .3f : .1f;
                    Art.Block(root, new(side * .14f, high / 2, .05f), new(.16f, high, .3f), c);
                    if (clothes == Clothes.Sandals)
                        Art.Block(root, new(side * .14f, .02f, .05f), new(.18f, .03f, .34f), "6b4a2e");
                }
                break;
        }
        return root;
    }

    // ---- The houses of the week ----

    /// <summary>A little house of a day: its colour, its dots over the door, a schoolbag or a hammock and flags.</summary>
    internal static Node3D House(int day)
    {
        var root = new Node3D { Name = $"House{day}" };
        string c = DayColors[day];
        Art.Block(root, new(0, 1.3f, 0), new(4, 2.6f, 3), "fbf6ea");
        Art.Block(root, new(0, 1.3f, -1.52f), new(4.02f, 2.6f, .02f), c);
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(root, new(side * 1.05f, 3.05f, 0), new(2.6f, .2f, 3.4f), c);
            roof.RotationDegrees = new(0, 0, side * -32);
        }
        // The door looks toward the street (−Z of the house), with the day's dots over it.
        Art.Block(root, new(0, .9f, -1.55f), new(1, 1.8f, .06f), DarkWood);
        for (int i = 0; i < day + 1; i++)
        {
            float x = (i - day / 2f) * .42f;
            Art.Ball(root, new(x, 2.25f, -1.58f), new(.3f, .3f, .06f), "fbfbf7");
            Art.Ball(root, new(x, 2.25f, -1.6f), new(.2f, .2f, .04f), c);
        }
        return root;
    }
}
