using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the ant carriers of the meadow for two (<c>docs/DUO_PLAN.md</c>): the round body of the valley's animals
    /// gives way to two ants side by side in red caps, Tik with a blue scarf on the left seen from the gate and Tak with an
    /// orange one on the right, as the cars stop on the grids of their colours. Tak waves.
    /// </summary>
    internal void DressAsAnts()
    {
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            model.RemoveChild(part);
            part.QueueFree();
        }
        foreach (var part in wavingArm.GetChildren().ToList())
        {
            wavingArm.RemoveChild(part);
            part.QueueFree();
        }
        // They face the gate, so the gate's left is their right (local -X).
        AntModel.Upright(model, new Vector3(-.85f, 0, 0), DuoPlans.TikColor, 1);
        AntModel.Upright(model, new Vector3(.85f, 0, 0), DuoPlans.TakColor, 1);
        wavingArm.Position = new Vector3(1.4f, 1.55f, .1f);
        var arm = Art.Cylinder(wavingArm, new(.25f, 0, 0), .05f, .06f, .55f, "3a2a22");
        arm.RotationDegrees = new(0, 0, 90);
        Art.Ball(wavingArm, new(.55f, 0, 0), Vector3.One * .08f, "5a463a");
    }
}
