using System.Collections.Generic;
using Godot;

namespace MathRacer.Vehicles;

/// <summary>
/// How muddy a car is, 0 to 1, and the mud drawn over its coachwork (<c>Shaders/CarMud.gdshader</c>). Driving over
/// muddy ground splashes it up, most of all in the autumn; water washes it off at once (the ford, the edge of the sea),
/// standing in the rain slowly, and the garage makes the car clean. Every car has its own, so the two cars of the game
/// for two get dirty apart. Not saved: a loaded game begins with a clean car.
/// </summary>
internal sealed class CarMud
{
    private readonly ShaderMaterial mud = new() { Shader = GD.Load<Shader>("res://Shaders/CarMud.gdshader") };
    private readonly List<Material> overlays = new();
    private bool drawn;
    private float shown = -1;

    /// <summary>How muddy the car is, from 0 clean to 1 covered.</summary>
    internal float Level { get; private set; }

    /// <summary>
    /// Puts the mud on every outlined part of the car's <paramref name="model"/>: the outline that all cars share is
    /// copied for this car, and the mud is the copy's next pass.
    /// </summary>
    internal void Attach(Node3D model)
    {
        var copies = new Dictionary<Material, Material>();
        foreach (var node in model.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mesh = (MeshInstance3D)node;
            if (mesh.MaterialOverlay is not { } overlay)
                continue;
            if (!copies.TryGetValue(overlay, out var copy))
            {
                copy = (Material)overlay.Duplicate();
                copies[overlay] = copy;
                overlays.Add(copy);
            }
            mesh.MaterialOverlay = copy;
        }
    }

    /// <summary>
    /// The mud of a moment: <paramref name="ground"/> is how muddy the ground under the car is (<c>Footing.Mud</c>) and
    /// <paramref name="rain"/> how hard it rains (not snows).
    /// </summary>
    internal void Tick(float dt, Vehicle car, float ground, float rain)
    {
        if (dt > 0)
        {
            float pace = Mathf.Min(Mathf.Abs(car.Speed) / 10, 1);
            float splashed = car.IsOnFloor() ? ground * pace * .09f : 0;
            Level = car.Wading
                ? Mathf.MoveToward(Level, 0, dt * .6f)
                : Mathf.Clamp(Level + dt * (splashed - rain * .01f), 0, 1);
        }
        Draw(car);
    }

    /// <summary>Makes the car as muddy as a test or a screenshot wants it.</summary>
    internal void Set(float level, Vehicle car)
    {
        Level = Mathf.Clamp(level, 0, 1);
        Draw(car);
    }

    /// <summary>The garage washes the car.</summary>
    internal void Wash(Vehicle car) => Set(0, car);

    /// <summary>Whether the mud is drawn now, for the checks.</summary>
    internal bool Drawn => drawn;

    private void Draw(Vehicle car)
    {
        bool draw = Level > .005f;
        if (draw != drawn)
        {
            drawn = draw;
            foreach (var overlay in overlays)
                overlay.NextPass = draw ? mud : null;
        }
        if (!draw)
            return;
        mud.SetShaderParameter("car_inverse", new Projection(car.GlobalTransform.AffineInverse()));
        if (Mathf.Abs(shown - Level) > .002f)
        {
            shown = Level;
            mud.SetShaderParameter("dirt", Level);
        }
    }
}
