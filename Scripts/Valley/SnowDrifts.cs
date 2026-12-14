using System.Collections.Generic;
using Godot;
using MathRacer.Foundation;

namespace MathRacer.Valley;

/// <summary>
/// The banks of snow beside the roads in the winter: low rounded mounds just beyond the gravel verges, now in a long
/// bank and now with a gap, where the snow was pushed off the road. They are made the first time snow lies in the
/// valley, from a random generator of their own (the valley's seed plus <see cref="SeedOffset"/>), so nothing else
/// moves and no world fingerprint changes; they are scenery with no solid parts, a <see cref="MultiMesh"/> per block of
/// the valley drawn only near the camera. They rise and sink with the snow (<c>Shaders/SnowDrift.gdshader</c> reads
/// <c>valley_snow</c>).
/// </summary>
internal sealed partial class SnowDrifts : Node3D
{
    private const int SeedOffset = 9733;
    private const float Block = 96;
    private const float DrawDistance = 150;

    private readonly ShaderMaterial material = new() { Shader = GD.Load<Shader>("res://Shaders/SnowDrift.gdshader") };

    /// <summary>How many mounds lie beside the roads.</summary>
    internal int Count { get; private set; }

    /// <summary>Where every mound lies, for the checks.</summary>
    internal List<Vector3> Places { get; } = new();

    internal void Generate(World world)
    {
        var placed = new Dictionary<Vector2I, List<Transform3D>>();
        Lay(world, world.Routes, SeedOffset, false, placed);
        Lay(world, world.OutlandRoutes, SeedOffset + 1, true, placed);
        var mound = new SphereMesh
        {
            Radius = 1,
            Height = 1,
            IsHemisphere = true,
            RadialSegments = 12,
            Rings = 4,
        };
        foreach (var (block, transforms) in placed)
        {
            var origin = new Vector3((block.X + .5f) * Block, 0, (block.Y + .5f) * Block);
            var multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mound,
                InstanceCount = transforms.Count,
            };
            for (int i = 0; i < transforms.Count; i++)
                multimesh.SetInstanceTransform(i, transforms[i].Translated(-origin));
            AddChild(
                new MultiMeshInstance3D
                {
                    Name = $"Drifts{block.X}_{block.Y}",
                    Multimesh = multimesh,
                    Position = origin,
                    MaterialOverride = material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = DrawDistance,
                    VisibilityRangeEndMargin = 10,
                }
            );
        }
        Visible = false;
    }

    /// <summary>The mounds show while snow lies; the shader raises them with its depth.</summary>
    internal void Show(float snow) => Visible = snow > .01f;

    private void Lay(
        World world,
        Roads roads,
        int seedOffset,
        bool outland,
        Dictionary<Vector2I, List<Transform3D>> placed
    )
    {
        var random = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + seedOffset) };
        var spots = new List<Vector3>(world.SpecialPickupSpots);
        var samples = roads.Samples;
        for (int i = 1; i + 1 < samples.Count; i++)
        {
            var forward = samples[i + 1] - samples[i - 1];
            forward.Y = 0;
            if (forward.LengthSquared() < .01f)
                continue;
            forward = forward.Normalized();
            for (int sideSign = -1; sideSign <= 1; sideSign += 2)
            {
                // About one mound every three metres on each side, each two to five metres long, so they join into
                // banks with a gap now and then.
                if (random.Randf() > .48f)
                    continue;
                var side = forward.Cross(Vector3.Up) * sideSign;
                float target = Verges.Width + random.RandfRange(.35f, 1.1f);
                var p = samples[i] + forward * random.RandfRange(-.7f, .7f) + side * 3;
                for (int step = 0; step < 3; step++)
                    p += side * (target - roads.EdgeDistance(p));
                bool fits = outland
                    ? Wayside.FitsOutland(world, p) && !world.InPavedYard(p)
                    : Wayside.Fits(world, p, spots) && !world.InPavedYard(p);
                // Off the roads of the old valley and of the land beyond it alike, where the two meet.
                fits &=
                    world.Routes.EdgeDistance(p) > Verges.Width - .5f
                    && world.OutlandRoutes.EdgeDistance(p) > Verges.Width - .5f;
                if (!fits)
                    continue;
                var at = world.Ground.At(p.X, p.Z, -.12f);
                float yaw = Mathf.Atan2(forward.X, forward.Z) + random.RandfRange(-.15f, .15f);
                var size = new Vector3(
                    random.RandfRange(.65f, 1.15f),
                    random.RandfRange(.4f, .75f),
                    random.RandfRange(1.1f, 2.4f)
                );
                var key = new Vector2I(Mathf.FloorToInt(at.X / Block), Mathf.FloorToInt(at.Z / Block));
                if (!placed.TryGetValue(key, out var list))
                    placed[key] = list = new();
                list.Add(new Transform3D(new Basis(Vector3.Up, yaw).Scaled(size), at));
                Places.Add(at);
                Count++;
            }
        }
    }
}
