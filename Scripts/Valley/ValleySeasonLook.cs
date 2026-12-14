using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The colours of the season of the whole valley (<see cref="Year"/>, which turns by itself and which the witch or a full
/// calendar of the wheel of the year chooses): the global shader uniform <c>valley_season</c> tints the grass, the
/// leaves and the green ground (<c>Shaders/Season.gdshaderinc</c>), and petals, leaves or snowflakes fall round the car.
/// The snow that lies and the mud are the weather's (<see cref="Weather.Snow"/>). Nothing is built or moved, so no
/// world fingerprint changes, and the summer is the valley as it always was. The change from one season to another
/// takes a few seconds.
/// </summary>
internal sealed partial class ValleySeasonLook : Node3D
{
    private const string Uniform = "valley_season";
    private readonly Flurry petals;
    private readonly Flurry leaves;
    private readonly Flurry snow;
    private Vector4 now;
    private Vector4 target;

    /// <summary>The season chosen.</summary>
    internal ValleySeason Season { get; private set; }

    /// <summary>The weights of spring, autumn and winter now (x, y, z), as the shaders get them.</summary>
    internal Vector4 Weights => now;

    internal ValleySeasonLook()
    {
        Name = "ValleySeasonLook";
        petals = new Flurry(FlurryKind.Petals, 120, new Vector2(16, 16), 10, 11) { Visible = false };
        leaves = new Flurry(FlurryKind.Leaves, 300, new Vector2(16, 16), 10, 12) { Visible = false };
        snow = new Flurry(FlurryKind.Snow, 420, new Vector2(18, 18), 12, 13) { Visible = false };
        AddChild(petals);
        AddChild(leaves);
        AddChild(snow);
    }

    private static Vector4 WeightsOf(ValleySeason season) =>
        season switch
        {
            ValleySeason.Spring => new Vector4(1, 0, 0, 0),
            ValleySeason.Autumn => new Vector4(0, 1, 0, 0),
            ValleySeason.Winter => new Vector4(0, 0, 1, 0),
            _ => Vector4.Zero,
        };

    /// <summary>Turns the valley to a season, at once or over a few seconds.</summary>
    internal void Set(ValleySeason season, bool instant)
    {
        Season = season;
        target = WeightsOf(season);
        if (instant)
            now = target;
        RenderingServer.GlobalShaderParameterSet(Uniform, now);
    }

    /// <summary>
    /// The colours move toward the season, and what falls follows <paramref name="around"/>, the car: petals in the
    /// spring and leaves in the autumn, more of them in the wind, and in the winter a few flakes between the snowfalls
    /// of the weather (<paramref name="snowfall"/>, which falls as the weather's own drops).
    /// </summary>
    internal void Tick(float dt, Vector3 around, float wind, float snowfall)
    {
        float gusty = Mathf.Clamp(wind, 0, 1.5f);
        petals.Density = now.X * Mathf.Clamp(.45f + gusty * .4f, 0, 1);
        leaves.Density = now.Y * Mathf.Clamp(.4f + gusty * .45f, 0, 1);
        snow.Density = now.Z * .3f * (1 - Mathf.Clamp(snowfall, 0, 1));
        TickFalling(dt, around);
    }

    private void TickFalling(float dt, Vector3 around)
    {
        if (now != target)
        {
            float step = dt / 3;
            now = new Vector4(
                Mathf.MoveToward(now.X, target.X, step),
                Mathf.MoveToward(now.Y, target.Y, step),
                Mathf.MoveToward(now.Z, target.Z, step),
                0
            );
            RenderingServer.GlobalShaderParameterSet(Uniform, now);
        }
        petals.Visible = now.X > .5f;
        leaves.Visible = now.Y > .5f;
        snow.Visible = now.Z > .5f && snow.Density > .01f;
        Position = new Vector3(around.X, around.Y - 2, around.Z);
        petals.Tick(dt);
        leaves.Tick(dt);
        snow.Tick(dt);
    }

    public override void _ExitTree()
    {
        // The valley of the next game, or of the title, starts green.
        RenderingServer.GlobalShaderParameterSet(Uniform, Vector4.Zero);
    }
}
