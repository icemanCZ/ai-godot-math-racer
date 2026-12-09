using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>A car as the ball meets it, in the frame of the pitch: its middle, the way it faces and how fast it goes.</summary>
internal readonly record struct FootballCar(Vector2 Center, Vector2 Forward, Vector2 Velocity);

/// <summary>
/// The big ball of the football pitch (<c>docs/FOOTBALL_PLAN.md</c>), without the engine's physics: the cars are bodies
/// that only the ground and the solid things stop, so the ball is a sphere of its own in the frame of the pitch. It
/// rolls with friction on the grass, hops a little when a car pushes it and falls back, bounces off the boards, the
/// posts and the cars (it never moves a car), and is held in the net once it is in a goal. Its height is above the
/// ground under it; the slope of the pitch does not roll it.
/// </summary>
internal sealed class FootballBall
{
    private const float Gravity = 20,
        WallBounce = .7f,
        CarBounce = .5f,
        PostRadius = .15f;

    /// <summary>Where the ball is on the pitch (X across, Y along) and how fast it rolls there.</summary>
    public Vector2 Position { get; private set; } = FootballPlans.Centre;

    public Vector2 Velocity { get; private set; }

    /// <summary>How high above the grass the bottom of the ball is, and how fast it rises (negative: falls).</summary>
    public float Height { get; private set; }

    public float Rise { get; private set; }

    /// <summary>The goal the ball lies in (+1: at +X, -1: at -X), or 0 while it is in play.</summary>
    public int InGoal { get; private set; }

    /// <summary>The car that touched the ball last (0: the first, 1: the second), or -1.</summary>
    public int LastTouch { get; private set; } = -1;

    /// <summary>How far the ball rolled since the last step, for the turning of its model.</summary>
    public Vector2 Rolled { get; private set; }

    /// <summary>Puts the ball still on <paramref name="at"/>, out of any goal.</summary>
    public void Place(Vector2 at)
    {
        Position = at;
        Velocity = Vector2.Zero;
        Height = 0;
        Rise = 0;
        InGoal = 0;
        LastTouch = -1;
        Rolled = Vector2.Zero;
    }

    /// <summary>
    /// Moves the ball on by <paramref name="dt"/> seconds among <paramref name="cars"/>, with the goals at +X and -X
    /// as wide as <paramref name="halfPlus"/> and <paramref name="halfMinus"/>. Returns the end of the pitch whose goal
    /// the ball has just gone into (+1 or -1), or 0. A ball in a goal stays still until it is placed again.
    /// </summary>
    public int Step(float dt, IReadOnlyList<FootballCar> cars, float halfPlus, float halfMinus)
    {
        var start = Position;
        if (InGoal != 0 || dt <= 0)
        {
            Rolled = Vector2.Zero;
            return 0;
        }
        float fastest = Velocity.Length();
        foreach (var car in cars)
            fastest = Mathf.Max(fastest, car.Velocity.Length());
        int steps = Mathf.Clamp(Mathf.CeilToInt(fastest * dt / .2f), 1, 16);
        float h = dt / steps;
        int scored = 0;
        for (int i = 0; i < steps && scored == 0; i++)
            scored = Substep(h, cars, halfPlus, halfMinus);
        Rolled = Position - start;
        return scored;
    }

    private int Substep(float dt, IReadOnlyList<FootballCar> cars, float halfPlus, float halfMinus)
    {
        // Up and down: a hop falls back and bounces lower until it rolls.
        if (Height > 0 || Rise > 0)
        {
            Rise -= Gravity * dt;
            Height += Rise * dt;
            if (Height <= 0)
            {
                Height = 0;
                Rise = Rise < -1.5f ? -Rise * .45f : 0;
            }
        }
        // The grass slows it, more when it is slow, so that it comes to rest.
        if (Height < .05f)
        {
            float speed = Velocity.Length();
            if (speed > 0)
            {
                float slower = Mathf.Max(0, speed * Mathf.Exp(-.35f * dt) - 1.2f * dt);
                Velocity = Velocity * (slower / speed);
            }
        }
        Position += Velocity * dt;
        for (int c = 0; c < cars.Count; c++)
            Meet(c, cars[c]);
        Velocity = Velocity.LimitLength(FootballPlans.BallMaxSpeed);
        return Walls(halfPlus, halfMinus);
    }

    /// <summary>A car the ball touches pushes it out of itself and sends it off as fast as it came at it.</summary>
    private void Meet(int index, FootballCar car)
    {
        // A high hop passes over the roof.
        if (Height > FootballPlans.CarHeight)
            return;
        const float R = FootballPlans.BallRadius,
            W = FootballPlans.CarHalfWidth,
            L = FootballPlans.CarHalfLength;
        var forward = car.Forward.LengthSquared() > .0001f ? car.Forward.Normalized() : new Vector2(0, 1);
        var side = new Vector2(-forward.Y, forward.X);
        var d = Position - car.Center;
        float a = d.Dot(forward),
            b = d.Dot(side);
        if (Mathf.Abs(a) > L + R || Mathf.Abs(b) > W + R)
            return;
        float ca = Mathf.Clamp(a, -L, L),
            cb = Mathf.Clamp(b, -W, W);
        var gap = new Vector2(a - ca, b - cb);
        float distance = gap.Length();
        Vector2 normal;
        float push;
        if (distance > .0001f)
        {
            if (distance >= R)
                return;
            normal = (forward * gap.X + side * gap.Y) / distance;
            push = R - distance;
        }
        else if (L - Mathf.Abs(a) < W - Mathf.Abs(b))
        {
            // The middle of the ball is in the car: out by the nearer face.
            normal = forward * (a < 0 ? -1 : 1);
            push = L - Mathf.Abs(a) + R;
        }
        else
        {
            normal = side * (b < 0 ? -1 : 1);
            push = W - Mathf.Abs(b) + R;
        }
        Position += normal * push;
        LastTouch = index;
        float closing = (Velocity - car.Velocity).Dot(normal);
        if (closing >= 0)
            return;
        Velocity -= (1 + CarBounce) * closing * normal;
        // Even a slow car moves the ball on, a little ahead of itself.
        float ahead = car.Velocity.Dot(normal) + .6f;
        if (Velocity.Dot(normal) < ahead)
            Velocity += normal * (ahead - Velocity.Dot(normal));
        Rise = Mathf.Max(Rise, Mathf.Min(-closing * .22f, 4.5f));
    }

    /// <summary>The boards, the posts and the nets; returns the end whose goal the ball has just gone into.</summary>
    private int Walls(float halfPlus, float halfMinus)
    {
        const float R = FootballPlans.BallRadius,
            Length = FootballPlans.HalfLength;
        var p = Position;
        var v = Velocity;
        // The touchlines.
        if (p.Y < FootballPlans.Near + R)
        {
            p.Y = FootballPlans.Near + R;
            v.Y = Mathf.Abs(v.Y) * WallBounce;
        }
        else if (p.Y > FootballPlans.Far - R)
        {
            p.Y = FootballPlans.Far - R;
            v.Y = -Mathf.Abs(v.Y) * WallBounce;
        }
        int end = p.X >= 0 ? 1 : -1;
        float half = end > 0 ? halfPlus : halfMinus;
        float across = p.Y - FootballPlans.Mid;
        bool mouth = Mathf.Abs(across) < half;
        float x = Mathf.Abs(p.X);
        if (!mouth && x > Length - R)
        {
            // The end board beside the goal.
            p.X = end * (Length - R);
            v.X = -end * Mathf.Abs(v.X) * WallBounce;
        }
        else if (x > Length - R)
        {
            // In the mouth of the goal: the posts, then the side nets and the back of the net.
            foreach (int post in new[] { -1, 1 })
            {
                var at = new Vector2(end * Length, FootballPlans.Mid + post * half);
                var off = p - at;
                float distance = off.Length();
                if (distance < R + PostRadius && distance > .0001f)
                {
                    var normal = off / distance;
                    p = at + normal * (R + PostRadius);
                    float into = v.Dot(normal);
                    if (into < 0)
                        v -= (1 + WallBounce) * into * normal;
                }
            }
            if (Mathf.Abs(p.X) > Length)
            {
                float side = half - R;
                if (Mathf.Abs(p.Y - FootballPlans.Mid) > side)
                {
                    p.Y = FootballPlans.Mid + Mathf.Sign(p.Y - FootballPlans.Mid) * side;
                    v.Y = 0;
                }
                if (Mathf.Abs(p.X) > Length + FootballPlans.NetDepth - R)
                {
                    p.X = end * (Length + FootballPlans.NetDepth - R);
                    v.X = 0;
                }
            }
        }
        Position = p;
        Velocity = v;
        if (Mathf.Abs(p.X) < Length + R)
            return 0;
        // The whole ball is over the line between the posts: a goal. It stops in the net.
        InGoal = end;
        Velocity = Vector2.Zero;
        Rise = 0;
        return end;
    }
}
