using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Ui;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The year of the valley in a game (<see cref="Year"/>): a new game is in the summer; the witch's panel offers the
/// four seasons; her winter snows, the snow lies down, the banks of snow rise beside the roads, a blizzard has no
/// lightning and the wheels cut ruts instead of a stamp trail; the snow lies deep in drifts and thin elsewhere, a drift
/// slows the car while the road does not, and the car cuts ruts and throws up snow there; a slow car passes a snowman
/// and a fast one knocks it down, and it stands again; her autumn rains, the ground stays damp with puddles, a hole of
/// mud slows the car, cuts ruts that stay when it drives on and dirties the car, and the rain washes a car that stands;
/// the autumn lays heaps of leaves that a car scatters and that heap up again; the spring melts the snow, blossoms and
/// sows flowers that a car lays flat for a while; a morning brings the next season with its own weather; and the
/// season is saved, while a save from before the year turned loads in the summer.
/// </summary>
public partial class YearChecks(Game game, World world, Vehicle car) : Node
{
    private Weather weather = null!;

    public override async void _Ready()
    {
        try
        {
            await Frame();
            weather = game.Weather;
            var rain = weather.GetChildren().OfType<MultiMeshInstance3D>().Single();
            var puddles = weather.GetChildren().OfType<Puddles>().Single();
            var bolt = weather.GetChildren().OfType<MeshInstance3D>().Single();
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Snow == 0 && weather.Mud == 0,
                "a new game is in the summer, with no snow and no mud"
            );

            // ---- The witch's winter ----
            Choose(ValleySeason.Winter);
            Check(
                weather.Year.Season == ValleySeason.Winter
                    && game.State == GameState.Exploring
                    && weather.Current == WeatherKind.Rain,
                "the witch's winter begins with snowfall and lets the car drive on"
            );
            Pass(1);
            Check(
                weather.Snowing && rain.Visible && (float)ShaderOf(rain).GetShaderParameter("snow") == 1,
                "what falls in the winter is snowflakes"
            );
            Pass(35);
            Check(weather.Snow > .95f, $"the snow lies down within half a minute of snowfall ({weather.Snow:0.00})");
            Check(!puddles.Visible && weather.Mud < .05f, "the winter ground is frozen: no puddles and no mud");

            // ---- The river and the ponds freeze over; the border river and the sea do not ----
            await Frame();
            Settle();
            var river = world
                .GetChildren()
                .OfType<River>()
                .Single()
                .GetChildren()
                .OfType<MeshInstance3D>()
                .Select(mesh => mesh.MaterialOverride)
                .OfType<ShaderMaterial>()
                .Single(material => material.Shader.ResourcePath.EndsWith("RiverWater.gdshader"));
            var open = world
                .BorderWater.GetChildren()
                .OfType<MeshInstance3D>()
                .Select(mesh => mesh.MaterialOverride)
                .OfType<ShaderMaterial>()
                .ToArray();
            Check(
                game.ValleyLook is { Look.Ice: > .99f }
                    && river.GetShaderParameter("freezes").VariantType == Variant.Type.Nil
                    && open.Length == 2
                    && open.All(material => !(bool)material.GetShaderParameter("freezes")),
                $"the river and the ponds freeze over in the winter ({game.ValleyLook?.Look.Ice:0.00}), and the border river and the sea stay open"
            );
            await Frame();
            Check(
                game.Drifts is { Visible: true, Count: > 50 } drifts
                    && drifts.Places.All(p =>
                        world.Routes.EdgeDistance(p) > .5f && world.OutlandRoutes.EdgeDistance(p) > .5f
                    ),
                $"banks of snow lie beside the roads ({game.Drifts?.Count ?? 0}), never on them"
            );
            Check(world.Plants.Blooms.Covered, "the flowers are under the snow");
            weather.Begin(WeatherKind.Storm);
            bool lightning = false;
            for (int i = 0; i < 300; i++)
            {
                weather.Tick(.1f);
                lightning |= bolt.Visible;
            }
            Check(!lightning && rain.Visible, "a winter storm is a blizzard, with no lightning");
            weather.Begin(WeatherKind.Clear, true);

            car.Appearance.ApplyTrail("hearts");
            await Drive(3);
            Check(car.Tracks.Ruts, "the wheels know they are in deep snow");
            Check(
                car.Tracks.SegmentCount > 10 && car.Tracks.Stamps?.Count == 0,
                $"in the snow the wheels cut ruts ({car.Tracks.SegmentCount}) instead of a trail of hearts"
            );
            car.Appearance.ApplyTrail("tyres");

            // ---- The snow lies deep in drifts and thin elsewhere, and a drift holds the car back ----
            var (deep, shallow) = YearSpots.Find(world, p => GroundDepth.SnowField(p.X, p.Z));
            var inDrift = GroundDepth.At(world, deep, weather.Snow, weather.Mud);
            var thinSnow = GroundDepth.At(world, shallow, weather.Snow, weather.Mud);
            Check(
                inDrift.Snow > .9f && thinSnow.Snow < .4f && inDrift.Drag > .4f && thinSnow.Drag < .05f,
                $"the snow lies in deep drifts ({inDrift.Snow:0.00}) and thin elsewhere ({thinSnow.Snow:0.00})"
            );
            await Drive(3);
            float onRoad = car.Speed;
            Check(car.Underfoot is { Firm: true, Drag: 0 }, "the ploughed road does not hold the car back");
            await Drive(3, deep);
            float inSnow = car.Speed;
            Check(
                onRoad > Settings.MaxSpeed * .9f && inSnow < onRoad * .65f && inSnow > 3,
                $"a deep drift slows the car ({inSnow:0.0} m/s against {onRoad:0.0} on the road), but it gets through"
            );
            Check(
                car.Tracks.RutCount.Snow > 10 && car.Spray.Spraying,
                $"the wheels cut deep ruts ({car.Tracks.RutCount.Snow}) and throw up the snow"
            );

            // ---- Snowmen ----
            await Frame();
            var scenery = game.Scenery!;
            var snowmen = scenery.Snowmen;
            Check(
                snowmen is { Visible: true, Count: >= 4 }
                    && snowmen.Standing == snowmen.Count
                    && snowmen.Places.All(p =>
                        world.Routes.EdgeDistance(p) > 2.5f && world.OutlandRoutes.EdgeDistance(p) > 2.5f
                    ),
                $"a few snowmen stand in the meadows beside the roads ({snowmen?.Count ?? 0})"
            );
            var snowman = snowmen!.Places.First();
            Check(
                !snowmen.Tick(.1f, new[] { (snowman + Vector3.Up * .3f, .5f) }),
                "a car that creeps up to a snowman leaves it standing"
            );
            Check(
                snowmen.Tick(.1f, new[] { (snowman + Vector3.Up * .3f, 6f) }) && snowmen.Standing == snowmen.Count - 1,
                "a car that drives into a snowman knocks it down"
            );
            var far = new[] { (snowman + new Vector3(100, 0, 0), 0f) };
            for (float t = 0; t < Snowmen.Rebuild + 1; t += .5f)
                snowmen.Tick(.5f, far);
            Check(snowmen.Standing == snowmen.Count, "a while later the snowman stands again");

            // ---- The season is saved ----
            string folder = DiagnosticArtifacts.PathFor($"year-checks/{Settings.Seed}");
            string path = $"{folder}/winter.json";
            Check(SaveStore.Write(game.CaptureProgress(), path), "a winter game can be saved");
            var saved = SaveStore.Read(path);
            Check(saved?.Day.Season == (int)ValleySeason.Winter, "the save keeps the season of the year");

            // ---- The witch's autumn ----
            Choose(ValleySeason.Autumn);
            Check(weather.Current == WeatherKind.Rain && !weather.Snowing, "the witch's autumn begins with rain");
            Pass(60);
            Check(weather.Snow < .05f, $"the snow melts away in the rain ({weather.Snow:0.00})");
            Check(weather.Wetness > .9f && weather.Mud > .6f, $"the rain makes mud ({weather.Mud:0.00})");
            await Frame();
            Check(!world.Plants.Blooms.Covered, "the flowers come out of the melted snow");
            Check(!car.Tracks.Ruts || car.Underfoot.Mud > .3f, "the wheels know the ground is muddy");

            // ---- The mud gathers in holes, which hold the car back and take ruts ----
            var (hole, firm) = YearSpots.Find(world, p => GroundDepth.MudField(p.X, p.Z));
            var inHole = GroundDepth.At(world, hole, weather.Snow, weather.Mud);
            var onFirm = GroundDepth.At(world, firm, weather.Snow, weather.Mud);
            Check(
                inHole.Mud > .6f && onFirm.Mud < .25f && inHole.Drag > .2f && onFirm.Drag == 0,
                $"the mud is deep in holes ({inHole.Mud:0.00}) and shallow on firm ground ({onFirm.Mud:0.00})"
            );
            await Drive(3, hole);
            Check(
                car.Speed < Settings.MaxSpeed * .85f && car.Tracks.RutCount.Mud > 10 && car.Spray.Spraying,
                $"a hole of mud slows the car ({car.Speed:0.0} m/s), the wheels cut ruts in it ({car.Tracks.RutCount.Mud}) and throw up mud"
            );
            car.Appearance.ApplyTrail("hearts");
            await Drive(1);
            Check(car.Tracks.RutCount.Mud > 10, "the ruts stay behind when the car goes on with a trail of hearts");
            car.Appearance.ApplyTrail("tyres");

            // ---- Heaps of leaves ----
            Pass(1);
            Settle();
            await Frame();
            var leaves = scenery.Leaves;
            Check(
                leaves is { Visible: true, Count: > 50 } && !snowmen.Visible,
                $"heaps of leaves lie under the trees in the autumn ({leaves?.Count ?? 0}), and the snowmen are gone"
            );
            var heap = leaves!.Places.First();
            Check(
                leaves.Tick(.1f, new[] { (heap + Vector3.Up * .3f, 5f) }) > 0 && leaves.Scattered == 1,
                "a car that drives through a heap of leaves scatters it"
            );
            for (float t = 0; t < LeafHeaps.Regrow + 6; t += .5f)
                leaves.Tick(.5f, new[] { (heap + new Vector3(100, 0, 0), 0f) });
            Check(leaves.Scattered == 0, "a while later the leaves heap up again");
            car.Mud.Set(0, car);
            await Drive(8);
            float dirty = car.Mud.Level;
            Check(dirty > .1f && car.Mud.Drawn, $"driving through the mud dirties the car ({dirty:0.00})");
            weather.Begin(WeatherKind.Rain);
            Pass(5);
            car.SetPose(car.Position, car.Heading);
            for (int i = 0; i < 30; i++)
                car.Mud.Tick(1, car, weather.Mud, weather.Precipitation);
            Check(car.Mud.Level < dirty, "the rain washes a car that stands");
            car.Mud.Set(0, car);
            Check(!car.Mud.Drawn, "a clean car has no mud drawn on it");
            weather.Begin(WeatherKind.Clear);
            Pass(150);
            Check(
                weather.Wetness > .4f && puddles.Visible,
                $"the autumn stays damp between its rains, and the puddles stay ({weather.Wetness:0.00})"
            );

            // ---- The witch's spring ----
            Choose(ValleySeason.Spring);
            Check(weather.Current == WeatherKind.Clear, "the witch's spring begins with sunshine");
            Settle();
            Check(game.ValleyLook is { Weights.X: > .99f }, "the spring tints the valley (and its trees blossom)");
            var flowers = scenery.Flowers;
            flowers.SowAll(car.Position);
            await Frame();
            Check(
                flowers is { Visible: true, Count: > 100 }
                    && leaves is { Visible: false }
                    && flowers.Places.All(p => world.Routes.EdgeDistance(p) > .5f),
                $"the meadows round the car are full of spring flowers ({flowers.Count}), off the roads"
            );
            var flower = flowers.Places.First();
            flowers.Tick(.1f, 1, car.Position, new[] { (flower + Vector3.Up * .3f, 5f) });
            Check(flowers.Flattened > 0, "a car that drives over the flowers lays them flat");
            for (float t = 0; t < SpringFlowers.StandAgain + 1; t += .5f)
                flowers.Tick(.5f, 1, car.Position, Array.Empty<(Vector3, float)>());
            Check(flowers.Flattened == 0, "a while later the flowers stand up again");
            await Frame();
            var yearBar = game.FindChild("HudYear", true, false) as YearBar;
            var clockBadge = game.FindChild("HudClock", true, false) as ClockPicture;
            Check(
                yearBar is { Season: ValleySeason.Spring }
                    && Mathf.Abs(yearBar.Progress - weather.Clock / Weather.DayLength) < .01f
                    && clockBadge != null
                    && Mathf.Abs(clockBadge.Hours - ClockPlans.HourOfValley(weather.Clock)) < .1f
                    && !clockBadge.Night,
                $"the badge at the top shows the spring, how far it has gone and the hour of the valley ({clockBadge?.Hours:0.00})"
            );
            weather.SetTime(DayTime.Night, instant: true);
            await Frame();
            Check(clockBadge is { Night: true }, "at night the badge has the moon by its dial");

            // ---- A morning brings the next season ----
            weather.SetTime(DayTime.Dawn, instant: true);
            var before = weather.Year.Season;
            Pass(59);
            Check(weather.Year.Season == before, "the season stays until the morning");
            Pass(2);
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Current == WeatherKind.Clear,
                "the morning after the spring brings the summer with sunshine"
            );
            weather.SetTime(DayTime.Dawn, instant: true);
            Pass(61);
            Check(
                weather.Year.Season == ValleySeason.Autumn && weather.Current == WeatherKind.Rain,
                "the morning after the summer brings the autumn with rain"
            );

            // ---- The winter melts into the spring, bit by bit ----
            Choose(ValleySeason.Winter);
            Pass(40);
            weather.SetTime(DayTime.Dawn, instant: true);
            Pass(59);
            var lastOfWinter = YearLook.Of(weather.Year.Season, weather.Clock / Weather.DayLength, weather.Snow);
            Pass(2);
            var firstOfSpring = YearLook.Of(weather.Year.Season, weather.Clock / Weather.DayLength, weather.Snow);
            Check(
                weather.Year.Season == ValleySeason.Spring && lastOfWinter.Distance(firstOfSpring) < .05f,
                "the morning turns the winter to the spring with no jump in the look of the valley"
            );
            await Frame();
            var look = game.ValleyLook!;
            float biggest = 0;
            YearLook? melting = null;
            for (float t = 0; t < 300; t += .5f)
            {
                var was = look.Look;
                Pass(.5f);
                look.Tick(.5f, weather.Clock / Weather.DayLength, weather.Snow, car.Position, 0, 0);
                biggest = Mathf.Max(biggest, was.Distance(look.Look));
                if (t >= 60 && melting == null)
                {
                    melting = look.Look;
                    Check(
                        weather.Snow is > .3f and < .9f && melting is { Winter: > .95f, Spring: 0, Flowers: 0 },
                        $"the snow melts bit by bit ({weather.Snow:0.00}) and the valley stays white while it lies"
                    );
                }
            }
            Check(
                weather.Snow == 0 && look.Look is { Winter: < .1f, Bare: < .5f, Spring: > .5f, Flowers: > .2f },
                $"after the thaw the grass greens, the trees leaf out and blossom and the flowers come up ({look.Look})"
            );
            Check(biggest < .05f, $"nothing of the look jumps while the spring comes ({biggest:0.000})");
            Check(
                look.Look.Ice < .2f && weather.Snow == 0,
                $"the ice of the river melts in the thaw ({look.Look.Ice:0.00})"
            );

            // ---- Loading ----
            game.RestoreProgress(saved!);
            Check(
                weather.Year.Season == ValleySeason.Winter && weather.Snow == 1,
                "a winter game is loaded in the winter, under its snow"
            );
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old["Day"]!.AsObject().Remove("Season");
            string oldFile = $"{folder}/before-the-year.json";
            File.WriteAllText(oldFile, old.ToJsonString());
            var read = SaveStore.Read(oldFile);
            Check(read is { Day.Season: -1 }, "a save from before the year turned loads");
            game.RestoreProgress(read!);
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Snow == 0,
                "and the valley of such a save is in the summer"
            );
            saved!.Day.Season = 7;
            Check(!Valid(saved), "a season that does not exist is refused");

            GD.Print("YEAR_CHECKS_OK");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            Input.ActionRelease("accelerate");
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    /// <summary>The witch's panel is opened and a season of it chosen.</summary>
    private void Choose(ValleySeason season)
    {
        game.OfferWeatherChoice();
        Check(
            game.State == GameState.WeatherChoice
                && game.FindChildren($"WitchSeason{season}", "", true, false).Any(node => !node.IsQueuedForDeletion()),
            $"the witch's panel offers the {season}"
        );
        game.SelectSeason((int)season);
    }

    /// <summary>The look of the year comes in whole, as it does a few seconds after the witch calls a season.</summary>
    private void Settle()
    {
        for (float t = 0; t < ValleySeasonLook.Blend + 1; t += .1f)
            game.ValleyLook?.Tick(.1f, weather.Clock / Weather.DayLength, weather.Snow, car.Position, 0, 0);
    }

    /// <summary>The weather goes on for <paramref name="seconds"/>, a tenth of a second at a time.</summary>
    private void Pass(float seconds)
    {
        for (float t = 0; t < seconds - .001f; t += .1f)
            weather.Tick(.1f);
    }

    /// <summary>
    /// The car drives along a road for <paramref name="seconds"/> of frames, feeling the ground of
    /// <paramref name="ground"/> (a drift, a hole of mud) or of the road where it starts, so the road's bends do not
    /// matter.
    /// </summary>
    private async Task Drive(float seconds, Vector3? ground = null)
    {
        var (start, forward) = YearSpots.Road(world);
        var feel = ground ?? start;
        var own = car.Ground;
        car.Ground = _ => GroundDepth.At(world, feel, weather.Snow, weather.Mud);
        car.SetPose(start + Vector3.Up * .15f, Mathf.Atan2(-forward.X, -forward.Z));
        await Frame();
        Input.ActionPress("accelerate");
        for (int frame = 0; frame < seconds * 60; frame++)
            await Frame();
        Input.ActionRelease("accelerate");
        car.Ground = own;
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static ShaderMaterial ShaderOf(GeometryInstance3D instance) => (ShaderMaterial)instance.MaterialOverride;

    private static bool Valid(SaveData data)
    {
        try
        {
            SaveRules.Validate(data);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }
}
