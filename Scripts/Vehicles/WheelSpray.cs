using Godot;
using MathRacer.Valley;

namespace MathRacer.Vehicles;

/// <summary>
/// What the wheels throw up behind a car that ploughs through deep snow or deep mud (<see cref="Vehicle.Underfoot"/>):
/// powder of snow or clods of mud, more the faster it goes and the deeper the ground. Every car has its own.
/// </summary>
internal sealed partial class WheelSpray : Node3D
{
    private readonly CpuParticles3D[] wheels = new CpuParticles3D[2];
    private readonly StandardMaterial3D material = new()
    {
        VertexColorUseAsAlbedo = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = .9f,
    };
    private bool? snow;

    /// <summary>Whether the wheels throw anything up now, for the checks.</summary>
    internal bool Spraying { get; private set; }

    public override void _Ready()
    {
        Name = "WheelSpray";
        var fade = new Gradient();
        fade.SetColor(0, Colors.White);
        fade.SetColor(1, new Color(1, 1, 1, 0));
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i] = new CpuParticles3D
            {
                Name = $"Wheel{i}",
                Emitting = false,
                Amount = 44,
                Lifetime = .9f,
                Mesh = new SphereMesh
                {
                    Radius = .1f,
                    Height = .2f,
                    RadialSegments = 6,
                    Rings = 3,
                },
                MaterialOverride = material,
                Direction = new Vector3(0, .9f, 1),
                Spread = 28,
                InitialVelocityMin = 1.5f,
                InitialVelocityMax = 3.2f,
                Gravity = new Vector3(0, -9, 0),
                ScaleAmountMin = .6f,
                ScaleAmountMax = 1.5f,
                ColorRamp = fade,
                LocalCoords = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(wheels[i]);
        }
    }

    /// <summary>Sprays behind the rear wheels while the car goes through deep snow or mud.</summary>
    internal void Update(Vehicle car)
    {
        var ground = car.Underfoot;
        float deep = Mathf.Max(ground.Firm ? 0 : ground.Snow - .3f, ground.Mud - .45f);
        bool spraying = deep > 0 && Mathf.Abs(car.Speed) > 2.5f && car.IsOnFloor();
        if (spraying != Spraying)
        {
            Spraying = spraying;
            foreach (var wheel in wheels)
                wheel.Emitting = spraying;
        }
        if (!spraying)
            return;
        bool white = ground.SnowRuts;
        if (white != snow)
        {
            snow = white;
            var color = white ? new Color(.95f, .97f, 1f) : new Color(.3f, .21f, .13f);
            foreach (var wheel in wheels)
                wheel.Color = color;
        }
        var (rearX, rearZ) = car.Appearance.RearWheel;
        float back = Mathf.Sign(car.Speed);
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].Position = new Vector3(i == 0 ? -rearX : rearX, .15f, rearZ + .2f * back);
            wheels[i].Direction = new Vector3(0, .9f, back);
            wheels[i].InitialVelocityMax = 2f + Mathf.Min(Mathf.Abs(car.Speed), 12) * .25f + deep * 2;
        }
    }
}
