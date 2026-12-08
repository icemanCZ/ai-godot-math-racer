using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The shape yard of the giraffe crane driver (<c>docs/SHAPES_PLAN.md</c>): a fenced yard with the store of solids, the
/// board, the ramp with the skittles, the wall with the holes and the posts beside a road of the land beyond the old
/// valley, as near to the old valley as one fits, with the hedgehogs' plot by the road outside its fence. Its place is
/// chosen after the rescue station's, from the roads and the ground alone, so nothing that was there moves: the plants
/// that stand in the yard are planned as before and only left out when it is built (<see cref="InBorderfolkZone"/>). The
/// place is held by <c>Tests/Worlds/seed-N.shapes.txt</c>.
/// </summary>
public partial class World
{
    internal const int CraneId = ActorIds.Crane;

    internal static bool IsCrane(int id) => id == CraneId;

    /// <summary>Where the yard stands, or null in a valley without room.</summary>
    internal ShapeYardSite? ShapePlace { get; private set; }

    /// <summary>The yard with all it holds, and the hedgehogs' plot.</summary>
    internal ShapeYard? ShapeYard { get; private set; }

    /// <summary>The giraffe crane driver, Žirafa jeřábnice Žofie, behind the board.</summary>
    internal Character? Crane { get; private set; }

    /// <summary>How the yard's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string ShapePlanNote { get; private set; } = "";

    /// <summary>How far apart the places along the roads are that the yard is tried at.</summary>
    private const float ShapeStep = 8;

    /// <summary>The yard keeps this far from the homesteads, the lighthouse, the dragon, the balloon and the castle.</summary>
    private const float ShapeFromSights = 100;

    /// <summary>The gate keeps this far from the gates of the traffic park, the collection yard, the plaza and the station.</summary>
    private const float ShapeFromNeighbours = 75;

    /// <summary>
    /// Chooses the yard's place: of every place beside a road of the land beyond the old valley where the yard fits
    /// (<see cref="ShapeYardFits"/>), the one nearest to the middle of the village, so that the youngest find it soon.
    /// The passes after the first allow steeper ground; the last two, which run only when no place fitted before, also
    /// let the yard come nearer to the sights of the valley.
    /// </summary>
    private void PlanShapeYard()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += ShapeStep)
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
                    var yard = road + inward * (ShapePlans.FenceNear + ShapePlans.FenceFar) / 2;
                    places.Add((FlatDistance(yard, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f), (15f, .3f) })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new ShapeYardSite(road, inward, Mathf.Atan2(inward.X, inward.Z));
                if (!ShapeYardFits(frame, slope, sights))
                    continue;
                ShapePlace = frame;
                ShapePlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    ShapePlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (ShapePlace != null)
                break;
        }
        if (ShapePlace == null)
            ShapePlanNote = $"no place among {places.Count}";
        GD.Print($"SHAPE YARD place={ShapePlace != null} {ShapePlanNote}");
    }

    /// <summary>
    /// The whole yard, its gate and the hedgehogs' plot are on dry ground inside the valley and beyond the old one, off
    /// every other road, both rivers, the sand and the bridges, clear of every place planned before it (the traffic park,
    /// the collection yard, the clock plaza and the rescue station too) and of the things those set by the roads, of the
    /// sheep's meadows and of the rally's arches and gates; its ground is no steeper than <paramref name="slope"/> metres
    /// from its lowest to its highest point. <paramref name="sights"/> scales how far it keeps from the sights of the
    /// valley.
    /// </summary>
    private bool ShapeYardFits(ShapeYardSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < ShapeFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < ShapeFromNeighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < ShapeFromNeighbours
            || RescuePlace is { } rescue && FlatDistance(site.Road, rescue.Road) < ShapeFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = ShapePlans.ZoneAlongMin; along <= ShapePlans.ZoneAlongMax; along += 3.5f)
        for (float across = -ShapePlans.ZoneAcross; across <= ShapePlans.ZoneAcross; across += 3.5f)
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
            if (ShapePlans.InYard(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        float away = ShapeFromSights * sights;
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

    /// <summary>
    /// Whether a point is near a thing that an earlier place set by the roads: a pile of the collection yard, a stopped
    /// clock of the clock plaza, or a place of the rescue station or its hydrant.
    /// </summary>
    private bool NearRoadsideThing(Vector3 p)
    {
        const float Reach = 10;
        if (RecyclingPlace is { } yard)
            foreach (var pile in yard.Piles)
                if (FlatDistance(p, pile) < Reach)
                    return true;
        if (ClockPlace is { } plaza)
            foreach (var clock in plaza.Clocks)
                if (FlatDistance(p, clock) < Reach)
                    return true;
        if (RescuePlace is { } station)
            for (int i = 0; i < station.Spots.Length; i++)
                if (FlatDistance(p, station.Spots[i]) < Reach || FlatDistance(p, station.Hydrants[i]) < Reach)
                    return true;
        return false;
    }

    /// <summary>Raises the yard, the giraffe behind the board and her calf by her.</summary>
    private void BuildShapeYard()
    {
        if (ShapePlace is not { } site)
            return;
        var yard = new ShapeYard(site, Ground);
        AddChild(yard);
        Art.Outline(yard.Solid, .025f, .3f);
        ShapeYard = yard;
        var giraffe = Character.Create(CharacterCatalog.Crane);
        giraffe.Role = new CraneRole();
        giraffe.DressAsGiraffe();
        giraffe.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // She faces the gate over the board.
        giraffe.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(giraffe);
        Crane = giraffe;
        yard.Crane = giraffe;
        var calf = new CollectorPet(
            WorldPetCatalog.GiraffeCalf,
            giraffe,
            () => yard.Stamps,
            ShapePlans.Lessons,
            worldPets.Count
        );
        var seat = site.Local(ShapePlans.CalfSpot);
        calf.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(calf);
        AddWorldPet(calf);
    }

    /// <summary>The giraffe is registered after the St. Bernard, who came before her.</summary>
    private void RegisterCrane()
    {
        if (Crane != null)
            Register(CraneId, Crane);
    }

    /// <summary>The yard, its gate and the hedgehogs' plot, where nothing else grows or stands.</summary>
    internal bool InShapeYardZone(Vector3 p) =>
        ShapePlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            ShapePlans.ZoneAlongMin,
            ShapePlans.ZoneAlongMax,
            ShapePlans.ZoneAcross
        );
}
