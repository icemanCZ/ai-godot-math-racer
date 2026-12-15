using System;
using Godot;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Valley;

namespace MathRacer.Vehicles;

public partial class Vehicle : CharacterBody3D
{
    public bool Active;

    /// <summary>The controls that drive the car: every device, or one of the two in the game for two.</summary>
    internal DriveDevice Device { get; set; } = DriveDevice.Any;

    /// <summary>
    /// Where the car goes when it is put back (stuck, lost, or the reset key); without it, to the start in the village.
    /// The second car of the split screen goes beside the first.
    /// </summary>
    internal Func<(Vector3 Position, float Heading)>? ResetPlace { get; set; }

    public float Speed { get; private set; }
    public float Heading { get; private set; }
    public VehicleAppearance Appearance { get; } = new();
    private Terrain terrain = null!;
    private Roads roads = null!;
    private Ford? ford;

    /// <summary>Raised when the car is placed without driving there, so towed parts can follow at once.</summary>
    internal event System.Action? PoseReset;

    /// <summary>1 for an empty car; a loaded trailer lowers top speed and acceleration a little.</summary>
    internal float LoadFactor { get; set; } = 1;
    internal WheelTracks Tracks { get; } = new();

    /// <summary>Whether the wheels draw tracks; a check that only drives turns this off, as it never looks at them.</summary>
    internal bool LeavesTracks { get; set; } = true;
    private readonly Node3D model = new();
    private CollisionShape3D chassis = null!;
    private readonly System.Collections.Generic.List<Node3D> wheels = new();
    internal System.Collections.Generic.IReadOnlyList<Node3D> Wheels => wheels;
    private float stuckTime;
    private Vector3 lastPosition;

    /// <summary>How hard the engine works, from 0 to 1; the steam engine's chimney smokes by it.</summary>
    internal float Effort { get; private set; }

    /// <summary>How fast the car turns, in radians a second, positive to the left; the tank's turret leads by it.</summary>
    internal float Turn { get; private set; }

    /// <summary>
    /// The whole <paramref name="throttle"/> while the car gathers speed towards <paramref name="target"/>, a little
    /// of it while it holds its speed, and nothing without the pedal or with the brake on.
    /// </summary>
    internal static float EngineEffort(float throttle, bool braking, float speed, float target)
    {
        float pedal = braking ? 0 : Mathf.Abs(throttle);
        bool gathering = (target - speed) * Mathf.Sign(target) > .5f;
        return pedal * (gathering ? 1 : TrainSmoke.Holding);
    }

    /// <summary>
    /// How deep the sea is over the ground at a point past the edge of the valley by the sea, negative on the dry beach
    /// and infinite where the car may not drive (<c>docs/SHELLS_PLAN.md</c>); without it the car stops at every edge.
    /// </summary>
    internal Func<Vector3, float>? SeaDepth { get; set; }

    /// <summary>
    /// The top of a level deck built over the ground at a point (the football pitch, <c>docs/FOOTBALL_PLAN.md</c>), or
    /// null where there is none; the car leans with it as it does with a bridge.
    /// </summary>
    internal Func<float, float, float?>? Deck { get; set; }

    /// <summary>How deep the car may drive into the sea at the edge of the beach.</summary>
    private const float BeachWading = .3f;

    /// <summary>
    /// How far the car is from where it may drive at <paramref name="p"/>: less than nothing inside the valley,
    /// the depth of the sea past the edge by the beach, and infinite past every other edge.
    /// </summary>
    private float WaterAhead(Vector3 p) =>
        ValleyBounds.Contains(p.X, p.Z) ? -1 : SeaDepth?.Invoke(p) ?? float.PositiveInfinity;

    public void Setup(Terrain ground, Roads routes, Ford? crossing = null)
    {
        roads = routes;
        ford = crossing;
        AddChild(Tracks);
        terrain = ground;
        FloorSnapLength = 1.2f;
        FloorMaxAngle = Mathf.DegToRad(48);
        AddChild(
            new CollisionShape3D
            {
                Position = new Vector3(0, .65f, 0),
                Shape = new CapsuleShape3D { Radius = .72f, Height = 1.4f },
            }
        );
        // The rounded ground contact supports slopes; the chassis catches obstacles
        // at the bumpers and sides instead of letting them reach the car's centre.
        chassis = new CollisionShape3D
        {
            Position = new Vector3(0, .8f, 0),
            Shape = new BoxShape3D { Size = new(1.85f, 1.2f, 3.1f) },
        };
        AddChild(chassis);
        AddChild(model);
        // Shared axles preserve wheel rotation when swapping coachwork.
        VehicleModel.BuildDisplay(model, Appearance, wheels);
        Mud.Attach(model);
        AddChild(Spray);
        Reset();
    }

    /// <summary>
    /// The snow and the mud under the car at a point (<see cref="GroundDepth"/>), which the game gives as the season
    /// changes; without it the ground is bare.
    /// </summary>
    internal Func<Vector3, Footing>? Ground { get; set; }

    /// <summary>The snow and the mud under the car now: a deep drift or a hole of mud holds it back.</summary>
    internal Footing Underfoot { get; private set; } = Footing.Bare;

    /// <summary>The snow or the mud the wheels throw up behind the car.</summary>
    internal WheelSpray Spray { get; } = new();

    /// <summary>How muddy the car is, and the mud on its coachwork.</summary>
    internal CarMud Mud { get; } = new();

    /// <summary>The wheels are in water, in the ford or at the edge of the sea, which washes the mud off.</summary>
    internal bool Wading =>
        ford is { Passable: true } crossing && crossing.Contains(Position.X, Position.Z) || WaterAhead(Position) > 0;

    public void Reset()
    {
        if (ResetPlace?.Invoke() is { } place)
            SetPose(place.Position, place.Heading);
        else
            SetPose(terrain.At(0, 8, .15f), 0);
    }

    internal void SetPose(Vector3 position, float heading)
    {
        Position = position;
        Heading = heading;
        Rotation = new Vector3(0, heading, 0);
        Speed = 0;
        Velocity = Vector3.Zero;
        stuckTime = 0;
        lastPosition = position;
        Tracks.Break();
        PoseReset?.Invoke();
    }

    /// <summary>
    /// Carries the standing car along, as the punt does over the water (<c>docs/FERRY_PLAN.md</c>): unlike
    /// <see cref="SetPose"/> it keeps its tracks and the trailer where they are; the car must not be active.
    /// </summary>
    internal void Carry(Vector3 position, float heading)
    {
        Position = position;
        Heading = heading;
        Rotation = new Vector3(0, heading, 0);
        Speed = 0;
        Velocity = Vector3.Zero;
        lastPosition = position;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!Active)
        {
            Speed = 0;
            Effort = 0;
            Turn = 0;
            Velocity = Vector3.Zero;
            Tracks.Break();
            return;
        }
        float throttle = DriveControls.Throttle(Device);
        float steer = DriveControls.Axis(Device, "left", "right");
        // God mode: Shift makes the car five times faster, and it gathers and sheds that speed five times as quickly.
        float boost =
            LaunchOptions.GodMode && DriveControls.UsesMouse(Device) && Input.IsPhysicalKeyPressed(Key.Shift)
                ? Settings.GodModeBoost
                : 1;
        float target =
            (throttle >= 0 ? throttle * Settings.MaxSpeed : throttle * Settings.ReverseSpeed) * LoadFactor * boost;
        bool braking = DriveControls.Pressed(Device, "brake");
        // Deep snow and deep mud hold the car back: it slows to what it can make there and gathers speed slowly.
        Underfoot = Ground?.Invoke(Position) ?? Footing.Bare;
        float drag = Underfoot.Drag;
        target *= 1 - drag;
        if (braking)
            target = 0;
        float rate =
            braking ? 25
            : throttle == 0 ? 4
            : Settings.Acceleration * LoadFactor * (1 - drag * .6f);
        if (LaunchOptions.GodMode && Mathf.Abs(Speed) > Settings.MaxSpeed)
            rate = Mathf.Max(rate, Settings.Acceleration * Settings.GodModeBoost);
        Speed = Mathf.MoveToward(Speed, target, rate * boost * dt);
        Effort = EngineEffort(throttle, braking, Speed, target);
        Turn =
            -steer
            * Settings.Steering
            * (braking ? 1.7f : 1)
            * Mathf.Clamp(Speed / 5, -1, 1)
            / (1 + Mathf.Abs(Speed) * .035f);
        Heading += Turn * dt;
        Rotation = new Vector3(0, Heading, 0);
        var forward = -Transform.Basis.Z;
        float Surface(float x, float z) =>
            River.OnBridge(x, z) ? Mathf.Max(terrain.Height(x, z), River.BridgeSurfaceHeight(x))
            : WorldLayout.Plan.Outland.BridgeAt(x, z) is { } deck ? Mathf.Max(terrain.Height(x, z), deck.Top)
            : Deck?.Invoke(x, z) is { } top ? Mathf.Max(terrain.Height(x, z), top)
            : ford != null ? ford.Surface(x, z, terrain.Height(x, z))
            : terrain.Height(x, z);
        float Slope(Vector3 direction) =>
            (
                Surface(Position.X + direction.X * 1.6f, Position.Z + direction.Z * 1.6f)
                - Surface(Position.X - direction.X * 1.6f, Position.Z - direction.Z * 1.6f)
            ) / 3.2f;
        // Let the chassis follow the road plane; an upright long box can catch on an uphill face.
        float pitch = Mathf.Atan(Slope(forward));
        float bank = Mathf.Atan(Slope(Transform.Basis.X));
        if (Mathf.Abs(Position.Y - Surface(Position.X, Position.Z)) > 1.5f)
        {
            // Elevated platforms and obstacles use their actual support plane, not terrain below them.
            var normal = IsOnFloor() ? GetFloorNormal() : Vector3.Up;
            pitch = Mathf.Atan2(-normal.Dot(forward), normal.Y);
            bank = Mathf.Atan2(-normal.Dot(Transform.Basis.X), normal.Y);
        }
        chassis.Rotation = new Vector3(pitch, 0, bank);
        // The handbrake loosens lateral grip: the body turns while momentum
        // keeps carrying the car along its previous direction. Grip returns smoothly.
        var movement = new Vector3(Velocity.X, 0, Velocity.Z);
        movement = movement.Lerp(forward * Speed, 1 - Mathf.Exp(-(braking ? 1.5f : 18f * (1 - drag)) * dt));
        movement = movement.LimitLength(Mathf.Abs(Speed));
        Velocity = new Vector3(movement.X, Velocity.Y - 24 * dt, movement.Z);
        var previousPosition = Position;
        var intendedPosition = Position + movement * dt;
        MoveAndSlide();
        bool movingAwayFromWater =
            River.Distance(intendedPosition.X, intendedPosition.Z) - River.HalfWidth(intendedPosition.Z)
            > River.Distance(previousPosition.X, previousPosition.Z) - River.HalfWidth(previousPosition.Z) + .00001f;
        bool blockedByWater =
            !movingAwayFromWater
            && !River.OnBridge(Position.X, Position.Z)
            && !(ford is { Passable: true } && ford.Contains(Position.X, Position.Z))
            && River.Distance(Position.X, Position.Z) < River.HalfWidth(Position.Z) + 1
            && Position.Y < River.Level(Position.Z) - .35f;
        if (blockedByWater)
        {
            // Keep the last safe position so the driver can reverse away from the stream.
            Position = previousPosition;
            Speed = 0;
            Velocity = Vector3.Zero;
        }
        // The valley ends at its natural borders: the car stops at the edge as it does at the water and can turn back.
        // By the sea it may drive on down the beach (SeaDepth), as far as the water lets it; caught by the rising tide,
        // it may still drive out of the water but not further into it.
        float depth = WaterAhead(Position),
            depthBefore = WaterAhead(previousPosition);
        bool atEdge = depth > BeachWading && depth > depthBefore;
        if (atEdge)
        {
            Position = previousPosition;
            Speed = 0;
            Velocity = Vector3.Zero;
        }
        // MoveAndSlide removes blocked velocity; also shed the arcade speed so
        // the car cannot store full throttle against a wall and launch away.
        float impact = 0;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var collision = GetSlideCollision(i);
            var normal = collision.GetNormal();
            if (Mathf.Abs(normal.Y) > .7f)
                continue; // Keep normal hill driving unchanged.
            var horizontal = new Vector3(normal.X, 0, normal.Z).Normalized();
            if (collision.GetCollider() is StaticBody3D body && body.GetParent() is Vegetation plants)
                plants.HitTree(body, movement, horizontal);
            impact = Mathf.Max(impact, -movement.Normalized().Dot(horizontal));
        }
        if (impact > 0)
            Speed *= Mathf.Sqrt(Mathf.Max(0, 1 - impact * impact));
        stuckTime =
            !blockedByWater
            && !atEdge
            && Mathf.Abs(throttle) > .5f
            && !braking
            && Position.DistanceTo(lastPosition) < .005f
                ? stuckTime + dt
                : 0;
        lastPosition = Position;
        if (stuckTime > 5)
            Reset();
        // A car that is far beyond the edge was put there, not driven: it goes back to the start.
        if (
            !ValleyBounds.Contains(Position.X, Position.Z, -30) && float.IsPositiveInfinity(WaterAhead(Position))
            || Position.Y < terrain.Height(Position.X, Position.Z) - 25
        )
            Reset();
        float slope =
            (
                Surface(Position.X + forward.X, Position.Z + forward.Z)
                - Surface(Position.X - forward.X, Position.Z - forward.Z)
            ) / 2;
        model.Rotation = model.Rotation.Lerp(new Vector3(Mathf.Atan(slope), 0, bank - steer * Speed * .003f), dt * 7);
        // In a deep drift or a hole of mud the wheels sink in a little.
        model.Position = model.Position.Lerp(Vector3.Down * Underfoot.Sink, dt * 4);
        foreach (var wheel in wheels)
            wheel.RotateX(-Speed * dt * 2);
        if (LeavesTracks)
            Tracks.Update(dt, this, terrain, roads);
        Spray.Update(this);
    }
}
