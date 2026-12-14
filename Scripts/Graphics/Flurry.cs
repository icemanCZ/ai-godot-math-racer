using Godot;

namespace MathRacer.Graphics;

/// <summary>What a <see cref="Flurry"/> lets fall.</summary>
internal enum FlurryKind
{
    Snow,
    Leaves,
    Petals,
}

/// <summary>
/// Snowflakes, autumn leaves or spring petals that fall and sway in a box round the node: one <see cref="MultiMesh"/>
/// whose few hundred instances are moved on the CPU while it is shown, as cheap as the rain of the weather. A flake that
/// lands starts again at the top. The wheel of the year lets it snow in its winter quarter and leaves fall in its autumn
/// one, and the season of the valley lets them fall round the camera (<c>docs/SEASONS_PLAN.md</c>).
/// </summary>
internal sealed partial class Flurry : MultiMeshInstance3D
{
    private readonly Vector3[] flakes;
    private readonly float[] speeds;
    private readonly float[] phases;
    private readonly Vector3 half;
    private readonly float height;
    private readonly RandomNumberGenerator random = new();
    private float time;

    /// <summary>How many of the flakes fall, 0 to 1: a light flurry or a thick snowfall.</summary>
    internal float Density { get; set; } = 1;

    internal FlurryKind Kind { get; }

    /// <param name="kind">Snow, leaves or petals.</param>
    /// <param name="count">How many flakes at most.</param>
    /// <param name="halfSize">Half the width and depth of the box they fall in.</param>
    /// <param name="fall">The height they fall from.</param>
    /// <param name="seed">The seed of their places, so that a capture is the same each time.</param>
    internal Flurry(FlurryKind kind, int count, Vector2 halfSize, float fall, ulong seed = 1)
    {
        Kind = kind;
        Name = $"Flurry{kind}";
        random.Seed = seed;
        half = new Vector3(halfSize.X, 0, halfSize.Y);
        height = fall;
        flakes = new Vector3[count];
        speeds = new float[count];
        phases = new float[count];
        Mesh mesh = kind == FlurryKind.Snow
            ? new SphereMesh
            {
                Radius = .07f,
                Height = .14f,
                RadialSegments = 4,
                Rings = 2,
            }
            : new BoxMesh { Size = new Vector3(.22f, .02f, .16f) };
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = mesh,
            InstanceCount = count,
        };
        MaterialOverride = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            ShadingMode =
                kind == FlurryKind.Snow
                    ? BaseMaterial3D.ShadingModeEnum.Unshaded
                    : BaseMaterial3D.ShadingModeEnum.PerPixel,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        CastShadow = ShadowCastingSetting.Off;
        string[] colors = kind switch
        {
            FlurryKind.Snow => new[] { "ffffff", "eef4ff" },
            FlurryKind.Leaves => new[] { "e07a2c", "c9482c", "f2c933", "b0602a" },
            _ => new[] { "f59ac0", "fbe3ee", "ffffff" },
        };
        for (int i = 0; i < count; i++)
        {
            flakes[i] = new Vector3(
                random.RandfRange(-half.X, half.X),
                random.RandfRange(0, height),
                random.RandfRange(-half.Z, half.Z)
            );
            speeds[i] = kind == FlurryKind.Snow ? random.RandfRange(.9f, 1.6f) : random.RandfRange(.7f, 1.2f);
            phases[i] = random.RandfRange(0, Mathf.Tau);
            Multimesh.SetInstanceColor(i, new Color(colors[i % colors.Length]).SrgbToLinear());
        }
        Place();
    }

    /// <summary>The flakes fall on; nothing is done while the flurry is hidden.</summary>
    internal void Tick(float dt)
    {
        if (!Visible || dt <= 0)
            return;
        time += dt;
        for (int i = 0; i < flakes.Length; i++)
        {
            var p = flakes[i];
            p.Y -= speeds[i] * dt;
            if (p.Y < 0)
                p = new Vector3(random.RandfRange(-half.X, half.X), height, random.RandfRange(-half.Z, half.Z));
            flakes[i] = p;
        }
        Place();
    }

    private void Place()
    {
        int shown = Mathf.Clamp(Mathf.RoundToInt(flakes.Length * Density), 0, flakes.Length);
        Multimesh.VisibleInstanceCount = shown;
        for (int i = 0; i < shown; i++)
        {
            var p = flakes[i];
            float sway = Mathf.Sin(time * 1.3f + phases[i]);
            var at = p + new Vector3(
                sway * (Kind == FlurryKind.Snow ? .3f : .8f),
                0,
                Mathf.Cos(time + phases[i]) * .3f
            );
            var basis =
                Kind == FlurryKind.Snow
                    ? Basis.Identity
                    : new Basis(Vector3.Up, phases[i] + time) * new Basis(Vector3.Right, sway * .9f);
            Multimesh.SetInstanceTransform(i, new Transform3D(basis, at));
        }
    }
}
