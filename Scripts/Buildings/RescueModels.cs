using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The parts of the rescue station (<c>docs/RESCUE_PLAN.md</c>) that more than one node uses: a hydrant, a haystack with
/// its flames and smoke, the little animals who call for help and the young who get lost, the three loads of the trailer
/// (a tank with a hose, a stretcher, a little cage with a cushion), the cars parked in the garages, a sign that lies flat
/// on a wall. It makes no sounds: the game's voice says them (<see cref="RescueSound"/>).
/// </summary>
internal static class RescueModels
{
    // ---- Models ----

    /// <summary>A sign that lies flat on a wall and faces +Z, readable from in front only.</summary>
    internal static Label3D FlatSign(Node3D parent, Vector3 position, string text, int size, string color)
    {
        var label = new Label3D
        {
            Position = position,
            Text = text,
            FontSize = size,
            PixelSize = .014f,
            OutlineSize = 10,
            OutlineModulate = new Color("1d1f24"),
            Modulate = new Color(color),
            Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
            DoubleSided = false,
            Layers = Art.SignLayer,
        };
        parent.AddChild(label);
        return label;
    }

    /// <summary>A red hydrant on the ground at the node's origin, its outlets to the sides.</summary>
    internal static Node3D Hydrant(Node3D parent, Vector3 position)
    {
        var hydrant = new Node3D { Name = "Hydrant", Position = position };
        parent.AddChild(hydrant);
        const string red = "d8352a";
        Art.Cylinder(hydrant, new Vector3(0, .5f, 0), .2f, .17f, 1, red);
        Art.Cylinder(hydrant, new Vector3(0, .06f, 0), .28f, .28f, .12f, red);
        Art.Ball(hydrant, new Vector3(0, 1.02f, 0), new Vector3(.38f, .26f, .38f), red);
        Art.Cylinder(hydrant, new Vector3(0, 1.17f, 0), .06f, .06f, .12f, "f4f2ec");
        foreach (int side in new[] { -1, 1 })
        {
            var outlet = Art.Cylinder(hydrant, new Vector3(side * .26f, .72f, 0), .08f, .08f, .2f, red);
            outlet.RotationDegrees = new Vector3(0, 0, 90);
            var cap = Art.Cylinder(hydrant, new Vector3(side * .37f, .72f, 0), .09f, .09f, .04f, "f4f2ec");
            cap.RotationDegrees = new Vector3(0, 0, 90);
        }
        return hydrant;
    }

    /// <summary>A round haystack, golden, with a rounded top.</summary>
    internal static Node3D Haystack(Node3D parent)
    {
        var stack = new Node3D { Name = "Haystack" };
        parent.AddChild(stack);
        Art.Cylinder(stack, new Vector3(0, .8f, 0), 1.9f, 1.8f, 1.6f, "e3bd4f");
        // Art.Ball takes radii: a dome as wide as the base, its top at 2.7 m, under the flames.
        Art.Ball(stack, new Vector3(0, 1.6f, 0), new Vector3(1.9f, 1.1f, 1.9f), "e8c45a");
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6;
            var straw = Art.Block(
                stack,
                new Vector3(Mathf.Sin(a) * 1.85f, .5f, Mathf.Cos(a) * 1.85f),
                new Vector3(.05f, .5f, .05f),
                "c99d3a"
            );
            straw.RotationDegrees = new Vector3(0, 0, 20);
        }
        return stack;
    }

    /// <summary>Flames on top of a haystack: tongues of orange and yellow that shine by themselves.</summary>
    internal static Node3D Flames(Node3D parent)
    {
        var flames = new Node3D { Name = "Flames", Position = new Vector3(0, 2.2f, 0) };
        parent.AddChild(flames);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.Tau / 7;
            float r = i == 0 ? 0 : 1;
            var tongue = new MeshInstance3D
            {
                Name = $"Tongue{i}",
                Mesh = new CylinderMesh
                {
                    BottomRadius = i == 0 ? .8f : .5f,
                    TopRadius = 0,
                    Height = i == 0 ? 2.6f : 1.6f,
                    RadialSegments = 8,
                },
                Position = new Vector3(Mathf.Sin(a) * r, i == 0 ? 1.1f : .6f, Mathf.Cos(a) * r),
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(i % 2 == 0 ? "ff7a1f" : "ffc22e").SrgbToLinear(),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            flames.AddChild(tongue);
        }
        return flames;
    }

    /// <summary>The colour of the smoke of a burning stack, and of the steam once it is out.</summary>
    internal const string SmokeGrey = "c4c1bc",
        SteamWhite = "f6f8fa";

    /// <summary>A column of round puffs of smoke over a fire; <see cref="RescueScenes"/> lets them rise.</summary>
    internal static MeshInstance3D[] Smoke(Node3D parent, int puffs)
    {
        var smoke = new MeshInstance3D[puffs];
        for (int i = 0; i < puffs; i++)
        {
            // Light grey, never black: a fire in a children's game must not frighten.
            var puff = Art.Ball(parent, Vector3.Zero, Vector3.One, SmokeGrey);
            puff.Name = $"Puff{i}";
            puff.MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(SmokeGrey).SrgbToLinear() with { A = .55f },
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 1,
            };
            puff.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            smoke[i] = puff;
        }
        return smoke;
    }

    /// <summary>The colours of an animal: fur, belly and the colour of its nose or bill.</summary>
    private static (string Fur, string Belly, string Nose) Colours(RescueAnimal animal) =>
        animal switch
        {
            RescueAnimal.Hedgehog => ("8a6a4a", "e8d2b0", "2a2c30"),
            RescueAnimal.Bunny => ("b49b82", "f4eee2", "e59aa3"),
            RescueAnimal.Fox => ("e0782e", "fbf3e6", "2a2c30"),
            _ => ("a7825a", "d9c09a", "f0b93a"),
        };

    /// <summary>
    /// A little animal sitting up and facing +Z, about a metre tall at <paramref name="size"/> 1: a hedgehog with its
    /// spines, a hare with long ears, a fox with a white-tipped tail or a duck with its bill. A young one is drawn smaller.
    /// </summary>
    internal static Node3D Animal(Node3D parent, RescueAnimal animal, float size)
    {
        var root = new Node3D { Name = animal.ToString(), Scale = Vector3.One * size };
        parent.AddChild(root);
        var (fur, belly, nose) = Colours(animal);
        Art.Ball(root, new Vector3(0, .38f, 0), new Vector3(.62f, .7f, .55f), fur);
        Art.Ball(root, new Vector3(0, .36f, .18f), new Vector3(.42f, .5f, .3f), belly);
        Art.Ball(root, new Vector3(0, .86f, .06f), new Vector3(.46f, .42f, .44f), fur);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(root, new Vector3(side * .1f, .92f, .26f), new Vector3(.07f, .08f, .05f), "fbf8f0");
            Art.Ball(root, new Vector3(side * .1f, .92f, .285f), Vector3.One * .04f, "1f1d1a");
            Art.Ball(root, new Vector3(side * .14f, .1f, .16f), new Vector3(.14f, .1f, .2f), fur);
        }
        switch (animal)
        {
            case RescueAnimal.Hedgehog:
                Art.Ball(root, new Vector3(0, .82f, .26f), new Vector3(.18f, .14f, .24f), belly);
                Art.Ball(root, new Vector3(0, .84f, .38f), Vector3.One * .06f, nose);
                for (int i = 0; i < 14; i++)
                {
                    float a = i * Mathf.Tau / 14;
                    var spine = Art.Cylinder(
                        root,
                        new Vector3(Mathf.Sin(a) * .26f, .55f + (i % 3) * .12f, -.1f + Mathf.Cos(a) * .2f),
                        .05f,
                        0,
                        .26f,
                        "4a3a2a"
                    );
                    spine.RotationDegrees = new Vector3(-60 + Mathf.Cos(a) * 30, Mathf.RadToDeg(a), 0);
                }
                break;
            case RescueAnimal.Bunny:
                Art.Ball(root, new Vector3(0, .82f, .24f), Vector3.One * .05f, nose);
                foreach (int side in new[] { -1, 1 })
                {
                    var ear = Art.Ball(root, new Vector3(side * .1f, 1.24f, 0), new Vector3(.1f, .4f, .06f), fur);
                    ear.RotationDegrees = new Vector3(0, 0, -side * 10);
                }
                Art.Ball(root, new Vector3(0, .26f, -.3f), Vector3.One * .14f, "fbf8f0");
                break;
            case RescueAnimal.Fox:
                Art.Ball(root, new Vector3(0, .8f, .26f), new Vector3(.16f, .12f, .2f), belly);
                Art.Ball(root, new Vector3(0, .82f, .36f), Vector3.One * .05f, nose);
                foreach (int side in new[] { -1, 1 })
                {
                    var ear = Art.Cylinder(root, new Vector3(side * .15f, 1.12f, .02f), .09f, 0, .22f, fur);
                    ear.RotationDegrees = new Vector3(0, 0, -side * 12);
                }
                var tail = Art.Ball(root, new Vector3(.18f, .26f, -.4f), new Vector3(.2f, .2f, .5f), fur);
                tail.RotationDegrees = new Vector3(0, 30, 0);
                Art.Ball(root, new Vector3(.3f, .26f, -.6f), Vector3.One * .14f, "fbf8f0");
                break;
            default:
                Art.Block(root, new Vector3(0, .82f, .3f), new Vector3(.2f, .06f, .2f), nose);
                foreach (int side in new[] { -1, 1 })
                {
                    var wing = Art.Ball(
                        root,
                        new Vector3(side * .3f, .44f, -.04f),
                        new Vector3(.12f, .36f, .4f),
                        "8a6a46"
                    );
                    wing.RotationDegrees = new Vector3(0, 0, side * 8);
                }
                Art.Block(root, new Vector3(0, .38f, -.36f), new Vector3(.2f, .1f, .16f), fur);
                break;
        }
        return root;
    }

    /// <summary>A white bandage round the left front paw of a little animal, and a plaster on its head.</summary>
    internal static void Bandage(Node3D animal)
    {
        Art.Cylinder(animal, new Vector3(-.14f, .12f, .18f), .1f, .1f, .14f, "fbfbf7").RotationDegrees = new(90, 0, 0);
        var plaster = Art.Block(animal, new Vector3(.12f, 1.02f, .2f), new Vector3(.14f, .05f, .03f), "f2d2b0");
        plaster.RotationDegrees = new Vector3(0, 0, 30);
    }

    /// <summary>A blue tear under the eye of a young one who cries.</summary>
    internal static MeshInstance3D Tear(Node3D animal) =>
        Art.Ball(animal, new Vector3(.11f, .8f, .28f), new Vector3(.04f, .07f, .03f), "5fb6f0");

    /// <summary>The tank of the fire brigade's trailer: a red barrel lying along the bed, a white band and a hose reel.</summary>
    internal static Node3D Tank()
    {
        var tank = new Node3D { Name = "RescueTank" };
        var barrel = Art.Cylinder(tank, new Vector3(0, .55f, 0), .55f, .55f, 1.9f, "d8352a");
        barrel.RotationDegrees = new Vector3(90, 0, 0);
        var band = Art.Cylinder(tank, new Vector3(0, .55f, 0), .57f, .57f, .2f, "f4f2ec");
        band.RotationDegrees = new Vector3(90, 0, 0);
        var reel = Art.Cylinder(tank, new Vector3(0, 1.2f, .5f), .3f, .3f, .3f, "f2c23a");
        reel.RotationDegrees = new Vector3(0, 0, 90);
        Art.Cylinder(tank, new Vector3(0, 1.2f, .5f), .16f, .16f, .34f, "3a3d44").RotationDegrees = new(0, 0, 90);
        return tank;
    }

    /// <summary>The ambulance's stretcher under a little white roof with a red cross, with the patient on it.</summary>
    internal static Node3D Stretcher(RescueAnimal patient)
    {
        var stretcher = new Node3D { Name = "RescueStretcher" };
        Art.Block(stretcher, new Vector3(0, .32f, 0), new Vector3(.9f, .14f, 1.8f), "fbfbf7");
        Art.Block(stretcher, new Vector3(0, .42f, -.62f), new Vector3(.6f, .12f, .36f), "e8e4da");
        foreach (int side in new[] { -1, 1 })
            Art.Block(stretcher, new Vector3(side * .5f, .9f, 0), new Vector3(.06f, 1.2f, .06f), "c9ccd2");
        Art.Block(stretcher, new Vector3(0, 1.5f, 0), new Vector3(1.1f, .06f, 1.9f), "fbfbf7");
        Art.Block(stretcher, new Vector3(0, 1.54f, 0), new Vector3(.5f, .03f, .14f), "d8352a");
        Art.Block(stretcher, new Vector3(0, 1.54f, 0), new Vector3(.14f, .03f, .5f), "d8352a");
        var animal = Animal(stretcher, patient, .55f);
        animal.Position = new Vector3(0, .4f, .2f);
        animal.RotationDegrees = new Vector3(0, 180, 0);
        Bandage(animal);
        return stretcher;
    }

    /// <summary>The police's little cage with a soft cushion and an open door, with the young one inside.</summary>
    internal static Node3D Cage(RescueAnimal young)
    {
        var cage = new Node3D { Name = "RescueCage" };
        Art.Block(cage, new Vector3(0, .3f, 0), new Vector3(1.1f, .1f, 1.2f), "2f62c9");
        Art.Block(cage, new Vector3(0, .4f, 0), new Vector3(.9f, .12f, 1), "f2a6c0");
        Art.Block(cage, new Vector3(0, 1.4f, 0), new Vector3(1.1f, .08f, 1.2f), "2f62c9");
        for (int i = 0; i < 5; i++)
            foreach (int side in new[] { -1, 1 })
                Art.Block(cage, new Vector3(side * .52f, .85f, -.5f + i * .25f), new Vector3(.04f, 1, .04f), "f4f2ec");
        var animal = Animal(cage, young, .42f);
        animal.Position = new Vector3(0, .45f, 0);
        animal.RotationDegrees = new Vector3(0, 180, 0);
        return cage;
    }

    /// <summary>
    /// The car of a service parked in its garage, facing +Z out of the door: the fire engine red with a white ladder, the
    /// ambulance yellow with a green band, the police car white with a blue band; each with a blue light on its roof,
    /// returned so that it can blink.
    /// </summary>
    internal static MeshInstance3D ParkedCar(Node3D parent, RescueService service)
    {
        string body = service switch
        {
            RescueService.Fire => "d8352a",
            RescueService.Ambulance => "f1dc3c",
            _ => "f4f2ec",
        };
        string band = service switch
        {
            RescueService.Fire => "f4f2ec",
            RescueService.Ambulance => "3fa34d",
            _ => "2f62c9",
        };
        bool big = service != RescueService.Police;
        float length = big ? 6 : 4.4f,
            height = big ? 2.6f : 1.5f;
        Art.Block(parent, new Vector3(0, .5f + height / 2, 0), new Vector3(2.3f, height, length), body);
        Art.Block(parent, new Vector3(0, .5f + height * .45f, 0), new Vector3(2.34f, .3f, length + .04f), band);
        Art.Block(
            parent,
            new Vector3(0, .5f + height * .72f, length / 2 - .25f),
            new Vector3(2, height * .3f, .1f),
            "bfe3f5"
        );
        if (service == RescueService.Fire)
        {
            Art.Block(parent, new Vector3(-.5f, .55f + height, -.3f), new Vector3(.12f, .12f, length - 1), "f4f2ec");
            Art.Block(parent, new Vector3(.5f, .55f + height, -.3f), new Vector3(.12f, .12f, length - 1), "f4f2ec");
            for (int i = 0; i < 8; i++)
                Art.Block(
                    parent,
                    new Vector3(0, .55f + height, -length / 2 + .8f + i * .6f),
                    new Vector3(1, .08f, .08f),
                    "f4f2ec"
                );
        }
        if (service == RescueService.Ambulance)
        {
            Art.Block(parent, new Vector3(1.18f, .5f + height * .7f, 0), new Vector3(.03f, .6f, .2f), "d8352a");
            Art.Block(parent, new Vector3(1.18f, .5f + height * .7f, 0), new Vector3(.03f, .2f, .6f), "d8352a");
        }
        foreach (float z in new[] { -length / 2 + .9f, length / 2 - .9f })
        foreach (int side in new[] { -1, 1 })
        {
            var wheel = Art.Cylinder(parent, new Vector3(side * 1.12f, .45f, z), .45f, .45f, .3f, "2a2c30");
            wheel.RotationDegrees = new Vector3(0, 0, 90);
        }
        var light = Art.Lamp(
            parent,
            new Vector3(0, .62f + height, length / 2 - 1.2f),
            new Vector3(1.2f, .22f, .3f),
            "3a6fff"
        );
        return light;
    }
}
