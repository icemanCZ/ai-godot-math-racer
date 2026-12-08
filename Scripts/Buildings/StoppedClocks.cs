using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The four stopped clocks by the roads beyond the old valley (<c>docs/CLOCK_TOWER_PLAN.md</c>): each a round wooden
/// clock on a post, its hands still at the hour it stopped at, facing the road. A clock on the trailer or set going again
/// in the workshop leaves only its post, with a little sign of two hands on it. The car drives past a post; it is no
/// obstacle.
/// </summary>
internal sealed partial class StoppedClocks : Node3D
{
    private readonly Node3D[] clocks = new Node3D[ClockPlans.Clocks];
    private readonly Node3D[] signs = new Node3D[ClockPlans.Clocks];
    private float time;

    internal StoppedClocks(ClockSite site, Terrain ground)
    {
        Name = "StoppedClocks";
        for (int i = 0; i < ClockPlans.Clocks; i++)
        {
            var at = site.Clocks[i];
            var foot = ground.At(at.X, at.Z);
            // The clock faces its road.
            var face = site.Faces[i];
            float yaw = Mathf.Atan2(face.X, face.Z);
            var stand = new Node3D
            {
                Name = $"StoppedClock{i}",
                Position = foot,
                Rotation = new Vector3(0, yaw, 0),
            };
            AddChild(stand);
            ClockModels.Post(stand);
            var clock = ClockModels.WallClock(site.Hours[i]);
            clock.Position = new Vector3(0, 2.6f, 0);
            stand.AddChild(clock);
            clocks[i] = clock;
            var sign = new Node3D
            {
                Name = "Sign",
                Position = new Vector3(0, 2.25f, -.1f),
                Visible = false,
            };
            stand.AddChild(sign);
            Art.Cylinder(sign, Vector3.Zero, .18f, .18f, .04f, "f4f1e6").RotationDegrees = new Vector3(90, 0, 0);
            Art.Block(sign, new Vector3(0, .06f, .03f), new Vector3(.03f, .13f, .02f), "2a2c30");
            Art.Block(sign, new Vector3(.05f, 0, .03f), new Vector3(.1f, .03f, .02f), "2a2c30");
            signs[i] = sign;
        }
    }

    /// <summary>Shows the clocks still on their posts: none that is fixed or rides on the trailer.</summary>
    internal void Show(bool[] gone)
    {
        for (int i = 0; i < ClockPlans.Clocks; i++)
        {
            bool away = i < gone.Length && gone[i];
            clocks[i].Visible = !away;
            signs[i].Visible = away;
        }
    }

    internal bool ClockShown(int clock) => clocks[clock].Visible;

    /// <summary>The clocks on their posts sway a little, as if a wind touched them.</summary>
    internal void Tick(float delta)
    {
        time += delta;
        for (int i = 0; i < ClockPlans.Clocks; i++)
            if (clocks[i].Visible)
                clocks[i].Rotation = new Vector3(0, 0, .03f * Mathf.Sin(time * 1.3f + i * 1.7f));
    }
}
