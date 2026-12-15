using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The colours of the season of the whole valley (<see cref="Year"/>, which turns by itself and which the witch or a full
/// calendar of the wheel of the year chooses): the global shader uniform <c>valley_season</c> tints the grass, the
/// leaves and the green ground (<c>Shaders/Season.gdshaderinc</c>), <c>valley_ice</c> freezes the river and the ponds,
/// and petals, leaves or snowflakes fall round the car.
/// The look follows the year as <see cref="YearLook"/> works it out from the season, the hour of its day and the snow
/// (<see cref="Weather.Snow"/>), so the seasons grow into each other through the day; a season called by the witch or
/// the dormouse comes at its middle over <see cref="Blend"/> seconds, and a loaded game looks at once as it should.
/// Nothing is built or moved, so no world fingerprint changes, and the summer is the valley as it always was.
/// </summary>
internal sealed partial class ValleySeasonLook : Node3D
{
    private const string Uniform = "valley_season";
    private const string IceUniform = "valley_ice";

    /// <summary>The seconds a called season takes to come in whole.</summary>
    internal const float Blend = 12;

    private readonly Flurry petals;
    private readonly Flurry leaves;
    private readonly Flurry snow;
    private YearLook now;
    private Vector4 drawn = new(-1, -1, -1, -1);
    private float drawnIce = -1;

    /// <summary>The stage the called season begins at, until the hour of its day goes past it; 0 when not called.</summary>
    private float calledStage;

    /// <summary>The next tick takes the look at once rather than over a few seconds.</summary>
    private bool snap;

    /// <summary>The season chosen.</summary>
    internal ValleySeason Season { get; private set; }

    /// <summary>The weights of spring, autumn, winter and the bare crowns now (x, y, z, w), as the shaders get them.</summary>
    internal Vector4 Weights => now.Weights;

    /// <summary>The look of the valley now: its colours, the flowers and the heaps of leaves.</summary>
    internal YearLook Look => now;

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

    /// <summary>
    /// The year moved on to <paramref name="season"/> (a morning), or a game was loaded in it
    /// (<paramref name="instant"/>): the look goes on from where it is, or is at once as it should be.
    /// </summary>
    internal void Set(ValleySeason season, bool instant)
    {
        Season = season;
        calledStage = 0;
        snap |= instant;
    }

    /// <summary>
    /// The witch or the dormouse called <paramref name="season"/>: it comes at its middle, or at <paramref name="stage"/>
    /// (a screenshot of a change of season), until the hour of its day goes past it.
    /// </summary>
    internal void Call(ValleySeason season, float? stage = null)
    {
        Season = season;
        calledStage = stage ?? YearLook.Called(season);
    }

    /// <summary>
    /// The colours move with the year, at <paramref name="stage"/> of the season's day under
    /// <paramref name="snowCover"/>, and what falls follows <paramref name="around"/>, the car: petals in the spring and
    /// leaves in the autumn, more of them in the wind, and in the winter a few flakes between the snowfalls of the
    /// weather (<paramref name="snowfall"/>, which falls as the weather's own drops).
    /// </summary>
    internal void Tick(float dt, float stage, float snowCover, Vector3 around, float wind, float snowfall)
    {
        var target = YearLook.Of(Season, Mathf.Max(stage, calledStage), snowCover);
        now = snap ? target : now.Toward(target, dt / Blend, Season);
        snap = false;
        if (now.Weights != drawn)
            RenderingServer.GlobalShaderParameterSet(Uniform, drawn = now.Weights);
        if (now.Ice != drawnIce)
            RenderingServer.GlobalShaderParameterSet(IceUniform, drawnIce = now.Ice);
        float gusty = Mathf.Clamp(wind, 0, 1.5f);
        petals.Density = now.Spring * Mathf.Clamp(.45f + gusty * .4f, 0, 1);
        leaves.Density = now.LeafFall * Mathf.Clamp(.4f + gusty * .45f, 0, 1);
        snow.Density = now.Winter * .3f * (1 - Mathf.Clamp(snowfall, 0, 1));
        petals.Visible = petals.Density > .03f;
        leaves.Visible = leaves.Density > .03f;
        snow.Visible = now.Winter > .5f && snow.Density > .01f;
        Position = new Vector3(around.X, around.Y - 2, around.Z);
        petals.Tick(dt);
        leaves.Tick(dt);
        snow.Tick(dt);
    }

    public override void _ExitTree()
    {
        // The valley of the next game, or of the title, starts green.
        RenderingServer.GlobalShaderParameterSet(Uniform, Vector4.Zero);
        RenderingServer.GlobalShaderParameterSet(IceUniform, 0f);
    }
}
