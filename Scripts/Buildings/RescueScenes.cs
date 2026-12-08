using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// What the lessons of the rescue station (<c>docs/RESCUE_PLAN.md</c>) show out in the valley: a red hydrant beside each
/// of the eight places by the roads, which always stands there, and, only while a lesson needs it, a haystack that burns
/// with flames and a column of smoke seen from far away (and the water of the hose that puts it out), a little animal
/// who waits for the ambulance, a lost young one who cries, and its mother, who waits at home by a wonder of the valley.
/// Nothing of it is an obstacle.
/// </summary>
internal sealed partial class RescueScenes : Node3D
{
    private const int Puffs = 10;
    private readonly Terrain ground;
    private readonly Node3D fire = new() { Name = "Fire", Visible = false };
    private readonly Node3D stack;
    private readonly Node3D flames;
    private readonly MeshInstance3D[] smoke;
    private readonly MeshInstance3D spray;
    private readonly Node3D patient = new() { Name = "Patient", Visible = false };
    private readonly Node3D lost = new() { Name = "Lost", Visible = false };
    private readonly Node3D mother = new() { Name = "Mother", Visible = false };
    private float time;
    private float cryRest;
    private bool watering;
    private float fireLeft;
    private float fireSize = 1;
    private bool burnt;

    /// <summary>Says a sound of a place aloud (<see cref="RescueSound"/>); the game sets it.</summary>
    internal System.Action<RescueSound, float>? Sounded { get; set; }

    /// <summary>The hydrants beside the places by the roads, which get the drawn outline.</summary>
    internal Node3D Hydrants { get; } = new() { Name = "Hydrants" };

    /// <summary>Where the fire burns, or null when none does.</summary>
    internal Vector3? FireAt => fire.Visible ? fire.Position : null;

    /// <summary>How much of the fire is left: 0 when it is out.</summary>
    internal float FireLeft => fireLeft;

    internal bool PatientShown => patient.Visible;

    internal bool LostShown => lost.Visible;

    internal bool MotherShown => mother.Visible;

    internal bool Spraying => spray.Visible;

    /// <summary>How loud the crying is now (0 when nobody cries), for the checks.</summary>
    internal float CryVolume { get; private set; }

    /// <summary>How many cries of pain were heard, for the checks.</summary>
    internal int Ouches { get; private set; }

    internal RescueScenes(RescueSite site, Terrain ground)
    {
        this.ground = ground;
        Name = "RescueScenes";
        AddChild(Hydrants);
        for (int i = 0; i < site.Hydrants.Length; i++)
        {
            var hydrant = RescueModels.Hydrant(Hydrants, site.Hydrants[i]);
            hydrant.Name = $"Hydrant{i}";
            var face = site.Faces[i];
            hydrant.Rotation = new Vector3(0, Mathf.Atan2(face.X, face.Z) + Mathf.Pi / 2, 0);
        }
        AddChild(fire);
        stack = RescueModels.Haystack(fire);
        flames = RescueModels.Flames(fire);
        smoke = RescueModels.Smoke(fire, Puffs);
        spray = new MeshInstance3D
        {
            Name = "Spray",
            Mesh = new CylinderMesh
            {
                TopRadius = .12f,
                BottomRadius = .2f,
                Height = 1,
                RadialSegments = 6,
            },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("8fd3ff").SrgbToLinear() with { A = .7f },
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(spray);
        AddChild(patient);
        AddChild(lost);
        AddChild(mother);
    }

    private static void Empty(Node3D holder)
    {
        foreach (var child in holder.GetChildren())
        {
            holder.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>A haystack starts to burn at a point; <paramref name="size"/> tanks of water put it out.</summary>
    internal void ShowFire(Vector3 at, float size)
    {
        fire.Position = ground.At(at.X, at.Z);
        fire.Visible = true;
        fireSize = Mathf.Max(1, size);
        fireLeft = size;
        burnt = false;
        SetStackColour("e3bd4f");
        SetSmokeColour(RescueModels.SmokeGrey);
    }

    /// <summary>How much of the fire is left; at 0 it goes out and the stack is black and only steams a little.</summary>
    internal void SetFire(float left)
    {
        fireLeft = Mathf.Max(0, left);
        if (fireLeft <= 0 && !burnt)
        {
            burnt = true;
            SetStackColour("a6977c");
            SetSmokeColour(RescueModels.SteamWhite);
        }
    }

    private void SetSmokeColour(string color)
    {
        foreach (var puff in smoke)
            if (puff.MaterialOverride is StandardMaterial3D material)
                material.AlbedoColor = new Color(color).SrgbToLinear() with { A = .55f };
    }

    private void SetStackColour(string color)
    {
        foreach (var part in stack.GetChildren())
            if (part is MeshInstance3D mesh)
                mesh.MaterialOverride = Art.Mat(color);
    }

    /// <summary>The water of the hose from <paramref name="from"/> to the fire, or none.</summary>
    internal void Spray(Vector3? from)
    {
        bool on = from != null && fire.Visible;
        spray.Visible = on;
        if (on)
        {
            var start = from!.Value + Vector3.Up * 1.3f;
            var end = fire.Position + Vector3.Up * 1.8f;
            var along = end - start;
            float length = along.Length();
            spray.Position = start + along / 2;
            var up = along / Mathf.Max(.01f, length);
            var side = Mathf.Abs(up.Dot(Vector3.Up)) > .99f ? Vector3.Right : up.Cross(Vector3.Up).Normalized();
            spray.Basis = new Basis(side, up, side.Cross(up)) * Basis.FromScale(new Vector3(1, length, 1));
        }
        Water(on);
    }

    /// <summary>The rush of water, the hose or the tank filling at a hydrant: said once when it begins.</summary>
    internal void Water(bool on)
    {
        if (on && !watering)
            Sounded?.Invoke(RescueSound.Water, 1);
        watering = on;
    }

    /// <summary>A little animal waits by a road for the ambulance, facing the road.</summary>
    internal void ShowPatient(Vector3 at, Vector3 face, RescueAnimal animal)
    {
        Empty(patient);
        patient.Position = ground.At(at.X, at.Z);
        patient.Rotation = new Vector3(0, Mathf.Atan2(face.X, face.Z), 0);
        var figure = RescueModels.Animal(patient, animal, .9f);
        RescueModels.Bandage(figure);
        patient.Visible = true;
    }

    /// <summary>A lost young one sits by a road and cries.</summary>
    internal void ShowLost(Vector3 at, Vector3 face, RescueAnimal animal)
    {
        Empty(lost);
        lost.Position = ground.At(at.X, at.Z);
        lost.Rotation = new Vector3(0, Mathf.Atan2(face.X, face.Z), 0);
        var figure = RescueModels.Animal(lost, animal, .55f);
        RescueModels.Tear(figure);
        lost.Visible = true;
    }

    /// <summary>The mother of a lost young one waits at home, beside a wonder of the valley.</summary>
    internal void ShowMother(Vector3 at, Vector3 face, RescueAnimal animal)
    {
        Empty(mother);
        mother.Position = ground.At(at.X, at.Z);
        mother.Rotation = new Vector3(0, Mathf.Atan2(face.X, face.Z), 0);
        RescueModels.Animal(mother, animal, 1.1f);
        mother.Visible = true;
    }

    /// <summary>The young one is home: it sits by its mother, and nobody cries any more.</summary>
    internal void Reunite(RescueAnimal animal)
    {
        Empty(lost);
        lost.Position = mother.Position + mother.Basis.X * 1.1f;
        lost.Rotation = mother.Rotation;
        RescueModels.Animal(lost, animal, .55f);
        lost.Visible = true;
        Cry(0);
    }

    internal void HidePatient() => patient.Visible = false;

    internal void HideLost()
    {
        lost.Visible = false;
        Cry(0);
    }

    /// <summary>How loud the young one cries, 0 to 1 (<see cref="RescuePlans.CryLoudness"/>).</summary>
    internal void Cry(float loudness)
    {
        if (loudness > .001f && CryVolume <= .001f)
            cryRest = 0;
        CryVolume = loudness <= .001f ? 0 : loudness;
    }

    /// <summary>A cry of pain from the stretcher.</summary>
    internal void Ouch()
    {
        Sounded?.Invoke(RescueSound.Ouch, 1);
        Ouches++;
    }

    /// <summary>Everything a lesson showed goes away; the hydrants stay.</summary>
    internal void Clear()
    {
        fire.Visible = false;
        fireLeft = 0;
        Spray(null);
        patient.Visible = false;
        lost.Visible = false;
        mother.Visible = false;
        Cry(0);
    }

    /// <summary>The flames flicker and shrink as the fire goes out, the smoke rises, the waiting animals sway.</summary>
    internal void Tick(float delta)
    {
        time += delta;
        if (fire.Visible)
        {
            float strength = Mathf.Clamp(fireLeft / fireSize, 0, 1);
            flames.Visible = strength > .02f;
            flames.Scale = Vector3.One * (.35f + .65f * strength) * (1 + .08f * Mathf.Sin(time * 13));
            foreach (var tongue in flames.GetChildren())
                if (tongue is Node3D t)
                    t.Scale = new Vector3(1, 1 + .25f * Mathf.Sin(time * 9 + t.Position.X * 3 + t.Position.Z), 1);
            // Grey smoke while it burns, a little white steam once it is out.
            float height = burnt ? 6 : 24;
            for (int i = 0; i < Puffs; i++)
            {
                float u = Mathf.PosMod(time * (burnt ? .12f : .09f) + i / (float)Puffs, 1);
                var puff = smoke[i];
                puff.Position = new Vector3(Mathf.Sin(i * 2.3f + time * .4f) * (1 + u * 3), 3 + u * height, u * 2);
                float r = (burnt ? .35f : .6f) + u * (burnt ? .6f : 1.4f);
                puff.Scale = Vector3.One * r;
                puff.Visible = !burnt || u < .6f;
            }
        }
        if (patient.Visible)
            patient.Scale = new Vector3(1, 1 + .03f * Mathf.Sin(time * 3), 1);
        if (lost.Visible && CryVolume > 0)
        {
            lost.Rotation = lost.Rotation with { Z = .06f * Mathf.Sin(time * 8) };
            // The young one cries again and again, louder the nearer the car is.
            cryRest -= delta;
            if (cryRest <= 0)
            {
                Sounded?.Invoke(RescueSound.Cry, CryVolume);
                cryRest = 3.5f;
            }
        }
    }
}
