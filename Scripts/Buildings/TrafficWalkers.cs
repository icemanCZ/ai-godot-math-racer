using System;
using Godot;
using MathRacer.Graphics;
using MathRacer.Tasks;

namespace MathRacer.Buildings;

/// <summary>
/// The family of ducks of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>): a mother and two ducklings. In a lesson
/// that has the zebra crossing they wait at its edge, waddle over it in a row once the car stands, and hop and wave on
/// the other side until the car has passed; then they wait there for the next car. Otherwise they rest by the fountain.
/// Positions are in the park's frame (the parent's).
/// </summary>
internal sealed partial class TrafficWalkers : Node3D
{
    private readonly Func<float, float, float> floor;
    private readonly Node3D[] ducks = new Node3D[3];
    private float time;

    /// <summary>Where the mother duck is, in the park's frame (X across, Y along).</summary>
    internal Vector2 Mother { get; private set; }

    /// <summary>Whether the mother duck is on the street now.</summary>
    internal bool OnStreet =>
        Mathf.Abs(Mother.Y - TrafficParkPlans.Rows[0]) < TrafficParkPlans.HalfStreet
        && Mathf.Abs(Mother.X - TrafficParkPlans.ZebraMiddle) < 3;

    /// <summary>Whether the family waits at the zebra (rather than resting by the fountain).</summary>
    internal bool AtZebra { get; private set; }

    internal TrafficWalkers(Func<float, float, float> floor)
    {
        this.floor = floor;
        Name = "TrafficWalkers";
        for (int i = 0; i < ducks.Length; i++)
        {
            ducks[i] = Duck(i == 0 ? 1.5f : .75f);
            AddChild(ducks[i]);
        }
        Place(null);
    }

    internal void Tick(float delta, TrafficLesson? lesson)
    {
        time += delta;
        Place(lesson);
    }

    private void Place(TrafficLesson? lesson)
    {
        if (lesson is not { UsesCrossing: true })
        {
            AtZebra = false;
            // Resting by the fountain, facing its water.
            var middle = TrafficParkPlans.Block(0, 1).GetCenter();
            for (int i = 0; i < ducks.Length; i++)
            {
                float angle = 2.4f + i * .6f;
                var p = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 3.1f;
                Set(i, p, middle - p, .02f * Mathf.Sin(time * 2 + i));
            }
            return;
        }
        AtZebra = true;
        float near = TrafficParkPlans.Rows[0] - TrafficParkPlans.HalfStreet - .9f,
            far = TrafficParkPlans.Rows[0] + TrafficParkPlans.HalfStreet + .9f;
        float from = lesson.WalkSide == 0 ? near : far,
            to = lesson.WalkSide == 0 ? far : near;
        float t =
            lesson.WalkersWaving ? 1
            : lesson.WalkersCrossing ? lesson.WalkProgress
            : 0;
        float walk = Mathf.Sign(to - from);
        // The mother leads and the ducklings follow in a row; she walks on until the last of them is over.
        float reach = 2.2f;
        float head = Mathf.Lerp(from, to + walk * reach, t);
        for (int i = 0; i < ducks.Length; i++)
        {
            float z = head - walk * i * 1.1f;
            var p = new Vector2(TrafficParkPlans.ZebraMiddle + (i == 0 ? 0 : (i == 1 ? -.35f : .35f)), z);
            float hop =
                lesson.WalkersWaving ? Mathf.Abs(Mathf.Sin(time * 6 + i)) * .35f
                : lesson.WalkersCrossing ? Mathf.Abs(Mathf.Sin(time * 9 + i)) * .1f
                : .02f * Mathf.Sin(time * 2 + i);
            // Waiting and walking they look where they go; over the street they turn to the car and wave.
            var facing = lesson.WalkersWaving ? new Vector2(-1, 0) : new Vector2(0, walk);
            Set(i, p, facing, hop);
        }
    }

    private void Set(int i, Vector2 p, Vector2 facing, float hop)
    {
        var duck = ducks[i];
        duck.Position = new Vector3(p.X, floor(p.X, p.Y) + .12f + hop, p.Y);
        if (facing.LengthSquared() > .001f)
            duck.Rotation = new Vector3(0, Mathf.Atan2(facing.X, facing.Y), 0);
        if (i == 0)
            Mother = p;
    }

    /// <summary>A duck facing +Z: a yellow body, a head with an orange beak and two dark eyes.</summary>
    private static Node3D Duck(float scale)
    {
        var duck = new Node3D { Scale = Vector3.One * scale };
        Art.Ball(duck, new(0, .3f, -.05f), new(.3f, .24f, .38f), "fff3c4");
        Art.Ball(duck, new(0, .34f, -.42f), new(.1f, .1f, .14f), "f4d783");
        Art.Ball(duck, new(0, .68f, .2f), new(.17f, .18f, .17f), "ffe58a");
        Art.Ball(duck, new(0, .63f, .4f), new(.1f, .04f, .12f), "f58a2f");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(duck, new(side * .085f, .73f, .33f), new(.04f, .05f, .03f), "34404a");
            Art.Ball(duck, new(side * .23f, .34f, -.06f), new(.08f, .14f, .25f), "f4d783");
            Art.Ball(duck, new(side * .1f, .05f, .05f), new(.08f, .03f, .12f), "f58a2f");
        }
        return duck;
    }
}
