using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// <c>--content-checks</c>: a valley has all of the game's content, whatever the seed. The generation is what makes it
/// so (every search has looser passes after its own rule, and plants are cleared where a site needs room); this suite
/// looks at a few seeds, among them those that once lacked something (3 the ship, 86 a beacon, 94 the forge of the
/// great line, 169 its hub), and <c>./test.ps1 -Suite content -Seeds (1..300)</c> is the sweep for a change to the
/// generation or a new feature.
/// </summary>
public partial class ContentChecks : Node
{
    private readonly World world;
    private readonly List<string> missing = new();

    public ContentChecks(World world) => this.world = world;

    private void Need(bool present, string what)
    {
        if (!present)
            missing.Add(what);
    }

    public override void _Ready()
    {
        try
        {
            var village = world.Village;
            Need(world.Animals.Length == World.QuestAnimalCount, "the roadside friends");
            Need(world.Witch != null && world.Sorcerer != null, "the witch and the sorcerer");
            Need(village.Residents.Count == 4, "the four house residents");
            Need(village.Traders.Count == 3, "the three shops");
            Need(village.BuildPlots.Count == PlotCount, "the six building plots");
            Need(village.BuildPlots.All(plot => plot.Resident != null), "a newcomer on every plot");
            Need(village.Farmer != null && village.Gardener != null, "the farmer and the gardener");
            Need(village.GemCollector != null && village.Toymaker != null, "the gem collector and the toymaker");

            Need(
                world.Ford != null && world.Beaver != null && world.Tracks != null,
                "the bridge, the beaver and the paths"
            );
            Need(world.HaulSources.Length == 3, "the quarry, the clay pit and the sand pit");
            Need(world.LogYard != null, "the log yard");
            Need(world.Industry.Length == WorksCatalog.Count, "the sawmill, the brickworks and the gravel works");
            Need(world.Glassworks != null, "the glassworks");
            Need(world.AllWorks.Count() == WorksCatalog.Total, "all five works");
            Need(world.Bakery != null && world.Farm != null, "the wheat farm and the bakery");
            Need(world.WheatField != null && world.FieldFarmer != null, "the wheat field and its farmer");
            Need(world.Playground is { Helper: not null }, "the playground and its keeper");
            Need(world.Railway is { Helper: not null }, "the railway and its stationmaster");
            Need(world.Zoo is { Helper: not null }, "the zoo and its keeper");
            Need(village.Mayor != null && world.ActorAt(World.MayorId) == village.Mayor, "the mayor on the square");
            Need(
                village.Glassmaker != null && world.ActorAt(World.GlassmakerId) == village.Glassmaker,
                "the lamp maker on the square"
            );
            Need(world.Hidden.Friends.Count == HiddenFriends.Total, "the small hidden friends");
            Need(world.AllWorks.All(works => works.Worker != null), "a worker at every works");
            Need(world.SourceWorkers.All(worker => worker != null), "the workers of the first sites");
            Need(world.ExtraSources.Length == SourceCatalog.Extra.Length, "a second site for every raw material");
            Need(world.ExtraSourceWorkers.All(worker => worker != null), "the workers of the second sites");
            Need(world.Projects.Length == BuildPlans.Count, "the bridge, the mill, the tower and the jetty");
            Need(world.Projects.All(project => project?.Builder != null), "a builder for every building");
            Need(world.Hunter != null && world.Pen != null, "the hunter and his pen");
            Need(world.Keepers.All(keeper => keeper != null), "the four keepers of the borders");
            Need(world.Lighthouse != null && world.QuarryPlace != null, "the lighthouse and the coast quarry");
            Need(world.PostOffice != null, "the post office");
            Need(world.DragonLair != null && world.SlopePlace != null, "the dragon and the mountain slope");
            Need(world.BalloonStation != null && world.Balloonist != null, "the balloon station");
            Need(
                world.TrackingTrails.Count == TrackingPlans.Animals && world.TrackingAnimal != null,
                "the forest keeper's trails"
            );
            Need(world.SheepSpots.Count == SheepPlans.Sheep && world.SheepFlock != null, "the shepherd's lost sheep");
            Need(
                world.Rally is { Stages.Count: RallyPlans.Stages } && world.RallyGates != null,
                "the ferrywoman's rally"
            );
            Need(
                world.Landmarks.Count == ExplorerPlans.Landmarks
                    && world.Cartographer != null
                    && world.LandmarkModels != null,
                "the owl's map and its wonders"
            );
            Need(
                world.ShellCove != null && world.BeachShells != null && world.ShellsOfTide(0).Length >= 6,
                "the shells of the beach"
            );
            Need(
                world.FerryPlace != null
                    && world.FerryLanding != null
                    && world.BirdIsland != null
                    && world.Birdwatcher != null
                    && world.ReedSpots.Count >= FerryPlans.PerVisit * 2,
                "the ferry to the bird island"
            );
            Need(
                world.Castle != null
                    && world.Castellan != null
                    && world.BeaconCount == CastlePlans.Beacons
                    && world.CastleGuestCount == CastlePlans.Guests,
                "the castle on the hill, its beacons and its guests"
            );
            Need(
                world.MainLine != null
                    && world.Engineer != null
                    && world.LineForge != null
                    && world.MainLinePlace is { Arms.Length: MainLinePlans.Arms },
                "the great railway line with its forge and its engine driver"
            );
            Need(
                world.Ship != null
                    && world.Shipyard != null
                    && world.TurtleIsland != null
                    && world.Captain != null
                    && world.ShipPlace is { Buoys.Length: >= 4 },
                "the ship Albatros, its shipyard, its captain and the turtle island"
            );
            Need(
                world.LighthouseBuildable
                    && world.FerryBuildable
                    && world.CastleBuildable
                    && world.BeaconsBuildable
                    && world.MainLineBuildable
                    && world.ShipBuildable,
                "the loads that build the lighthouse, the ferry, the castle, the beacons, the great line and the ship"
            );
            Need(world.TrafficPark != null && world.TrafficWarden != null, "the traffic park and its stork warden");
            Need(
                world.RecyclingYard != null && world.Recycler != null && world.LitterPiles != null,
                "the collection yard, its piles and its raccoon dustman"
            );
            Need(
                world.ClockTower != null
                    && world.Clockmaker != null
                    && world.StoppedClocks != null
                    && world.ClockPlace is { Clocks.Length: ClockPlans.Clocks },
                "the clock plaza, its four stopped clocks and its cat clockmaker"
            );
            Need(
                world.RescueStation != null
                    && world.Rescuer != null
                    && world.RescueScenes != null
                    && world.RescuePlace is { Spots.Length: RescuePlans.Spots, Hydrants.Length: RescuePlans.Spots },
                "the rescue station, its eight places by the roads with their hydrants and its St. Bernard"
            );
            Need(
                world.ShapeYard != null && world.Crane != null && world.ShapePlace != null,
                "the shape yard and its giraffe crane driver"
            );
            Need(
                world.DuoMeadow != null
                    && world.Ants != null
                    && world.DuoPlace != null
                    && world.DuoStoreNote != "in meadow",
                $"the ants' meadow for two, its ant carriers and their store by the road ({world.DuoStoreNote})"
            );
            Need(
                world.FootballPitch != null && world.Referee != null && world.FootballPlace != null,
                $"the football pitch for two and its rooster referee ({world.FootballPlanNote})"
            );
            Need(
                world.MazeGarden != null && world.MazeGardener != null && world.MazePlace != null,
                $"the garden maze for two and its goat gardener ({world.MazePlanNote})"
            );
            Need(
                world.MarketYard != null && world.Grocer != null && world.MarketPlace != null,
                $"the garden and market and its hamster stallholder ({world.MarketPlanNote})"
            );
            Need(
                world.DanceYard != null && world.Dancer != null && world.DancePlace != null,
                $"the dance meadow and its centipede dancer ({world.DancePlanNote})"
            );
            Need(
                world.SeasonsYard != null && world.Dormouse != null && world.SeasonsPlace != null,
                $"the wheel of the year and its dormouse ({world.SeasonsPlanNote})"
            );
            Need(
                world.MusicGlade != null && world.Bandmaster != null && world.MusicPlace != null,
                $"the music glade and its blackbird bandmaster ({world.MusicPlanNote})"
            );
            Need(
                world.IceCreamParlour != null
                    && world.IceCreamMan != null
                    && world.IceCreamPlace != null
                    && world.IceCreamSpots.Length >= IceCreamPlans.MinSpots,
                $"the ice-cream parlour, its penguin and {world.IceCreamSpots.Length} places of customers ({world.IceCreamPlanNote})"
            );
            Need(
                world.Duck != null && world.WorldPets.Count == WorldPetsExpected,
                $"the pets of the world ({world.WorldPets.Count} of {WorldPetsExpected})"
            );

            if (missing.Count > 0)
                throw new InvalidOperationException($"seed {Settings.Seed} lacks: {string.Join(", ", missing)}");
            GD.Print($"PASS: seed {Settings.Seed} has all the content");
            GD.Print("CONTENT_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private const int PlotCount = 6;

    /// <summary>
    /// The duck, five raw materials (wheat too), every works, the bridge, the mill, the tower, the ducklings, a pet per
    /// hidden kind, the little stationmaster of the railway, the baby panda of the zoo, the hunter's fawn, the postman's
    /// pigeon, the lighthouse keeper's gull, the dragon's little one, the balloonist's rooster, the forest keeper's
    /// squirrel, the shepherd's sheepdog puppy, the ferrywoman's otter, the owl's little owl, the crab of the beach, the heron's
    /// kingfisher, the ghost of the castle, the mole of the great line, the snail of the traffic park, the raccoon cub of
    /// the collection yard, the cuckoo of the clock plaza, the dalmatian puppy of the rescue station, the giraffe calf of the shape yard
    /// the little ant of the meadow for two, the chick of the football pitch, the goat kid of the garden maze, the hamster pup of the market, the centipede pup of the dance meadow, the dormouse kit of the wheel of the year,
    /// the woodpecker chick of the music glade and the penguin chick of the ice-cream parlour.
    /// </summary>
    private static readonly int WorldPetsExpected =
        1 + 5 + WorksCatalog.Total + 3 + WorldPetCatalog.DucklingDeliveries.Length + HiddenFriends.KindCount + 3 + 25;
}
