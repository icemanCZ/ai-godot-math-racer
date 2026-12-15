using System.Linq;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the year of the valley (<see cref="Year"/>): "year-spring", "year-autumn" and "year-winter" the
/// road at the start as the child sees it from behind the car, in blossom, in the autumn rain with mud and puddles, and
/// under snow while it snows; "year-village-winter" the village from above under snow, its roofs white and banks of
/// snow beside its roads; "year-mud" the car from its side, covered in the mud of the autumn; "year-drift" the car that
/// has ploughed into a deep drift, with its ruts and the snow it throws up; "year-ruts-mud" the same in a hole of mud;
/// "year-snowman" a snowman in a meadow beside the road; "year-leaves" a heap of leaves under a tree; and
/// "year-flowers" a clump of the spring's flowers close up; those five play out over the game's own frames
/// (<see cref="Play"/>). The changes of season are moments of it seen from behind the car: "year-thaw" the snow melting
/// into the spring, "year-late-spring" the blossom falling and the flowers withering, "year-turning" the leaves turning
/// early in the autumn, "year-leaf-fall" the crowns thinning and the leaves heaped under them, and "year-first-snow" the
/// first snow of the winter on the last leaves. "year-ice" shows the river by the bridge frozen over, "year-freezing" the
/// same early in the winter, its ice growing from the banks, and "year-ice-zoo" the finished zoo with its ponds frozen.
/// </summary>
internal static class YearCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        var season = view switch
        {
            "year-spring" or "year-flowers" or "year-thaw" or "year-late-spring" => ValleySeason.Spring,
            "year-autumn" or "year-mud" or "year-ruts-mud" or "year-leaves" or "year-turning" or "year-leaf-fall" =>
                ValleySeason.Autumn,
            _ => ValleySeason.Winter,
        };
        // The views of a change of season show a moment of it: how far its day has gone and how much snow lies.
        (float Stage, float Snow)? moment = view switch
        {
            "year-thaw" => (.22f, .4f),
            "year-late-spring" => (.88f, 0),
            "year-turning" => (.12f, 0),
            "year-leaf-fall" => (.8f, 0),
            "year-first-snow" => (.08f, .3f),
            "year-freezing" => (.15f, .25f),
            _ => null,
        };
        var weather = game.Weather;
        weather.SetSeason(season, instant: true);
        weather.Begin(view is "year-winter" or "year-autumn" ? WeatherKind.Rain : WeatherKind.Clear, instant: true);
        if (season == ValleySeason.Autumn)
            weather.SetGround(0, 1, 1);
        if (moment == null)
        {
            // A whole season is seen at its middle, as the witch calls it, its spring long thawed.
            if (season == ValleySeason.Spring)
                weather.SetGround(0, 0, 0);
            game._Process(.1);
            game.ValleyLook?.Call(season);
        }
        else if (moment is { } at)
        {
            weather.SetGround(at.Snow, season == ValleySeason.Autumn ? .4f : at.Snow * .6f, .5f);
            game._Process(.1);
            game.ValleyLook?.Call(season, at.Stage);
        }
        if (view == "year-village-winter")
            car.SetPose(world.Village.Residents[0].Position + world.Village.Houses[0].Basis.Z * 3, 0);
        if (view == "year-ice-zoo" && world.Zoo is { } zoo)
        {
            zoo.SetStage(ZooPlans.Trips);
            var parked = zoo.Drop - zoo.Site.Inward * 6;
            car.SetPose(world.Ground.At(parked.X, parked.Z, .15f), 0);
        }
        // The colours of the season at once, and the weather's drops, the mud and the banks of snow made.
        for (int i = 0; i < 40; i++)
        {
            game._Process(.1);
            game.ValleyLook?.Tick(.5f, 0, weather.Snow, car.Position, 0, 0);
            weather.Tick(.1f);
        }
        if (season == ValleySeason.Autumn && moment == null)
            weather.SetGround(0, 1, 1);
        if (moment is { } still)
            weather.SetGround(still.Snow, weather.Mud, weather.Wetness);
        if (view == "year-mud")
            car.Mud.Set(.85f, car);
    }

    /// <summary>Whether the view plays out over the game's own frames (<see cref="Play"/>).</summary>
    internal static bool Plays(string view) =>
        view is "year-drift" or "year-ruts-mud" or "year-snowman" or "year-leaves" or "year-flowers";

    /// <summary>
    /// The views that need the game's own frames: the car ploughs into the deepest drift or hole of mud near the road
    /// and is framed from ahead, looking back along its ruts; it stands before the snowman or the heap of leaves
    /// nearest the road; or the camera looks close at a clump of the spring's flowers. The game's start puts the car
    /// and the camera back, so it waits for that first.
    /// </summary>
    internal static async Task Play(Node host, FollowCamera camera, World world, Vehicle car, string view)
    {
        var tree = host.GetTree();
        await host.ToSignal(tree.CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
        var scenery = world.GetNode<YearScenery>("YearScenery");
        var (road, _) = YearSpots.Road(world);
        switch (view)
        {
            case "year-drift" or "year-ruts-mud":
                var spot = YearSpots
                    .Find(
                        world,
                        view == "year-drift"
                            ? p => GroundDepth.SnowField(p.X, p.Z)
                            : p => GroundDepth.MudField(p.X, p.Z)
                    )
                    .High;
                var along = new Vector3(spot.X - road.X, 0, spot.Z - road.Z).Normalized();
                var from = world.Ground.At(spot.X - along.X * 9, spot.Z - along.Z * 9, .15f);
                car.SetPose(from, YearSpots.Facing(from, spot));
                camera.Snap();
                Input.ActionPress("accelerate");
                await host.ToSignal(tree.CreateTimer(1.6), SceneTreeTimer.SignalName.Timeout);
                Input.ActionRelease("accelerate");
                // Frozen where it got to, with what its wheels threw up still in the air.
                car.Active = false;
                camera.SetProcess(false);
                var eye = car.ToGlobal(new Vector3(7, 0, -1.5f));
                camera.GlobalPosition = world.Ground.At(eye.X, eye.Z, 3.6f);
                camera.LookAt(car.ToGlobal(new Vector3(0, 0, 3.5f)));
                break;
            case "year-snowman" or "year-leaves":
                var things = view == "year-snowman" ? scenery.Snowmen!.Places : scenery.Leaves!.Places;
                var thing = things.OrderBy(p => p.DistanceTo(road)).First();
                var stand = world.Ground.At(thing.X + 4.2f, thing.Z + 5.6f, .15f);
                car.SetPose(stand, YearSpots.Facing(stand, thing));
                car.Active = false;
                camera.SetProcess(false);
                var side = world.Ground.At(thing.X + 6.5f, thing.Z + 1.5f, 2.4f);
                camera.GlobalPosition = side;
                camera.LookAt(thing + Vector3.Up * (view == "year-snowman" ? 1 : .3f));
                break;
            case "year-flowers":
                scenery.Flowers.SowAll(car.Position);
                var clump = scenery.Flowers.Places.OrderBy(p => p.DistanceTo(car.Position)).First();
                camera.SetProcess(false);
                camera.GlobalPosition = world.Ground.At(clump.X + 1.6f, clump.Z + 1.8f, .9f);
                camera.LookAt(clump + Vector3.Up * .2f);
                break;
        }
        await host.ToSignal(tree.CreateTimer(.2), SceneTreeTimer.SignalName.Timeout);
    }

    /// <summary>Frames a view of the year, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, Vehicle car, string view)
    {
        if (!view.StartsWith("year-"))
            return false;
        switch (view)
        {
            case "year-village-winter":
                camera.SetProcess(false);
                var focus = world.Village.Center + Vector3.Up * 2;
                camera.GlobalPosition = focus + new Vector3(30, 27, 39);
                camera.LookAt(focus);
                return true;
            case "year-ice" or "year-freezing":
                // The river by the bridge from above, its ice from bank to bank or freezing from the banks in.
                camera.SetProcess(false);
                var bridge = new Vector3(River.CenterX(River.BridgeZ), River.BridgeHeight, River.BridgeZ);
                camera.GlobalPosition = bridge + new Vector3(30, 22, 30);
                camera.LookAt(bridge + new Vector3(0, -2, 6));
                return true;
            case "year-ice-zoo" when world.Zoo is { } zoo:
                camera.SetProcess(false);
                var inward = zoo.Site.Inward;
                camera.GlobalPosition = zoo.Drop - inward * 12 + Vector3.Up.Cross(inward) * 22 + Vector3.Up * 22;
                camera.LookAt(zoo.Drop + inward * 15);
                return true;
            case "year-mud":
                camera.SetProcess(false);
                camera.GlobalPosition = car.ToGlobal(new Vector3(3.6f, 1.4f, 1.2f));
                camera.LookAt(car.ToGlobal(new Vector3(0, .6f, 0)));
                return true;
        }
        // The road from behind the car, as the child sees it.
        return true;
    }
}
