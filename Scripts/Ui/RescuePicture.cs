using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="RescuePicture"/> shows.</summary>
internal enum RescuePictureKind
{
    /// <summary>The three garages: a red, a yellow and a blue door.</summary>
    Garages,

    /// <summary>Calling for help: a mobile phone with 112 on it.</summary>
    Phone,

    /// <summary>It burns: a haystack in flames.</summary>
    Fire,

    /// <summary>Someone is hurt: a hedgehog with a bandage.</summary>
    Ambulance,

    /// <summary>A lost young one: a little bunny with a tear.</summary>
    Police,

    /// <summary>Where are you: a magnifying glass over a wonder of the valley.</summary>
    Where,

    /// <summary>The big alarm: a blue beacon flashing.</summary>
    BigAlarm,

    /// <summary>The car of <see cref="RescuePicture.Service"/> with its colour, its blue lamp and its number.</summary>
    Car,

    /// <summary>What happened in a call of <see cref="RescuePicture.Service"/>, with its animal and maybe a wonder.</summary>
    Situation,

    /// <summary>The fire brigade's tank, filled to <see cref="RescuePicture.Level"/>.</summary>
    Tank,

    /// <summary>An ear with as many arcs of sound as the cry is loud (<see cref="RescuePicture.Level"/>).</summary>
    Ear,

    /// <summary>Three hearts; a cry of pain (<see cref="RescuePicture.Level"/> of them) greys one.</summary>
    Hearts,

    /// <summary>A wonder of the valley (<see cref="RescuePicture.Landmark"/>), where a mother waits.</summary>
    Landmark,

    /// <summary>The station with its tower of 112.</summary>
    Station,

    /// <summary>The little rescuer's card: a sheet with a paw and a cross.</summary>
    Card,

    /// <summary>The blue beacon of a full card.</summary>
    Beacon,

    /// <summary>The green handset: call.</summary>
    Call,

    /// <summary>The red handset: wipe, or put the phone down.</summary>
    HangUp,
}

/// <summary>
/// The pictures of the rescue station (<c>docs/RESCUE_PLAN.md</c>), drawn for a child who cannot read: the lessons of the
/// little rescuer's card, the cars of the three services, what happened in a call, the tank, the ear that hears a cry,
/// the hearts of a careful drive, a wonder of the valley and the handsets of the phone. Only the numbers of the services
/// are written, as they are what the child learns. A picture may be faded and may carry the green stamp of a lesson done.
/// </summary>
public partial class RescuePicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Blue = new("3d7bff");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Flame = new("ff7a1f");
    private static readonly Color Hay = new("e3bd4f");

    private RescuePictureKind kind;
    private RescueService service;
    private RescueAnimal animal;
    private int landmark = -1;
    private float level;

    internal RescuePictureKind Kind
    {
        get => kind;
        set
        {
            if (kind != value)
                QueueRedraw();
            kind = value;
        }
    }

    internal RescueService Service
    {
        get => service;
        set
        {
            if (service != value)
                QueueRedraw();
            service = value;
        }
    }

    internal RescueAnimal Animal
    {
        get => animal;
        set
        {
            if (animal != value)
                QueueRedraw();
            animal = value;
        }
    }

    /// <summary>A wonder of the valley drawn in the corner of a situation, or the whole picture; -1 none.</summary>
    internal int Landmark
    {
        get => landmark;
        set
        {
            if (landmark != value)
                QueueRedraw();
            landmark = value;
        }
    }

    /// <summary>The water of the tank (0 to 1), the loudness of a cry (0 to 1) or the cries of pain.</summary>
    internal float Level
    {
        get => level;
        set
        {
            if (!Mathf.IsEqualApprox(level, value))
                QueueRedraw();
            level = value;
        }
    }

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="RescueLessonKind"/>.</summary>
    internal static RescuePictureKind OfLesson(int lesson) =>
        lesson switch
        {
            0 => RescuePictureKind.Garages,
            1 => RescuePictureKind.Phone,
            2 => RescuePictureKind.Fire,
            3 => RescuePictureKind.Ambulance,
            4 => RescuePictureKind.Police,
            5 => RescuePictureKind.Where,
            _ => RescuePictureKind.BigAlarm,
        };

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        switch (Kind)
        {
            case RescuePictureKind.Garages:
                DrawGarages(c, s);
                break;
            case RescuePictureKind.Phone:
                DrawPhone(c, s);
                break;
            case RescuePictureKind.Fire:
                DrawHaystack(c + new Vector2(0, s * .14f), s * .7f, true);
                break;
            case RescuePictureKind.Ambulance:
                DrawAnimal(c + new Vector2(0, s * .06f), s * .36f, RescueAnimal.Hedgehog, bandage: true, tear: false);
                break;
            case RescuePictureKind.Police:
                DrawAnimal(c + new Vector2(0, s * .08f), s * .3f, RescueAnimal.Bunny, bandage: false, tear: true);
                break;
            case RescuePictureKind.Where:
                LandmarkPicture.Paint(this, 0, c, s * .8f, .55f);
                DrawMagnifier(c + new Vector2(-s * .04f, -s * .04f), s * .26f);
                break;
            case RescuePictureKind.BigAlarm:
            case RescuePictureKind.Beacon:
                DrawBeacon(c + new Vector2(0, s * .08f), s * .3f, Kind == RescuePictureKind.BigAlarm);
                break;
            case RescuePictureKind.Car:
                DrawCar(c, s, Service);
                break;
            case RescuePictureKind.Situation:
                DrawSituation(c, s);
                break;
            case RescuePictureKind.Tank:
                DrawTank(c, s, Level);
                break;
            case RescuePictureKind.Ear:
                DrawEar(c, s, Level);
                break;
            case RescuePictureKind.Hearts:
                for (int i = 0; i < 3; i++)
                    DrawHeart(
                        c + new Vector2((i - 1) * s * .3f, 0),
                        s * .13f,
                        i < 3 - (int)Level ? new Color("e23b4a") : new Color("b9bcc4")
                    );
                break;
            case RescuePictureKind.Landmark:
                if (Landmark >= 0)
                    LandmarkPicture.Paint(this, Landmark, c, s * .92f);
                break;
            case RescuePictureKind.Station:
                DrawStation(c, s);
                break;
            case RescuePictureKind.Card:
                DrawCard(c, s);
                break;
            case RescuePictureKind.Call:
                DrawHandset(c, s * .34f, new Color("2f9e4f"), false);
                break;
            case RescuePictureKind.HangUp:
                DrawHandset(c, s * .34f, new Color("d9473b"), true);
                break;
        }
        if (Stamped)
            DrawStamp(c + new Vector2(s * .3f, s * .3f), s * .18f);
    }

    private static Color ServiceColor(RescueService service) => new(RescuePlans.Colors[(int)service]);

    private void Label(Vector2 c, float width, int size, string text, Color color) =>
        DrawString(
            ThemeDB.FallbackFont,
            c + new Vector2(-width / 2, size * .36f),
            text,
            HorizontalAlignment.Center,
            width,
            size,
            color
        );

    private void Oval(Vector2 c, Vector2 radius, Color color)
    {
        var points = new Vector2[24];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            points[i] = c + new Vector2(Mathf.Cos(a) * radius.X, Mathf.Sin(a) * radius.Y);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawGarages(Vector2 c, float s)
    {
        var wall = new Rect2(c.X - s * .44f, c.Y - s * .26f, s * .88f, s * .56f);
        DrawRect(wall, new Color("e9e4da"));
        DrawRect(
            new Rect2(wall.Position.X - s * .02f, wall.Position.Y - s * .08f, wall.Size.X + s * .04f, s * .1f),
            Ink
        );
        for (int i = 0; i < 3; i++)
        {
            var door = new Rect2(c.X - s * .4f + i * s * .28f, c.Y - s * .1f, s * .24f, s * .38f);
            DrawRect(door, ServiceColor((RescueService)i));
            for (int line = 1; line < 4; line++)
                DrawLine(
                    new Vector2(door.Position.X, door.Position.Y + door.Size.Y * line / 4),
                    new Vector2(door.End.X, door.Position.Y + door.Size.Y * line / 4),
                    new Color(0, 0, 0, .25f),
                    Mathf.Max(1, s * .01f)
                );
        }
    }

    private void DrawPhone(Vector2 c, float s)
    {
        var body = new Rect2(c.X - s * .22f, c.Y - s * .4f, s * .44f, s * .8f);
        DrawRect(body, Ink);
        var screen = new Rect2(c.X - s * .18f, c.Y - s * .34f, s * .36f, s * .22f);
        DrawRect(screen, new Color("bfe3f5"));
        Label(screen.GetCenter(), screen.Size.X, (int)(s * .14f), RescuePlans.Everyone, Ink);
        for (int row = 0; row < 3; row++)
        for (int column = 0; column < 3; column++)
            DrawCircle(
                new Vector2(c.X + (column - 1) * s * .11f, c.Y - s * .02f + row * s * .11f),
                s * .04f,
                new Color("f4f2ec")
            );
        DrawCircle(new Vector2(c.X - s * .11f, c.Y + s * .31f), s * .04f, new Color("2f9e4f"));
        DrawCircle(new Vector2(c.X + s * .11f, c.Y + s * .31f), s * .04f, new Color("d9473b"));
    }

    /// <summary>A haystack, burning when <paramref name="burning"/>, with its smoke.</summary>
    private void DrawHaystack(Vector2 bottom, float w, bool burning)
    {
        var points = new Vector2[13];
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.Pi + i * Mathf.Pi / 12;
            points[i] = bottom + new Vector2(Mathf.Cos(a) * w * .45f, Mathf.Sin(a) * w * .5f);
        }
        DrawColoredPolygon(points, Hay);
        for (int i = 0; i < 5; i++)
            DrawLine(
                bottom + new Vector2((i - 2) * w * .14f, 0),
                bottom + new Vector2((i - 2) * w * .1f, -w * .38f),
                Hay.Darkened(.25f),
                Mathf.Max(1, w * .015f)
            );
        if (!burning)
            return;
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * w * .2f;
            float h = w * (i == 1 ? .55f : .38f);
            var root = bottom + new Vector2(x, -w * .3f);
            DrawColoredPolygon(
                new[] { root + new Vector2(-w * .12f, 0), root + new Vector2(0, -h), root + new Vector2(w * .12f, 0) },
                Flame
            );
            DrawColoredPolygon(
                new[]
                {
                    root + new Vector2(-w * .06f, 0),
                    root + new Vector2(0, -h * .6f),
                    root + new Vector2(w * .06f, 0),
                },
                Gold
            );
        }
        DrawCircle(bottom + new Vector2(w * .12f, -w * .95f), w * .09f, new Color("8d9096", .7f));
        DrawCircle(bottom + new Vector2(w * .22f, -w * 1.1f), w * .07f, new Color("8d9096", .5f));
    }

    /// <summary>A little animal sitting, with a bandage on its paw or a tear on its cheek.</summary>
    private void DrawAnimal(Vector2 c, float r, RescueAnimal kind, bool bandage, bool tear)
    {
        var (fur, ears) = kind switch
        {
            RescueAnimal.Hedgehog => (new Color("8a6a4a"), 0),
            RescueAnimal.Bunny => (new Color("b9b2a8"), 1),
            RescueAnimal.Fox => (new Color("e07a2f"), 2),
            _ => (new Color("f2cf3a"), 3),
        };
        var head = c + new Vector2(0, -r * .55f);
        if (kind == RescueAnimal.Hedgehog)
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Pi + i * Mathf.Pi / 8;
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .8f;
                DrawColoredPolygon(
                    new[]
                    {
                        at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .35f,
                        at + new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * r * .14f,
                        at - new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * r * .14f,
                    },
                    new Color("4e3a28")
                );
            }
        Oval(c + new Vector2(0, r * .25f), new Vector2(r * .75f, r * .6f), fur);
        if (ears == 1)
            foreach (int side in new[] { -1, 1 })
                Oval(head + new Vector2(side * r * .2f, -r * .55f), new Vector2(r * .12f, r * .38f), fur);
        if (ears == 2)
            foreach (int side in new[] { -1, 1 })
                DrawColoredPolygon(
                    new[]
                    {
                        head + new Vector2(side * r * .12f, -r * .3f),
                        head + new Vector2(side * r * .38f, -r * .7f),
                        head + new Vector2(side * r * .45f, -r * .15f),
                    },
                    fur
                );
        DrawCircle(head, r * .45f, fur);
        if (kind == RescueAnimal.Fox)
            Oval(head + new Vector2(0, r * .2f), new Vector2(r * .25f, r * .18f), Colors.White);
        if (ears == 3)
            DrawColoredPolygon(
                new[]
                {
                    head + new Vector2(r * .3f, -r * .02f),
                    head + new Vector2(r * .7f, r * .08f),
                    head + new Vector2(r * .3f, r * .18f),
                },
                Flame
            );
        foreach (int side in new[] { -1, 1 })
            DrawCircle(head + new Vector2(side * r * .17f, -r * .08f), r * .06f, Ink);
        if (ears != 3)
            DrawCircle(head + new Vector2(0, r * .14f), r * .07f, Ink);
        if (bandage)
        {
            var paw = c + new Vector2(r * .5f, r * .55f);
            DrawCircle(paw, r * .2f, Colors.White);
            DrawLine(paw + new Vector2(-r * .2f, 0), paw + new Vector2(r * .2f, 0), new Color("d9473b"), r * .06f);
            DrawLine(paw + new Vector2(0, -r * .2f), paw + new Vector2(0, r * .2f), new Color("d9473b"), r * .06f);
        }
        if (tear)
            DrawColoredPolygon(
                new[]
                {
                    head + new Vector2(r * .2f, r * .02f),
                    head + new Vector2(r * .13f, r * .2f),
                    head + new Vector2(r * .2f, r * .26f),
                    head + new Vector2(r * .27f, r * .2f),
                },
                new Color("6ec3ff")
            );
    }

    private void DrawMagnifier(Vector2 c, float r)
    {
        DrawArc(c, r, 0, Mathf.Tau, 32, Ink, Mathf.Max(2, r * .18f), true);
        DrawCircle(c, r * .9f, new Color(.75f, .9f, 1, .25f));
        var handle = c + new Vector2(r, r) * .7f;
        DrawLine(handle, handle + new Vector2(r, r) * .8f, new Color("8a5a2b"), Mathf.Max(3, r * .3f), true);
    }

    private void DrawBeacon(Vector2 c, float r, bool rays)
    {
        DrawRect(new Rect2(c.X - r * 1.1f, c.Y + r * .55f, r * 2.2f, r * .4f), Ink);
        var dome = new Vector2[13];
        for (int i = 0; i <= 12; i++)
        {
            float a = Mathf.Pi + i * Mathf.Pi / 12;
            dome[i] = c + new Vector2(0, r * .55f) + new Vector2(Mathf.Cos(a) * r * .8f, Mathf.Sin(a) * r * 1.1f);
        }
        DrawColoredPolygon(dome, Blue);
        DrawCircle(c + new Vector2(-r * .25f, -r * .1f), r * .16f, new Color(1, 1, 1, .6f));
        if (!rays)
            return;
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Pi + (i + 1) * Mathf.Pi / 6;
            var from = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.3f;
            DrawLine(
                from,
                from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .5f,
                Blue,
                Mathf.Max(2, r * .14f),
                true
            );
        }
    }

    /// <summary>The car of a service from the side: its colour, the blue lamp on the roof and its number.</summary>
    private void DrawCar(Vector2 c, float s, RescueService of)
    {
        var color = ServiceColor(of);
        var body = new Rect2(c.X - s * .42f, c.Y - s * .08f, s * .84f, s * .26f);
        DrawRect(body, color);
        DrawRect(new Rect2(c.X - s * .3f, c.Y - s * .28f, s * .5f, s * .22f), color);
        DrawRect(new Rect2(c.X - s * .25f, c.Y - s * .24f, s * .18f, s * .14f), new Color("bfe3f5"));
        DrawRect(new Rect2(c.X - s * .03f, c.Y - s * .24f, s * .18f, s * .14f), new Color("bfe3f5"));
        DrawRect(new Rect2(c.X - s * .1f, c.Y - s * .36f, s * .14f, s * .08f), Blue);
        var stripe = new Color(RescuePlans.Trims[(int)of]);
        DrawRect(new Rect2(body.Position.X, c.Y + s * .02f, body.Size.X, s * .05f), stripe);
        Label(new Vector2(c.X + s * .2f, c.Y + s * .09f), s * .3f, (int)(s * .12f), RescuePlans.NumberOf(of), Ink);
        DrawCircle(new Vector2(c.X - s * .25f, c.Y + s * .2f), s * .09f, Ink);
        DrawCircle(new Vector2(c.X + s * .25f, c.Y + s * .2f), s * .09f, Ink);
    }

    /// <summary>What happened: the burning stack, the hurt animal or the crying young one, and the wonder near it.</summary>
    private void DrawSituation(Vector2 c, float s)
    {
        switch (Service)
        {
            case RescueService.Fire:
                DrawHaystack(c + new Vector2(0, s * .3f), s * .6f, true);
                break;
            case RescueService.Ambulance:
                DrawAnimal(c + new Vector2(0, s * .08f), s * .3f, Animal, bandage: true, tear: false);
                break;
            default:
                DrawAnimal(c + new Vector2(0, s * .1f), s * .24f, Animal, bandage: false, tear: true);
                break;
        }
        if (Landmark < 0)
            return;
        var corner = c + new Vector2(s * .3f, -s * .3f);
        DrawCircle(corner, s * .2f, new Color("fbf6ea"));
        DrawArc(corner, s * .2f, 0, Mathf.Tau, 24, Ink, Mathf.Max(1, s * .015f), true);
        LandmarkPicture.Paint(this, Landmark, corner, s * .36f);
    }

    private void DrawTank(Vector2 c, float s, float filled)
    {
        var tank = new Rect2(c.X - s * .38f, c.Y - s * .2f, s * .76f, s * .4f);
        DrawRect(tank, new Color("e9e4da"));
        float level = Mathf.Clamp(filled, 0, 1);
        DrawRect(
            new Rect2(tank.Position.X, tank.End.Y - tank.Size.Y * level, tank.Size.X, tank.Size.Y * level),
            new Color("3d9bff")
        );
        DrawRect(tank, ServiceColor(RescueService.Fire), false, Mathf.Max(2, s * .04f));
        // A drop above the tank tells it holds water.
        var drop = c + new Vector2(0, -s * .34f);
        DrawCircle(drop, s * .07f, new Color("3d9bff"));
        DrawColoredPolygon(
            new[]
            {
                drop + new Vector2(-s * .065f, -s * .02f),
                drop + new Vector2(0, -s * .15f),
                drop + new Vector2(s * .065f, -s * .02f),
            },
            new Color("3d9bff")
        );
    }

    /// <summary>An ear with one to three arcs: the louder the cry, the more arcs.</summary>
    private void DrawEar(Vector2 c, float s, float loudness)
    {
        var ear = c + new Vector2(-s * .14f, 0);
        Oval(ear, new Vector2(s * .16f, s * .26f), new Color("f1c7a3"));
        DrawArc(
            ear + new Vector2(s * .02f, -s * .02f),
            s * .08f,
            -Mathf.Pi * .8f,
            Mathf.Pi * .6f,
            12,
            new Color("c98f6a"),
            s * .03f,
            true
        );
        int arcs =
            loudness <= .05f ? 0
            : loudness < .35f ? 1
            : loudness < .7f ? 2
            : 3;
        for (int i = 0; i < 3; i++)
            DrawArc(
                c + new Vector2(s * .05f, 0),
                s * (.12f + i * .1f),
                -Mathf.Pi / 4,
                Mathf.Pi / 4,
                12,
                i < arcs ? Gold : new Color("b9bcc4", .5f),
                Mathf.Max(2, s * .04f),
                true
            );
    }

    private void DrawHeart(Vector2 c, float r, Color color)
    {
        DrawCircle(c + new Vector2(-r * .5f, -r * .2f), r * .58f, color);
        DrawCircle(c + new Vector2(r * .5f, -r * .2f), r * .58f, color);
        DrawColoredPolygon(
            new[] { c + new Vector2(-r * 1.05f, 0), c + new Vector2(r * 1.05f, 0), c + new Vector2(0, r * 1.15f) },
            color
        );
    }

    private void DrawStation(Vector2 c, float s)
    {
        DrawRect(new Rect2(c.X - s * .42f, c.Y - s * .08f, s * .64f, s * .38f), new Color("e9e4da"));
        for (int i = 0; i < 3; i++)
            DrawRect(
                new Rect2(c.X - s * .38f + i * s * .2f, c.Y + s * .06f, s * .16f, s * .24f),
                ServiceColor((RescueService)i)
            );
        var tower = new Rect2(c.X + s * .24f, c.Y - s * .36f, s * .18f, s * .66f);
        DrawRect(tower, new Color("c9c2b4"));
        DrawCircle(new Vector2(tower.GetCenter().X, tower.Position.Y - s * .04f), s * .07f, Blue);
        Label(new Vector2(tower.GetCenter().X, c.Y - s * .16f), s * .3f, (int)(s * .1f), RescuePlans.Everyone, Ink);
    }

    private void DrawCard(Vector2 c, float s)
    {
        var sheet = new Rect2(c.X - s * .36f, c.Y - s * .26f, s * .72f, s * .52f);
        DrawRect(sheet, new Color("fbf6ea"));
        DrawRect(sheet, new Color("c0392b"), false, Mathf.Max(2, s * .03f));
        var paw = c + new Vector2(-s * .14f, s * .04f);
        DrawCircle(paw, s * .08f, new Color("8a5a2b"));
        for (int i = 0; i < 4; i++)
            DrawCircle(
                paw + new Vector2((i - 1.5f) * s * .06f, -s * .1f - (i is 1 or 2 ? s * .02f : 0)),
                s * .03f,
                new Color("8a5a2b")
            );
        var cross = c + new Vector2(s * .16f, 0);
        DrawRect(new Rect2(cross.X - s * .03f, cross.Y - s * .1f, s * .06f, s * .2f), new Color("d9473b"));
        DrawRect(new Rect2(cross.X - s * .1f, cross.Y - s * .03f, s * .2f, s * .06f), new Color("d9473b"));
    }

    /// <summary>A telephone handset, lying (green: call) or put down with a slash (red: put the phone down).</summary>
    private void DrawHandset(Vector2 c, float r, Color color, bool down)
    {
        float width = Mathf.Max(4, r * .34f);
        var left = c + new Vector2(-r * .8f, r * .1f);
        var right = c + new Vector2(r * .8f, r * .1f);
        DrawArc(c + new Vector2(0, r * .6f), r * .95f, -Mathf.Pi * .82f, -Mathf.Pi * .18f, 16, color, width, true);
        DrawCircle(left, r * .3f, color);
        DrawCircle(right, r * .3f, color);
        if (down)
            DrawLine(c + new Vector2(-r, r * .8f), c + new Vector2(r, -r * .6f), color, Mathf.Max(3, r * .16f), true);
    }

    private void DrawStamp(Vector2 c, float r)
    {
        DrawCircle(c, r, new Color("4f9d5e"));
        DrawArc(c, r, 0, Mathf.Tau, 24, Colors.White, Mathf.Max(1, r * .14f), true);
        DrawPolyline(
            new[]
            {
                c + new Vector2(-r * .45f, 0),
                c + new Vector2(-r * .1f, r * .4f),
                c + new Vector2(r * .5f, -r * .4f),
            },
            Colors.White,
            Mathf.Max(1, r * .2f),
            true
        );
    }
}
