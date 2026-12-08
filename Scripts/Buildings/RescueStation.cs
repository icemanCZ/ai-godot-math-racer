using System.Collections.Generic;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>The pads of the yard that can glow gold: the three garages, the hydrant and the infirmary.</summary>
internal enum RescuePad
{
    Fire,
    Ambulance,
    Police,
    Hydrant,
    Infirmary,
}

/// <summary>
/// A sound of the station or of a place it rides out to. None is a recorded or generated sound: the game's voice says
/// each one (a siren "húúú húúú", the phone "crrr", a cry "au"), as a child would say it.
/// </summary>
internal enum RescueSound
{
    FireSiren,
    AmbulanceSiren,
    PoliceSiren,
    Ring,
    Busy,
    Knock,
    Water,
    Cry,
    Ouch,
}

/// <summary>
/// The rescue station of the St. Bernard rescuer (<c>docs/RESCUE_PLAN.md</c>): a paved yard behind a fence with a wide
/// gate, the building at its far side with three garages, each behind a door of its colour with its number over it and
/// its car inside (the doors roll up when a car stops on the pad in front of them), the tower of 112 on the roof with a
/// siren and a blue lamp, the infirmary with the red cross, the red hydrant, and the big phone on its post beside the St.
/// Bernard, which rings. The ground is not levelled: the yard lies on it as it is. The node stands at
/// <see cref="RescueSite.Road"/>, turned by <see cref="RescueSite.Yaw"/>, so its frame is the yard's (X across, Z along).
/// </summary>
public partial class RescueStation : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Node3D[] doors = new Node3D[3];
    private readonly float[] doorOpen = new float[3];
    private readonly bool[] doorWanted = new bool[3];
    private readonly MeshInstance3D[] carLights = new MeshInstance3D[3];
    private readonly MeshInstance3D[] glows = new MeshInstance3D[5];
    private readonly Node3D phone = new() { Name = "Phone" };
    private readonly Node3D handset = new() { Name = "Handset" };
    private readonly MeshInstance3D towerLamp;
    private readonly Node3D flag = new() { Name = "CardFlag", Visible = false };
    private float time;
    private float ringRest;
    private float flash;
    private RescuePad? flashPad;
    private RescuePad? glowPad;

    internal RescueSite Site { get; }

    /// <summary>Says a sound of the station aloud; the game sets it.</summary>
    internal System.Action<RescueSound>? Sounded { get; set; }

    /// <summary>The building, the fence, the infirmary, the hydrant and the phone, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The St. Bernard, who stands beside the gate.</summary>
    internal Character? Rescuer { get; set; }

    /// <summary>The stamps of the card, for the puppy (<see cref="RescuePlans.Lessons"/> bring it).</summary>
    internal int Stamps { get; set; }

    /// <summary>Whether the phone rings now.</summary>
    internal bool Ringing { get; private set; }

    /// <summary>Whether the blue lamp of the tower of 112 is lit.</summary>
    internal bool TowerLit { get; private set; }

    /// <summary>How many times a door stayed shut with a knock, for the checks.</summary>
    internal int Knocks { get; private set; }

    /// <summary>How many times a number dialled was busy, for the checks.</summary>
    internal int Busies { get; private set; }

    /// <summary>How many times a siren sounded at the station, for the checks.</summary>
    internal int Sirens { get; private set; }

    /// <summary>The pad that glows gold, or null.</summary>
    internal RescuePad? GlowPad => glowPad;

    internal bool FlagShown => flag.Visible;

    internal RescueStation(RescueSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "RescueStation";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildGarages();
        towerLamp = BuildTower();
        BuildInfirmary();
        var hydrant = RescueModels.Hydrant(Solid, At(RescuePlans.Hydrant));
        hydrant.RotationDegrees = new Vector3(0, 90, 0);
        Obstacles.Box(Solid, At(RescuePlans.Hydrant) + Vector3.Up * .6f, new Vector3(.8f, 1.2f, .8f));
        BuildPhone();
        BuildFlag();
    }

    /// <summary>Height above the node of the ground under a point of the yard's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the yard's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What the lessons show ----

    /// <summary>Rolls a garage door up or down; the car inside blinks while it is up.</summary>
    internal void OpenDoor(RescueService service, bool open) => doorWanted[(int)service] = open;

    internal bool DoorOpen(RescueService service) => doorWanted[(int)service];

    /// <summary>The siren of a service sounds at the station.</summary>
    internal void Siren(RescueService service)
    {
        Sounded?.Invoke(RescueSound.FireSiren + (int)service);
        Sirens++;
    }

    /// <summary>A pad glows gold, or none.</summary>
    internal void Glow(RescuePad? pad) => glowPad = pad;

    /// <summary>A pad blinks gold for a moment: the door wanted, after a stop at another.</summary>
    internal void Blink(RescuePad pad)
    {
        flashPad = pad;
        flash = 2.4f;
    }

    /// <summary>A door that stays shut: a knock.</summary>
    internal void Knock()
    {
        Sounded?.Invoke(RescueSound.Knock);
        Knocks++;
    }

    /// <summary>The phone rings and shakes until it is answered, or stops.</summary>
    internal void Ring(bool ringing)
    {
        Ringing = ringing;
        ringRest = 0;
    }

    /// <summary>The busy tone of a number that is not the one wanted.</summary>
    internal void Busy()
    {
        Sounded?.Invoke(RescueSound.Busy);
        Busies++;
    }

    /// <summary>The blue lamp of the tower of 112 shines, or not.</summary>
    internal void LightTower(bool lit) => TowerLit = lit;

    internal void SetComplete(bool complete) => flag.Visible = complete;

    internal void Tick(float delta)
    {
        time += delta;
        for (int i = 0; i < 3; i++)
        {
            doorOpen[i] = Mathf.MoveToward(doorOpen[i], doorWanted[i] ? 1 : 0, delta * 1.2f);
            float open = doorOpen[i];
            doors[i].Position = new Vector3(
                doors[i].Position.X,
                Floor(RescuePlans.GarageAcross[i], RescuePlans.BuildingFront)
                    + RescuePlans.DoorHeight / 2
                    + open * (RescuePlans.DoorHeight - .5f),
                doors[i].Position.Z
            );
            doors[i].Scale = new Vector3(1, Mathf.Max(.08f, 1 - open * .92f), 1);
            carLights[i].Visible = open > .3f && Mathf.PosMod(time * 3, 1) < .5f;
        }
        towerLamp.Visible = TowerLit && Mathf.PosMod(time * 2.5f, 1) < .6f;
        if (flash > 0)
            flash = Mathf.Max(0, flash - delta);
        for (int i = 0; i < glows.Length; i++)
        {
            bool blinking = flash > 0 && flashPad == (RescuePad)i && Mathf.PosMod(flash * 3, 1) < .5f;
            glows[i].Visible = glowPad == (RescuePad)i || blinking;
        }
        if (Ringing)
        {
            ringRest -= delta;
            if (ringRest <= 0)
            {
                Sounded?.Invoke(RescueSound.Ring);
                ringRest = 2.6f;
            }
            handset.Rotation = new Vector3(0, 0, Mathf.Sin(time * 40) * .12f);
        }
        else
            handset.Rotation = Vector3.Zero;
    }

    // ---- The paint on the ground ----

    /// <summary>
    /// The paving of the yard and of the way in, a pad of the colour of each garage in front of its door, the white pad
    /// with a red cross in front of the infirmary and the red pad by the hydrant, and the white lines between them: one mesh
    /// with a colour per vertex, each layer a little above the one under it.
    /// </summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = RescuePlans.FenceAcross;
        Rect(surface, -A, RescuePlans.FenceNear, A, RescuePlans.BuildingFront, "c9c4ba", .03f);
        Rect(surface, -RescuePlans.GateHalf, 2.5f, RescuePlans.GateHalf, RescuePlans.FenceNear, "c9c4ba", .03f);
        for (int i = 0; i < 3; i++)
        {
            var pad = RescuePlans.GaragePad((RescueService)i);
            var color = new Color(RescuePlans.Colors[i]).Lerp(new Color("c9c4ba"), .35f).ToHtml(false);
            Pad(surface, pad, color);
        }
        Pad(surface, RescuePlans.HydrantPad, "e9a59f");
        Pad(surface, RescuePlans.InfirmaryPad, "f4f2ec");
        var cross = RescuePlans.InfirmaryPad;
        Rect(surface, cross.X - .4f, cross.Y - 1.4f, cross.X + .4f, cross.Y + 1.4f, "d8352a", .1f);
        Rect(surface, cross.X - 1.4f, cross.Y - .4f, cross.X + 1.4f, cross.Y + .4f, "d8352a", .1f);
        // A white line between the garages, from their doors out into the yard.
        foreach (float x in new[] { 5.5f, -5.5f })
            Rect(surface, x - .12f, RescuePlans.BuildingFront - 9, x + .12f, RescuePlans.BuildingFront, "f4f2ec", .08f);
        AddChild(
            new MeshInstance3D
            {
                Name = "Paint",
                Mesh = surface.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = .95f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
    }

    private void Pad(SurfaceTool surface, Vector2 pad, string color)
    {
        var h = RescuePlans.PadHalf;
        Rect(surface, pad.X - h.X, pad.Y - h.Y, pad.X + h.X, pad.Y + h.Y, "f4f2ec", .06f);
        Rect(surface, pad.X - h.X + .2f, pad.Y - h.Y + .2f, pad.X + h.X - .2f, pad.Y + h.Y - .2f, color, .08f);
    }

    /// <summary>A rectangle of the frame lying on the ground, cut into pieces of at most two metres.</summary>
    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift)
    {
        var color = new Color(hex).SrgbToLinear();
        int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 2)),
            nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 2));
        for (int i = 0; i < nx; i++)
        for (int j = 0; j < nz; j++)
        {
            float ax = Mathf.Lerp(x0, x1, i / (float)nx),
                bx = Mathf.Lerp(x0, x1, (i + 1) / (float)nx),
                az = Mathf.Lerp(z0, z1, j / (float)nz),
                bz = Mathf.Lerp(z0, z1, (j + 1) / (float)nz);
            foreach (
                var v in new[]
                {
                    At(ax, az, lift),
                    At(bx, az, lift),
                    At(bx, bz, lift),
                    At(ax, az, lift),
                    At(bx, bz, lift),
                    At(ax, bz, lift),
                }
            )
            {
                surface.SetColor(color);
                surface.SetNormal(Vector3.Up);
                surface.AddVertex(v);
            }
        }
    }

    /// <summary>A gold patch over each pad, shown for the pad a lesson wants.</summary>
    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .75f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var pads = new[]
        {
            RescuePlans.GaragePad(RescueService.Fire),
            RescuePlans.GaragePad(RescueService.Ambulance),
            RescuePlans.GaragePad(RescueService.Police),
            RescuePlans.HydrantPad,
            RescuePlans.InfirmaryPad,
        };
        for (int i = 0; i < pads.Length; i++)
        {
            var glow = new MeshInstance3D
            {
                Name = $"Glow{(RescuePad)i}",
                Mesh = new BoxMesh { Size = new Vector3(RescuePlans.PadHalf.X * 2, .05f, RescuePlans.PadHalf.Y * 2) },
                Position = At(pads[i], .16f),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(glow);
            glows[i] = glow;
        }
    }

    // ---- The fence, the garages, the tower, the infirmary and the phone ----

    /// <summary>A white fence with red rails round the yard, open at the gate; the car cannot drive through it.</summary>
    private void BuildFence()
    {
        const float A = RescuePlans.FenceAcross;
        void Run(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int posts = Mathf.Max(1, Mathf.CeilToInt(length / 3));
            for (int i = 0; i <= posts; i++)
            {
                var p = from.Lerp(to, i / (float)posts);
                Art.Block(Solid, At(p, .7f), new Vector3(.18f, 1.4f, .18f), "f4f2ec");
            }
            var d = to - from;
            float yaw = Mathf.Atan2(d.X, d.Y);
            var middle = (from + to) / 2;
            foreach (float h in new[] { .55f, 1.15f })
            {
                var rail = Art.Block(Solid, At(middle, h), new Vector3(.08f, .14f, length), "d8352a");
                rail.Rotation = new Vector3(0, yaw, 0);
            }
            Obstacles.Box(Solid, At(middle, .7f), new Vector3(.4f, 1.4f, length), new Basis(Vector3.Up, yaw));
        }
        Run(new(-A, RescuePlans.FenceNear), new(-RescuePlans.GateHalf, RescuePlans.FenceNear));
        Run(new(RescuePlans.GateHalf, RescuePlans.FenceNear), new(A, RescuePlans.FenceNear));
        Run(new(-A, RescuePlans.FenceNear), new(-A, RescuePlans.Infirmary.Position.Y));
        Run(new(-A, RescuePlans.Infirmary.End.Y), new(-A, RescuePlans.BuildingFront));
        Run(new(A, RescuePlans.FenceNear), new(A, RescuePlans.BuildingFront));
    }

    /// <summary>
    /// The building with its three garages: walls and a flat roof, a door of each service's colour that rolls up, its
    /// number in big white figures over it, and its car inside, facing the door.
    /// </summary>
    private void BuildGarages()
    {
        const float A = RescuePlans.FenceAcross,
            Front = RescuePlans.BuildingFront,
            Back = RescuePlans.BuildingBack,
            Height = 6.5f;
        float floor = Mathf.Min(Floor(-A, Front), Mathf.Min(Floor(A, Front), Floor(0, Back))) - .3f;
        float middle = (Front + Back) / 2;
        var building = new Node3D { Name = "Building", Position = new Vector3(0, floor, 0) };
        Solid.AddChild(building);
        float top = Floor(0, Front) - floor + Height;
        Art.Block(
            building,
            new Vector3(0, top - .2f, middle),
            new Vector3(A * 2 + .6f, .4f, Back - Front + .6f),
            "7c8590"
        );
        Art.Block(building, new Vector3(0, top / 2, Back - .2f), new Vector3(A * 2, top, .4f), "ece6da");
        foreach (int side in new[] { -1, 1 })
            Art.Block(
                building,
                new Vector3(side * (A - .2f), top / 2, middle),
                new Vector3(.4f, top, Back - Front),
                "ece6da"
            );
        float doorTop = Floor(0, Front) - floor + RescuePlans.DoorHeight;
        Art.Block(
            building,
            new Vector3(0, (doorTop + top) / 2, Front + .2f),
            new Vector3(A * 2, top - doorTop, .4f),
            "ece6da"
        );
        Art.Block(building, new Vector3(0, doorTop + .25f, Front + .05f), new Vector3(A * 2, .3f, .3f), "d8352a");
        for (int i = 0; i < 3; i++)
        {
            float x = RescuePlans.GarageAcross[i];
            // The walls between the doors, and at the ends.
            foreach (int side in new[] { -1, 1 })
            {
                float wall = x + side * (RescuePlans.DoorWidth / 2 + .6f);
                if (Mathf.Abs(wall) < A - .3f)
                    Art.Block(
                        building,
                        new Vector3(wall, top / 2, middle),
                        new Vector3(1.2f, top, Back - Front),
                        "ece6da"
                    );
            }
            Art.Block(
                building,
                new Vector3(x, .06f, middle),
                new Vector3(RescuePlans.DoorWidth, .12f, Back - Front - .8f),
                "9a958c"
            );
            var car = new Node3D
            {
                Name = $"Garage{(RescueService)i}Car",
                Position = new Vector3(x, .1f, middle - .4f),
            };
            building.AddChild(car);
            carLights[i] = RescueModels.ParkedCar(car, (RescueService)i);
            carLights[i].Visible = false;
            // The door: slats of the service's colour with white lines between them.
            var door = new Node3D
            {
                Name = $"Door{(RescueService)i}",
                Position = At(x, Front, RescuePlans.DoorHeight / 2),
            };
            AddChild(door);
            Art.Block(
                door,
                Vector3.Zero,
                new Vector3(RescuePlans.DoorWidth, RescuePlans.DoorHeight, .2f),
                RescuePlans.Colors[i]
            );
            for (int slat = 1; slat < 7; slat++)
                Art.Block(
                    door,
                    new Vector3(0, -RescuePlans.DoorHeight / 2 + slat * RescuePlans.DoorHeight / 7, -.11f),
                    new Vector3(RescuePlans.DoorWidth - .2f, .06f, .02f),
                    RescuePlans.Trims[i]
                );
            doors[i] = door;
            // The number over the door, big, in the colour of the service, facing the yard.
            var sign = new Node3D
            {
                Position = new Vector3(x, doorTop + 1.15f, Front - .02f),
                Rotation = new Vector3(0, Mathf.Pi, 0),
            };
            building.AddChild(sign);
            Art.Block(sign, new Vector3(0, 0, -.06f), new Vector3(5.4f, 1.5f, .1f), "fbfbf7");
            RescueModels.FlatSign(sign, new Vector3(0, 0, .02f), RescuePlans.Numbers[i], 150, RescuePlans.Colors[i]);
        }
        Obstacles.Box(
            Solid,
            new Vector3(0, Floor(0, middle) + 3, middle),
            new Vector3(A * 2 + .6f, 6, Back - Front + .4f)
        );
    }

    /// <summary>The tower of 112 on the roof: a white column with the number on all four sides, a siren and a blue lamp.</summary>
    private MeshInstance3D BuildTower()
    {
        var c = RescuePlans.Tower;
        float roof = Floor(0, RescuePlans.BuildingFront) + 6.5f;
        var tower = new Node3D { Name = "Tower112", Position = new Vector3(c.X, roof, c.Y) };
        Solid.AddChild(tower);
        Art.Block(tower, new Vector3(0, 3, 0), new Vector3(3, 6, 3), "f4f2ec");
        Art.Block(tower, new Vector3(0, 6.15f, 0), new Vector3(3.4f, .3f, 3.4f), "d8352a");
        for (int side = 0; side < 4; side++)
        {
            float yaw = side * Mathf.Pi / 2;
            var face = new Node3D { Position = new Vector3(0, 3.8f, 0), Rotation = new Vector3(0, yaw, 0) };
            tower.AddChild(face);
            RescueModels.FlatSign(face, new Vector3(0, 0, 1.52f), RescuePlans.Everyone, 120, "d8352a");
        }
        var horn = Art.Cylinder(tower, new Vector3(0, 7, 0), .2f, .55f, .9f, "9aa0a8");
        horn.RotationDegrees = new Vector3(-90, 0, 0);
        Art.Cylinder(tower, new Vector3(0, 6.55f, 0), .12f, .12f, .5f, "6b7078");
        var lamp = Art.Lamp(tower, new Vector3(0, 7.7f, 0), new Vector3(.7f, .5f, .7f), "3a6fff");
        lamp.Visible = false;
        return lamp;
    }

    /// <summary>The infirmary: a small white house with a red cross on its wall and roof, its door towards the yard.</summary>
    private void BuildInfirmary()
    {
        var r = RescuePlans.Infirmary;
        var c = r.GetCenter();
        float floor = Mathf.Min(Floor(r.Position.X, r.Position.Y), Floor(r.End.X, r.End.Y)) - .2f;
        var house = new Node3D { Name = "Infirmary", Position = new Vector3(c.X, floor, c.Y) };
        Solid.AddChild(house);
        float h = Floor(c.X, c.Y) - floor + 4;
        Art.Block(house, new Vector3(0, h / 2, 0), new Vector3(r.Size.X, h, r.Size.Y), "fbfbf7");
        Art.Block(house, new Vector3(0, h + .15f, 0), new Vector3(r.Size.X + .5f, .3f, r.Size.Y + .5f), "d8352a");
        float wall = r.Size.X / 2 + .03f;
        Art.Block(house, new Vector3(wall, h - 1.5f, -2.6f), new Vector3(.06f, 1.6f, .5f), "d8352a");
        Art.Block(house, new Vector3(wall, h - 1.5f, -2.6f), new Vector3(.06f, .5f, 1.6f), "d8352a");
        Art.Block(
            house,
            new Vector3(wall, 1.3f + Floor(c.X, c.Y) - floor, .5f),
            new Vector3(.08f, 2.6f, 2.2f),
            "9fc7e0"
        );
        Art.Block(house, new Vector3(0, h + .32f, 0), new Vector3(.8f, .06f, 3), "f4f2ec");
        Art.Block(house, new Vector3(0, h + .32f, 0), new Vector3(3, .06f, .8f), "f4f2ec");
        Obstacles.Box(Solid, At(c, 2), new Vector3(r.Size.X, 4, r.Size.Y));
    }

    /// <summary>The big phone on its post beside the St. Bernard: an old red phone with its handset on top.</summary>
    private void BuildPhone()
    {
        phone.Position = At(RescuePlans.PhoneSpot);
        phone.Rotation = new Vector3(0, Mathf.Pi, 0);
        Solid.AddChild(phone);
        Art.Cylinder(phone, new Vector3(0, .9f, 0), .12f, .12f, 1.8f, "7a7f88");
        Art.Block(phone, new Vector3(0, 2.05f, 0), new Vector3(1.4f, .7f, 1), "d8352a");
        Art.Block(phone, new Vector3(0, 2.05f, .51f), new Vector3(.9f, .5f, .02f), "f4f2ec");
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 3; column++)
            Art.Block(
                phone,
                new Vector3(-.25f + column * .25f, 2.2f - row * .15f, .53f),
                new Vector3(.16f, .1f, .02f),
                "2a2c30"
            );
        handset.Position = new Vector3(0, 2.5f, 0);
        phone.AddChild(handset);
        Art.Block(handset, Vector3.Zero, new Vector3(1.5f, .16f, .3f), "b52a20");
        foreach (int side in new[] { -1, 1 })
            Art.Ball(handset, new Vector3(side * .7f, -.02f, 0), new Vector3(.4f, .26f, .4f), "b52a20");
        Obstacles.Box(Solid, At(RescuePlans.PhoneSpot) + Vector3.Up, new Vector3(1.4f, 2, 1));
    }

    /// <summary>A pole on the roof with an orange flag and a white cross: the full card.</summary>
    private void BuildFlag()
    {
        float roof = Floor(0, RescuePlans.BuildingFront) + 6.5f;
        flag.Position = new Vector3(-RescuePlans.FenceAcross + 2, roof, RescuePlans.BuildingFront + 2);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3, 0), .07f, .05f, 6, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 5.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(.95f, 0, 0), new Vector3(1.9f, 1.2f, .04f), "f08a2c");
        Art.Block(cloth, new Vector3(.95f, 0, .03f), new Vector3(.3f, .9f, .03f), "fbfbf7");
        Art.Block(cloth, new Vector3(.95f, 0, .03f), new Vector3(.9f, .3f, .03f), "fbfbf7");
    }
}
