using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;

namespace MathRacer.Vehicles;

/// <summary>
/// The car as a rescue car (<c>docs/RESCUE_PLAN.md</c>): a light bar on its roof with two blue lamps that blink by turns,
/// its base in the colour of the service, and the service's number on a plate before and behind it; and the service's
/// siren, said aloud by the game's voice when the car leaves its garage (<see cref="Sounded"/>). Every model of the garage wears it on top of whatever is highest on it,
/// worked out from its visible parts. After a full rescue card the bar may stay on without a service (<see cref="Beacon"/>):
/// blue lamps on a white base. All Czech rescue cars have blue lamps; the colour and the number tell them apart.
/// </summary>
internal sealed partial class RescueLivery : Node3D
{
    private Node3D car;
    private readonly Node3D bar = new() { Name = "Bar" };
    private readonly MeshInstance3D @base;
    private readonly MeshInstance3D[] lamps = new MeshInstance3D[2];
    private readonly MeshInstance3D[] dim = new MeshInstance3D[2];
    private readonly Label3D[] plates = new Label3D[2];
    private float time;
    private float fit;

    /// <summary>The service the car drives for now, or null.</summary>
    internal RescueService? Service { get; private set; }

    /// <summary>The blue lamps of a full card stay on without a service.</summary>
    internal bool Beacon { get; private set; }

    /// <summary>Whether the bar is on the car.</summary>
    internal bool Shown => bar.Visible;

    /// <summary>Says the siren of a service aloud (<see cref="RescueSound"/>); the game sets it.</summary>
    internal System.Action<RescueSound>? Sounded { get; set; }

    /// <summary>How many times a siren sounded, for the checks.</summary>
    internal int Sirens { get; private set; }

    internal RescueLivery(Node3D car)
    {
        this.car = car;
        Name = "RescueLivery";
        AddChild(bar);
        bar.Visible = false;
        @base = Art.Block(bar, new Vector3(0, .09f, 0), new Vector3(1.3f, .18f, .36f), "f4f2ec");
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -.38f : .38f;
            dim[i] = Art.Block(bar, new Vector3(x, .28f, 0), new Vector3(.5f, .22f, .3f), "1d3b8a");
            lamps[i] = Art.Lamp(bar, new Vector3(x, .28f, 0), new Vector3(.52f, .24f, .32f), "4a7dff");
        }
        for (int i = 0; i < 2; i++)
        {
            var plate = RescueModels.FlatSign(bar, new Vector3(0, .09f, i == 0 ? -.19f : .19f), "", 26, "fbfbf7");
            plate.Rotation = new Vector3(0, i == 0 ? Mathf.Pi : 0, 0);
            plates[i] = plate;
        }
    }

    /// <summary>The car drives for a service, with its colour, its number and, with <paramref name="siren"/>, its siren.</summary>
    internal void Show(RescueService service, bool siren)
    {
        Service = service;
        @base.MaterialOverride = Art.Mat(RescuePlans.Colors[(int)service]);
        foreach (var plate in plates)
            plate.Text = RescuePlans.NumberOf(service);
        if (siren)
            Siren();
        Refresh();
    }

    /// <summary>The service's siren, once.</summary>
    internal void Siren()
    {
        if (Service is not { } service)
            return;
        Sounded?.Invoke(RescueSound.FireSiren + (int)service);
        Sirens++;
    }

    /// <summary>The car is an ordinary car again, unless the beacon of a full card is on.</summary>
    internal void Clear()
    {
        Service = null;
        Refresh();
    }

    /// <summary>The blue lamps of a full card, on or off.</summary>
    internal void SetBeacon(bool on)
    {
        Beacon = on;
        Refresh();
    }

    private void Refresh()
    {
        bar.Visible = Service != null || Beacon;
        if (Service == null)
        {
            @base.MaterialOverride = Art.Mat("f4f2ec");
            foreach (var plate in plates)
                plate.Text = "";
        }
        fit = 0;
    }

    public override void _Process(double delta)
    {
        if (!bar.Visible)
            return;
        time += (float)delta;
        bool left = Mathf.PosMod(time * 3, 1) < .5f;
        lamps[0].Visible = left;
        lamps[1].Visible = !left;
        dim[0].Visible = !left;
        dim[1].Visible = left;
        fit -= (float)delta;
        if (fit <= 0)
        {
            fit = 1;
            Fit();
        }
    }

    /// <summary>The bar goes over to <paramref name="other"/>, the car of the game for two that took the lead.</summary>
    internal void Follow(Node3D other)
    {
        if (car == other)
            return;
        car = other;
        Reparent(other, false);
        Fit();
    }

    /// <summary>Sets the bar on top of the highest visible part of the car, over its middle.</summary>
    private void Fit()
    {
        float top = 1.6f;
        bool any = false;
        var inverse = car.GlobalTransform.AffineInverse();
        foreach (var node in car.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            // The tracks on the ground are drawn in the world, not on the car.
            if (
                node is not MeshInstance3D mesh
                || mesh is WheelTracks
                || !mesh.IsVisibleInTree()
                || IsAncestorOf(mesh)
                || mesh.Mesh == null
            )
                continue;
            var box = mesh.Mesh.GetAabb();
            var local = inverse * mesh.GlobalTransform;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = local * box.GetEndpoint(corner);
                if (Mathf.Abs(p.X) > 2.5f || Mathf.Abs(p.Z) > 4)
                    continue;
                if (!any || p.Y > top)
                    top = p.Y;
                any = true;
            }
        }
        bar.Position = new Vector3(0, top, .1f);
    }
}
