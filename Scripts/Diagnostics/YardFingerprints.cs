using System.Collections.Generic;
using System.IO;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The files of <see cref="WorldFingerprint"/> for the yards and glades beside the roads of the outland, from the traffic
/// park on: where each one stands and its character. Each has a file of its own in <c>Tests/Worlds</c>, written once by
/// the tool <c>write-world-fingerprint</c> and never changed after, so that a yard that came later moves nothing of
/// those before it.
/// </summary>
internal static class YardFingerprints
{
    private static string Folder => WorldFingerprint.Folder;

    private static string P(Vector3 p) => WorldFingerprint.P(p);

    /// <summary>
    /// What came after the ship (<c>docs/TRAFFIC_PARK_PLAN.md</c>): the traffic park beside a road, its corners, the
    /// middle crossroads with the light, the stork warden and his snail.
    /// </summary>
    internal static string TrafficParkFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.trafficpark.txt");

    internal static List<string> TrafficParkLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.TrafficParkPlace is not { } site)
        {
            lines.Add($"traffic park none {world.TrafficParkPlanNote}");
            return lines;
        }
        lines.Add($"traffic park road {P(site.Road)} inward {P(site.Inward)} {world.TrafficParkPlanNote}");
        lines.Add(
            $"corners {P(site.Local(-TrafficParkPlans.FenceAcross, TrafficParkPlans.FenceNear))} "
                + $"{P(site.Local(TrafficParkPlans.FenceAcross, TrafficParkPlans.FenceFar))}"
        );
        lines.Add($"light {P(site.Local(TrafficParkPlans.Node(4)))} talk {P(site.Talk)}");
        if (world.TrafficWarden is { } warden)
            lines.Add($"warden {world.ActorId(warden)} {warden.DisplayName} {P(warden.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the traffic park (<c>docs/RECYCLING_PLAN.md</c>): the collection yard beside a road, the order of
    /// its containers, its fourteen piles by the roads and the raccoon dustman.
    /// </summary>
    internal static string RecyclingFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.recycling.txt");

    internal static List<string> RecyclingLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.RecyclingPlace is not { } site)
        {
            lines.Add($"recycling yard none {world.RecyclingPlanNote}");
            return lines;
        }
        lines.Add($"recycling yard road {P(site.Road)} inward {P(site.Inward)} {world.RecyclingPlanNote}");
        lines.Add($"slots {string.Join(" ", site.Slots)} talk {P(site.Talk)}");
        for (int i = 0; i < site.Piles.Length; i++)
            lines.Add($"pile {i} {RecyclingPlans.PileKind(i)} {RecyclingPlans.PileItem(i)} {P(site.Piles[i])}");
        if (world.Recycler is { } raccoon)
            lines.Add($"recycler {world.ActorId(raccoon)} {raccoon.DisplayName} {P(raccoon.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the collection yard (<c>docs/CLOCK_TOWER_PLAN.md</c>): the clock plaza beside a road, its four
    /// stopped clocks by the roads with the hours they show, and the cat clockmaker.
    /// </summary>
    internal static string ClockFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.clock.txt");

    internal static List<string> ClockLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.ClockPlace is not { } site)
        {
            lines.Add($"clock plaza none {world.ClockPlanNote}");
            return lines;
        }
        lines.Add($"clock plaza road {P(site.Road)} inward {P(site.Inward)} {world.ClockPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        for (int i = 0; i < site.Clocks.Length; i++)
            lines.Add($"stopped clock {i} hour {site.Hours[i]} {P(site.Clocks[i])} face {P(site.Faces[i])}");
        if (world.Clockmaker is { } cat)
            lines.Add($"clockmaker {world.ActorId(cat)} {cat.DisplayName} {P(cat.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the clock plaza (<c>docs/RESCUE_PLAN.md</c>): the rescue station beside a road, its eight places
    /// by the roads with their hydrants, and the St. Bernard.
    /// </summary>
    internal static string RescueFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.rescue.txt");

    internal static List<string> RescueLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.RescuePlace is not { } site)
        {
            lines.Add($"rescue station none {world.RescuePlanNote}");
            return lines;
        }
        lines.Add($"rescue station road {P(site.Road)} inward {P(site.Inward)} {world.RescuePlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        for (int i = 0; i < site.Spots.Length; i++)
            lines.Add($"rescue place {i} {P(site.Spots[i])} face {P(site.Faces[i])} hydrant {P(site.Hydrants[i])}");
        if (world.Rescuer is { } dog)
            lines.Add($"rescuer {world.ActorId(dog)} {dog.DisplayName} {P(dog.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the rescue station (<c>docs/SHAPES_PLAN.md</c>): the shape yard beside a road, the hedgehogs'
    /// plot by its gate, and the giraffe.
    /// </summary>
    /// <summary>
    /// What came after the shape yard (<c>docs/DUO_PLAN.md</c>): the ants' meadow for two beside a road, their store
    /// along it, and the ant carriers.
    /// </summary>
    internal static string DuoFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.duo.txt");

    internal static List<string> DuoLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.DuoPlace is not { } site)
        {
            lines.Add($"duo meadow none {world.DuoPlanNote}");
            return lines;
        }
        lines.Add($"duo meadow road {P(site.Road)} inward {P(site.Inward)} {world.DuoPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)} store {P(site.Store)} {world.DuoStoreNote}");
        if (world.Ants is { } ants)
            lines.Add($"ants {world.ActorId(ants)} {ants.DisplayName} {P(ants.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the ants' meadow (<c>docs/FOOTBALL_PLAN.md</c>): the football pitch for two beside a road and its
    /// rooster referee.
    /// </summary>
    internal static string FootballFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.football.txt");

    internal static List<string> FootballLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.FootballPlace is not { } site)
        {
            lines.Add($"football pitch none {world.FootballPlanNote}");
            return lines;
        }
        lines.Add($"football pitch road {P(site.Road)} inward {P(site.Inward)} {world.FootballPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.Referee is { } referee)
            lines.Add($"referee {world.ActorId(referee)} {referee.DisplayName} {P(referee.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the football pitch (<c>docs/MAZE_PLAN.md</c>): the garden maze for two beside a road and its goat
    /// gardener.
    /// </summary>
    internal static string MazeFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.maze.txt");

    internal static List<string> MazeLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.MazePlace is not { } site)
        {
            lines.Add($"maze garden none {world.MazePlanNote}");
            return lines;
        }
        lines.Add($"maze garden road {P(site.Road)} inward {P(site.Inward)} {world.MazePlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)} chest {P(site.Chest)}");
        if (world.MazeGardener is { } gardener)
            lines.Add($"gardener {world.ActorId(gardener)} {gardener.DisplayName} {P(gardener.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the garden maze (<c>docs/MARKET_PLAN.md</c>): the garden and market beside a road and its hamster
    /// stallholder.
    /// </summary>
    internal static string MarketFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.market.txt");

    internal static List<string> MarketLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.MarketPlace is not { } site)
        {
            lines.Add($"market yard none {world.MarketPlanNote}");
            return lines;
        }
        lines.Add($"market yard road {P(site.Road)} inward {P(site.Inward)} {world.MarketPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.Grocer is { } grocer)
            lines.Add($"grocer {world.ActorId(grocer)} {grocer.DisplayName} {P(grocer.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the garden and market (<c>docs/DANCE_PLAN.md</c>): the dance meadow beside a road and its
    /// centipede dancer.
    /// </summary>
    internal static string DanceFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.dance.txt");

    internal static List<string> DanceLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.DancePlace is not { } site)
        {
            lines.Add($"dance yard none {world.DancePlanNote}");
            return lines;
        }
        lines.Add($"dance yard road {P(site.Road)} inward {P(site.Inward)} {world.DancePlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.Dancer is { } dancer)
            lines.Add($"dancer {world.ActorId(dancer)} {dancer.DisplayName} {P(dancer.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the dance meadow (<c>docs/SEASONS_PLAN.md</c>): the wheel of the year beside a road and its
    /// dormouse.
    /// </summary>
    internal static string SeasonsFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.seasons.txt");

    internal static List<string> SeasonsLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.SeasonsPlace is not { } site)
        {
            lines.Add($"seasons yard none {world.SeasonsPlanNote}");
            return lines;
        }
        lines.Add($"seasons yard road {P(site.Road)} inward {P(site.Inward)} {world.SeasonsPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.Dormouse is { } dormouse)
            lines.Add($"dormouse {world.ActorId(dormouse)} {dormouse.DisplayName} {P(dormouse.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the wheel of the year (<c>docs/MUSIC_PLAN.md</c>): the music glade beside a road and its blackbird
    /// bandmaster.
    /// </summary>
    internal static string MusicFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.music.txt");

    internal static List<string> MusicLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.MusicPlace is not { } site)
        {
            lines.Add($"music glade none {world.MusicPlanNote}");
            return lines;
        }
        lines.Add($"music glade road {P(site.Road)} inward {P(site.Inward)} {world.MusicPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.Bandmaster is { } bandmaster)
            lines.Add($"bandmaster {world.ActorId(bandmaster)} {bandmaster.DisplayName} {P(bandmaster.Position)}");
        return lines;
    }

    /// <summary>
    /// What came after the music glade (<c>docs/ICECREAM_PLAN.md</c>): the ice-cream parlour beside a road, its penguin and
    /// the places of its customers by the roads beyond the old valley.
    /// </summary>
    internal static string IceCreamFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.icecream.txt");

    internal static List<string> IceCreamLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.IceCreamPlace is not { } site)
        {
            lines.Add($"ice-cream parlour none {world.IceCreamPlanNote}");
            return lines;
        }
        lines.Add($"ice-cream parlour road {P(site.Road)} inward {P(site.Inward)} {world.IceCreamPlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)}");
        if (world.IceCreamMan is { } penguin)
            lines.Add($"penguin {world.ActorId(penguin)} {penguin.DisplayName} {P(penguin.Position)}");
        lines.Add($"customer places {world.IceCreamSpots.Length}");
        foreach (var spot in world.IceCreamSpots)
            lines.Add($"place {P(spot.At)} face {P(spot.Face)} {spot.Side}");
        return lines;
    }

    internal static string ShapesFileFor(int seed) => Path.Combine(Folder, $"seed-{seed}.shapes.txt");

    internal static List<string> ShapesLines(World world)
    {
        var lines = new List<string> { $"seed {Settings.Seed}" };
        if (world.ShapePlace is not { } site)
        {
            lines.Add($"shape yard none {world.ShapePlanNote}");
            return lines;
        }
        lines.Add($"shape yard road {P(site.Road)} inward {P(site.Inward)} {world.ShapePlanNote}");
        lines.Add($"middle {P(site.Middle)} talk {P(site.Talk)} house {P(site.House)}");
        if (world.Crane is { } giraffe)
            lines.Add($"crane {world.ActorId(giraffe)} {giraffe.DisplayName} {P(giraffe.Position)}");
        return lines;
    }
}
