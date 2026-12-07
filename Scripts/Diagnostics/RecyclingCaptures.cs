using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the collection yard (<c>docs/RECYCLING_PLAN.md</c>), staged through a save like a loaded game:
/// "recycling" the yard from high over its gate with the plastic done (the bench stands by its container),
/// "recycling-full" the same with a full card (every product, the second row open, the cub), "recycling-close" the
/// raccoon by the gate, "recycling-panel" his eco card in the middle of the second row, and a run: "recycling-pile" the
/// car by the first pile with the corner panel, "recycling-tip" the car on the pad of the plastic just after its
/// container took the load (the trailer tips in frames of its own, so the picture shows it emptied, with the coins and
/// the next note), "recycling-wrong" the car at a wrong container while the right one blinks and the golden arrow
/// shows the right pad, "recycling-mixed" the big clean-up's bag on the trailer before the gate.
/// </summary>
internal static class RecyclingCaptures
{
    /// <summary>The pile of the runs staged here: the first plastic one, whatever the arrows would choose.</summary>
    private const int Pile = 0;

    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.RecyclingYard is not { } yard || world.Recycler is not { } raccoon)
            return;
        var site = yard.Site;
        var data = game.CaptureProgress();
        var save = data.Recycling;
        save.Cleared = new bool[RecyclingPlans.Piles];
        save.FirstTry = new bool[RecyclingPlans.Piles];
        save.Cup = false;
        // Every pile with a full card or the clean-up, the first row and two of the second on the card, otherwise the plastic.
        int[] done = view switch
        {
            "recycling-full" or "recycling-mixed" => Enumerable.Range(0, RecyclingPlans.Piles).ToArray(),
            "recycling-panel" => Enumerable.Range(0, 10).ToArray(),
            "recycling" or "recycling-close" => RecyclingPlans.PilesOf(WasteKind.Plastic).ToArray(),
            _ => [],
        };
        foreach (int i in done)
        {
            save.Cleared[i] = true;
            save.FirstTry[i] = i % 3 != 1;
        }
        save.Cup = view == "recycling-full";
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void OnPad(WasteKind kind)
        {
            int slot = site.Slots[(int)kind];
            car.SetPose(yard.WorldAt(RecyclingPlans.Pad(slot), .15f), site.Heading(RecyclingPlans.PadDirection(slot)));
            Frames(12);
        }
        void Open()
        {
            var by = site.Local(-8, 1);
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), site.Heading(new(-1, 0)));
            Frames(1);
            game.OpenRecycler(raccoon);
        }
        void Fetch()
        {
            var p = site.Piles[Pile];
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), Mathf.Atan2(p.X - site.Middle.X, p.Z - site.Middle.Z));
            Frames(12);
        }
        var gate = site.Local(-RecyclingPlans.Lane, -6);
        car.SetPose(world.Ground.At(gate.X, gate.Z, .15f), site.Heading(new(0, 1)));
        switch (view)
        {
            case "recycling-panel":
                Open();
                break;
            case "recycling-pile":
                Open();
                game.BeginRecycling();
                Fetch();
                break;
            case "recycling-tip":
                Open();
                game.BeginRecycling();
                Fetch();
                OnPad(RecyclingPlans.PileKind(Pile));
                break;
            case "recycling-wrong":
                Open();
                game.BeginRecycling();
                Fetch();
                OnPad(
                    RecyclingPlans.Kinds.Select(spec => spec.Kind).First(kind => kind != RecyclingPlans.PileKind(Pile))
                );
                Frames(4);
                break;
            case "recycling-mixed":
                Open();
                game.BeginRecyclingCleanup();
                car.SetPose(world.Ground.At(gate.X, gate.Z, .15f), site.Heading(new(0, 1)));
                break;
        }
        Frames(10);
    }

    /// <summary>Frames a view of the collection yard, or says it is not one; a run keeps the game's camera.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("recycling") || world.RecyclingYard is not { } yard)
            return false;
        if (view is "recycling-panel" or "recycling-pile" or "recycling-mixed")
            return true;
        camera.SetProcess(false);
        var site = yard.Site;
        if (view == "recycling-close" && world.Recycler is { } raccoon)
        {
            // Beside the gate: the raccoon with his broom, the cub by his feet, the board of colours behind.
            camera.GlobalPosition = yard.WorldAt(RecyclingPlans.RecyclerSpot + new Vector2(6, -5), 2.4f);
            camera.LookAt(raccoon.GlobalPosition + Vector3.Up * 1.2f);
        }
        else if (view is "recycling-tip" or "recycling-wrong")
        {
            // From the island across the lane: the container of the plastic, the car on its pad or by the neighbour.
            int slot = site.Slots[(int)RecyclingPlans.PileKind(Pile)];
            var at = RecyclingPlans.Container(slot);
            camera.GlobalPosition = yard.WorldAt(new Vector2(-at.X * .1f, at.Y - 9), 7);
            camera.LookAt(yard.WorldAt(at + new Vector2(0, 2), 1));
        }
        else
        {
            // From high over the road before the gate: the fence, both rows, the island and the products.
            camera.GlobalPosition = yard.WorldAt(new Vector2(30, -14), 30);
            camera.LookAt(yard.WorldAt(new Vector2(0, 28)));
        }
        return true;
    }
}
