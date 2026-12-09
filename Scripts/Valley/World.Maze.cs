using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The garden maze for two (<c>docs/MAZE_PLAN.md</c>): a garden of low hedges with two paths, six gates and a chest,
/// and the goat gardener before it, beside a road of the land beyond the old valley, as near to the old valley as one
/// fits. Its place is chosen after the football pitch, from the roads and the ground alone, so nothing that was there
/// moves: the plants that stand in the garden are planned as before and only left out when it is built
/// (<see cref="InBorderfolkZone"/>). The place is held by <c>Tests/Worlds/seed-N.maze.txt</c>.
/// </summary>
public partial class World
{
    internal const int MazeGardenerId = ActorIds.MazeGardener;

    internal static bool IsMazeGardener(int id) => id == MazeGardenerId;

    /// <summary>Where the garden lies, or null in a valley without room.</summary>
    internal MazeSite? MazePlace { get; private set; }

    /// <summary>The garden with its hedges, gates, plates and chest.</summary>
    internal MazeGarden? MazeGarden { get; private set; }

    /// <summary>The goat gardener, Kozel zahradník Bertík, before the front hedge.</summary>
    internal Character? MazeGardener { get; private set; }

    /// <summary>How the garden's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string MazePlanNote { get; private set; } = "";

    /// <summary>The road side of the garden keeps this far from the places beside the roads planned before it.</summary>
    private const float MazeFromNeighbours = 75;

    /// <summary>
    /// Chooses the garden's place: of every place beside a road of the land beyond the old valley where the garden fits
    /// (<see cref="MazeFits"/>), the one nearest to the middle of the village. The passes after the first allow steeper
    /// ground; the last ones, which run only when no place fitted before, also let it come nearer to the sights of the
    /// valley.
    /// </summary>
    private void PlanMaze()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += 8)
            {
                var middle = curve.SampleBaked(along);
                var direction = (curve.SampleBaked(along + 2) - curve.SampleBaked(along - 2)) with { Y = 0 };
                if (direction.LengthSquared() < .01f)
                    continue;
                var right = Vector3.Up.Cross(direction.Normalized());
                foreach (int side in new[] { 1, -1 })
                {
                    var road = Ground.At(middle.X, middle.Z);
                    var inward = right * side;
                    var garden = road + inward * MazePlans.Mid;
                    places.Add((FlatDistance(garden, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f), (15f, .3f) })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new MazeSite(road, inward, Mathf.Atan2(inward.X, inward.Z));
                if (!MazeFits(frame, slope, sights))
                    continue;
                MazePlace = frame;
                MazePlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    MazePlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (MazePlace != null)
                break;
        }
        if (MazePlace == null)
            MazePlanNote = $"no place among {places.Count}";
        GD.Print($"MAZE GARDEN place={MazePlace != null} {MazePlanNote}");
    }

    /// <summary>
    /// The whole garden and its road side are on dry ground inside the valley and beyond the old one, off every other
    /// road, both rivers, the sand and the bridges, clear of every place planned before it (the football pitch too) and
    /// of the things those set by the roads, of the sheep's meadows and of the rally's arches and gates; its ground is
    /// no steeper than <paramref name="slope"/> metres from its lowest to its highest point. <paramref name="sights"/>
    /// scales how far it keeps from the sights of the valley.
    /// </summary>
    private bool MazeFits(MazeSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < MazeFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < MazeFromNeighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < MazeFromNeighbours
            || RescuePlace is { } rescue && FlatDistance(site.Road, rescue.Road) < MazeFromNeighbours
            || ShapePlace is { } shapes && FlatDistance(site.Road, shapes.Road) < MazeFromNeighbours
            || DuoPlace is { } duo && FlatDistance(site.Road, duo.Road) < MazeFromNeighbours
            || FootballPlace is { } pitch && FlatDistance(site.Road, pitch.Road) < MazeFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = MazePlans.ZoneAlongMin; along <= MazePlans.ZoneAlongMax; along += 3.5f)
        for (float across = -MazePlans.ZoneAcross; across <= MazePlans.ZoneAcross; across += 3.5f)
        {
            var p = site.Local(across, along);
            if (
                Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 8
                || !ValleyBounds.Contains(p.X, p.Z, 6)
                || along > 7 && OutlandRoutes.Distance(p) < 8
                || Routes.Distance(p) < 20
                || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 12
                || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 12
                || borders.Sand(p.X, p.Z) > .05f
                || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 3
                || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 25) != null
                || InBorderfolkZone(p)
                || NearRoadsideThing(p)
            )
                return false;
            if (MazePlans.InGarden(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        // The cars drive up the apron to the level deck of the garden, which must not rise too steeply by the ways in.
        float level = LevelDeck.LevelOver(
            (x, z) => Ground.Height(site.Local(x, z).X, site.Local(x, z).Z),
            MazePlans.Deck
        );
        for (float x = MazePlans.OuterFrom; x <= MazePlans.OuterTo; x += 1)
            foreach (int side in new[] { -1, 1 })
            {
                var p = site.Local(side * x, MazePlans.ApronStart);
                if (level - Ground.Height(p.X, p.Z) > MazePlans.MaxRise)
                    return false;
            }
        float away = 100 * sights;
        foreach (var home in BorderHomes)
            if (home != null && FlatDistance(middle, home.Road) < away)
                return false;
        if (
            LighthousePlace is { } light && FlatDistance(middle, light.Foot) < away
            || QuarryPlace is { } quarry && FlatDistance(middle, quarry.Position) < 80 * sights
            || DragonPlace is { } dragon && FlatDistance(middle, dragon.Lair) < away
            || SlopePlace is { } mountain && FlatDistance(middle, mountain.Position) < 80 * sights
            || BalloonPlace is { } balloon && FlatDistance(middle, balloon.Pad) < away
            || CastlePlace is { } castle && FlatDistance(middle, castle.Center) < away
        )
            return false;
        foreach (var spot in SheepSpots)
            if (FlatDistance(middle, spot) < 60)
                return false;
        foreach (var way in SheepWays)
        foreach (var p in way)
            if (FlatDistance(middle, p) < 50)
                return false;
        if (Rally is { } course)
            foreach (var stage in course.Stages)
            {
                if (FlatDistance(site.Road, course.At(stage.Start)) < 45)
                    return false;
                foreach (float gate in stage.Gates)
                    if (FlatDistance(site.Road, course.At(gate)) < 45)
                        return false;
            }
        return true;
    }

    /// <summary>Raises the garden, the goat gardener before its front hedge and the goat kid Mekulka by him.</summary>
    private void BuildMaze()
    {
        if (MazePlace is not { } site)
            return;
        var garden = new MazeGarden(site, Ground);
        AddChild(garden);
        Art.Outline(garden.Solid, .025f, .3f);
        MazeGarden = garden;
        var gardener = Character.Create(CharacterCatalog.MazeGardener);
        gardener.Role = new MazeRole();
        gardener.DressAsGoat();
        // No talk hint in the game for one: the gardener answers only two cars (MazeRole.ShowHint).
        gardener.SetRewardAvailable(false);
        gardener.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road.
        gardener.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(gardener);
        MazeGardener = gardener;
        var pet = new CollectorPet(
            WorldPetCatalog.GoatKid,
            gardener,
            () => garden.Stamps,
            MazePlans.Gardens,
            worldPets.Count
        );
        var seat = site.Local(MazePlans.KidSpot);
        pet.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(pet);
        AddWorldPet(pet);
    }

    /// <summary>The goat gardener is registered after the rooster referee, who came before him.</summary>
    private void RegisterMazeGardener()
    {
        if (MazeGardener != null)
            Register(MazeGardenerId, MazeGardener);
    }

    /// <summary>The garden, its hedges and its road side, where nothing else grows or stands.</summary>
    internal bool InMazeZone(Vector3 p) =>
        MazePlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            MazePlans.ZoneAlongMin,
            MazePlans.ZoneAlongMax,
            MazePlans.ZoneAcross
        );
}
