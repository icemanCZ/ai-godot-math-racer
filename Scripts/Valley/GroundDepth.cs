using System;
using Godot;

namespace MathRacer.Valley;

/// <summary>
/// How deep the snow and the mud lie at a point of the valley (<c>docs/ARCHITECTURE.md</c>, "The year of the valley").
/// The snow of <see cref="Weather.Snow"/> lies thin in some places and in deep drifts in others, and the mud of
/// <see cref="Weather.Mud"/> gathers in holes; both follow one field of noise, worked out here for the car and in
/// <c>Shaders/Season.gdshaderinc</c> (<c>snow_field</c>, <c>mud_field</c>) for the picture with the same integer hash,
/// so the car sinks where the drift or the hole is drawn. Scene-free, so the unit checks read it.
/// </summary>
internal static class GroundDepth
{
    /// <summary>A number from 0 to 1 for a corner of the grid; <c>depth_hash</c> of the shader is the same.</summary>
    internal static float Hash(int x, int z)
    {
        unchecked
        {
            uint h = (uint)x * 1597334677u ^ (uint)z * 3812015801u;
            h ^= h >> 16;
            h *= 2146121005u;
            h ^= h >> 15;
            h *= 2221713035u;
            h ^= h >> 16;
            return h * (1f / 4294967296f);
        }
    }

    /// <summary>Smooth noise from 0 to 1 over a grid of one unit; <c>depth_noise</c> of the shader.</summary>
    internal static float Noise(float x, float z)
    {
        float cellX = MathF.Floor(x),
            cellZ = MathF.Floor(z);
        int ix = (int)cellX,
            iz = (int)cellZ;
        float u = x - cellX,
            v = z - cellZ;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        float near = Mathf.Lerp(Hash(ix, iz), Hash(ix + 1, iz), u),
            far = Mathf.Lerp(Hash(ix, iz + 1), Hash(ix + 1, iz + 1), u);
        return Mathf.Lerp(near, far, v);
    }

    /// <summary>
    /// How much of the snow of the valley lies at a point, from a quarter in a thin place to all of it in a drift: broad
    /// drifts some twenty metres across, ruffled by smaller ones.
    /// </summary>
    internal static float SnowField(float x, float z)
    {
        float n = Noise(x / 23f, z / 23f) * .7f + Noise(x / 6.5f + 17, z / 6.5f - 11) * .3f;
        return .25f + .75f * Mathf.SmoothStep(.3f, .75f, n);
    }

    /// <summary>Where the mud gathers, from 0 on firm ground to 1 in the middle of a hole some ten metres across.</summary>
    internal static float MudField(float x, float z)
    {
        float n = Noise(x / 10f + 41, z / 10f + 7) * .75f + Noise(x / 4f - 9, z / 4f + 23) * .25f;
        return Mathf.SmoothStep(.55f, .85f, n);
    }

    /// <summary>
    /// The snow and the mud under a wheel at (<paramref name="x"/>, <paramref name="z"/>) when <paramref name="snow"/>
    /// lies over the valley and the ground is <paramref name="mud"/> muddy: a road is ploughed and firm, so its snow is
    /// packed thin and its mud shallow, and a paved yard is swept.
    /// </summary>
    internal static Footing Under(float x, float z, float snow, float mud, Surface surface)
    {
        if (snow <= 0 && mud <= 0 || surface == Surface.Paved)
            return new Footing(snow * .3f, 0, true);
        float field = MudField(x, z);
        return surface == Surface.Road
            ? new Footing(snow * .45f, mud * (.3f + .7f * field), true)
            : new Footing(snow * SnowField(x, z), mud * (.15f + .85f * field), false);
    }

    /// <summary>
    /// The snow and the mud under a wheel at <paramref name="p"/> of <paramref name="world"/>: on a bridge, a deck or a
    /// paved yard, on a road of the old valley or beyond it, or on the open ground (a field path is open ground).
    /// </summary>
    internal static Footing At(World world, Vector3 p, float snow, float mud)
    {
        if (snow <= 0 && mud <= 0)
            return Footing.Bare;
        var surface =
            River.OnBridge(p.X, p.Z) || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z) != null || world.InPavedYard(p)
                ? Surface.Paved
            : world.Routes.EdgeDistance(p) < 0 || world.OutlandRoutes.EdgeDistance(p) < 0 ? Surface.Road
            : Surface.Ground;
        return Under(p.X, p.Z, snow, mud, surface);
    }

    /// <summary>What lies under the wheels: the open ground, a road, or a paved yard, a bridge or a deck.</summary>
    internal enum Surface
    {
        Ground,
        Road,
        Paved,
    }
}

/// <summary>
/// The snow and the mud under a car, each from 0 to 1 (<see cref="GroundDepth.Under"/>), and whether it is on a road: a
/// drift of deep snow or a hole of deep mud holds the car back, a road hardly, and the wheels cut ruts in both.
/// </summary>
internal readonly record struct Footing(float Snow, float Mud, bool Firm)
{
    /// <summary>Dry, bare ground: nothing holds the car back and the wheels leave plain marks.</summary>
    internal static readonly Footing Bare = new(0, 0, true);

    /// <summary>How much of its top speed the car loses here, from 0 to about a half in a deep drift.</summary>
    internal float Drag =>
        Firm
            ? Mathf.Max(0, Mud - .6f) * .5f
            : Mathf.Max(Mathf.SmoothStep(.35f, 1, Snow) * .5f, Mathf.SmoothStep(.4f, 1, Mud) * .45f);

    /// <summary>How far the wheels sink in, in metres: a little in a deep drift or a hole of mud, not at all on a road.</summary>
    internal float Sink => Firm ? 0 : Mathf.Max(Mathf.Max(0, Snow - .3f) * .22f, Mathf.Max(0, Mud - .45f) * .2f);

    /// <summary>The wheels cut ruts in the snow.</summary>
    internal bool SnowRuts => Snow > .15f;

    /// <summary>The wheels cut ruts in the mud, where there is no snow.</summary>
    internal bool MudRuts => !SnowRuts && Mud > .3f;

    /// <summary>How deep the ruts are, from 0 to 1.</summary>
    internal float RutDepth =>
        SnowRuts ? Mathf.Clamp((Snow - .15f) / .85f, 0, 1) : Mathf.Clamp((Mud - .3f) / .7f, 0, 1);
}
