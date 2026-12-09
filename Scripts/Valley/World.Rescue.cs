using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The rescue station of the St. Bernard rescuer (<c>docs/RESCUE_PLAN.md</c>): a fenced yard with three garages beside a
/// road of the land beyond the old valley, as near to the old valley as one fits, and eight places by the roads round it,
/// each with a hydrant. Its place is chosen after the clock plaza's, from the roads and the ground alone; the places are
/// picked with random numbers of their own (<see cref="RescueSeed"/>), so nothing that was there moves: the plants that
/// stand in the yard are planned as before and only left out when it is built (<see cref="InBorderfolkZone"/>), and the
/// places lie on the verges, where they take nothing away. The place and the places by the roads are held by
/// <c>Tests/Worlds/seed-N.rescue.txt</c>.
/// </summary>
public partial class World
{
    internal const int RescuerId = ActorIds.Rescuer;

    internal static bool IsRescuer(int id) => id == RescuerId;

    /// <summary>Where the station stands and where its places by the roads are, or null in a valley without room.</summary>
    internal RescueSite? RescuePlace { get; private set; }

    /// <summary>The yard, the garages, the tower of 112, the infirmary, the hydrant and the phone.</summary>
    internal RescueStation? RescueStation { get; private set; }

    /// <summary>The hydrants by the roads and what a lesson shows there: a fire, a little animal, a young one.</summary>
    internal RescueScenes? RescueScenes { get; private set; }

    /// <summary>The St. Bernard rescuer, Bernardýn záchranář Barry, beside the gate.</summary>
    internal Character? Rescuer { get; private set; }

    /// <summary>How the station's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string RescuePlanNote { get; private set; } = "";

    private const int RescueSeed = 9137;

    /// <summary>How far apart the places along the roads are that the station is tried at.</summary>
    private const float RescueStep = 8;

    /// <summary>How far apart the places along the roads are that a place of the lessons is tried at.</summary>
    private const float RescueSpotStep = 12;

    /// <summary>The station keeps this far from the homesteads, the lighthouse, the dragon, the balloon and the castle.</summary>
    private const float RescueFromSights = 100;

    /// <summary>The gate keeps this far from the gates of the traffic park, the collection yard and the clock plaza.</summary>
    private const float RescueFromNeighbours = 70;

    /// <summary>
    /// Chooses the station's place: of every place beside a road of the land beyond the old valley where the yard fits
    /// (<see cref="RescueStationFits"/>) and its eight places find room on the verges round it
    /// (<see cref="PlanRescueSpots"/>), the one nearest to the middle of the village, so that the youngest find it soon.
    /// The passes after the first allow steeper ground; the last two, which run only when no place fitted before, also
    /// let the yard come nearer to the sights of the valley.
    /// </summary>
    private void PlanRescueStation()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += RescueStep)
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
                    var yard = road + inward * (RescuePlans.FenceNear + RescuePlans.FenceFar) / 2;
                    places.Add((FlatDistance(yard, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f) })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new RescueSite(
                    road,
                    inward,
                    Mathf.Atan2(inward.X, inward.Z),
                    new Vector3[0],
                    new Vector3[0],
                    new Vector3[0]
                );
                if (!RescueStationFits(frame, slope, sights) || PlanRescueSpots(frame) is not { } spots)
                    continue;
                RescuePlace = frame with
                {
                    Spots = spots.Select(s => s.At).ToArray(),
                    Faces = spots.Select(s => s.Face).ToArray(),
                    Hydrants = spots.Select(s => s.Hydrant).ToArray(),
                };
                RescuePlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    RescuePlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (RescuePlace != null)
                break;
        }
        if (RescuePlace == null)
            RescuePlanNote = $"no place among {places.Count}";
        GD.Print($"RESCUE STATION place={RescuePlace != null} {RescuePlanNote}");
    }

    /// <summary>
    /// The whole yard, its gate and the St. Bernard's corner are on dry ground inside the valley and beyond the old one,
    /// off every other road, both rivers, the sand and the bridges, clear of every place planned before it (the traffic
    /// park, the collection yard and the clock plaza too), of the sheep's meadows and of the rally's arches and gates; its
    /// ground is no steeper than <paramref name="slope"/> metres from its lowest to its highest point.
    /// <paramref name="sights"/> scales how far it keeps from the sights of the valley.
    /// </summary>
    private bool RescueStationFits(RescueSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < RescueFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < RescueFromNeighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < RescueFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = RescuePlans.ZoneAlongMin; along <= RescuePlans.ZoneAlongMax; along += 3.5f)
        for (float across = -RescuePlans.ZoneAcross; across <= RescuePlans.ZoneAcross; across += 3.5f)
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
            )
                return false;
            if (RescuePlans.InYard(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        float away = RescueFromSights * sights;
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

    /// <summary>Whether a point on a verge is free for a place of the lessons or its hydrant.</summary>
    private bool RescueVergeFree(Vector3 p, RescueSite site, float verge)
    {
        var borders = WorldLayout.Plan.Borders;
        return !(
            Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 12
            || !ValleyBounds.Contains(p.X, p.Z, 8)
            || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 4
            || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 4
            || borders.Sand(p.X, p.Z) > .05f
            || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 1.5f
            || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 15) != null
            || Routes.Distance(p) < 10
            || OutlandRoutes.Distance(p) < verge - 1.5f
            || InBorderfolkZone(p)
            || NearLitter(p)
            || NearStoppedClock(p)
            || InSiteRectangle(p, site.Road, site.Inward, -8, RescuePlans.ZoneAlongMax + 4, RescuePlans.ZoneAcross + 4)
        );
    }

    /// <summary>Whether a point is near a stopped clock of the clock plaza, which stand on the verges as well.</summary>
    private bool NearStoppedClock(Vector3 p)
    {
        if (ClockPlace is not { } plaza)
            return false;
        foreach (var clock in plaza.Clocks)
            if (FlatDistance(p, clock) < 25)
                return true;
        return false;
    }

    /// <summary>
    /// The eight places of the lessons round a station at <paramref name="site"/>: places on the verges of the roads beyond
    /// the old valley, between <see cref="RescuePlans.SpotNearest"/> and <see cref="RescuePlans.SpotFarthest"/> from the
    /// station (further only if the roads round it are few), each with room for a hydrant
    /// <see cref="RescuePlans.HydrantAlong"/> along the road on the same side, off the bridges, the rivers, the sand, every
    /// place planned before, the piles, the stopped clocks and the station itself, and
    /// <see cref="RescuePlans.SpotSpacing"/> apart (closer only if they do not fit so). They are picked in an order of
    /// their own random numbers. Null when fewer than eight fit.
    /// </summary>
    private (Vector3 At, Vector3 Face, Vector3 Hydrant)[]? PlanRescueSpots(RescueSite site)
    {
        var middle = site.Middle;
        foreach (var (nearest, farthest) in new[] { (RescuePlans.SpotNearest, RescuePlans.SpotFarthest), (60f, 1000f) })
        {
            var candidates = new List<(Vector3 At, Vector3 Face, Vector3 Hydrant)>();
            foreach (var route in OutlandRoutePoints)
            {
                if (route.Length < 2)
                    continue;
                using var curve = WorldPlan.CreateCurve(route);
                float length = curve.GetBakedLength();
                float reach = RescuePlans.HydrantAlong + 3;
                for (float along = reach; along + reach < length; along += RescueSpotStep)
                {
                    var road = curve.SampleBaked(along);
                    float distance = FlatDistance(road, middle);
                    if (distance < nearest || distance > farthest)
                        continue;
                    var direction = (curve.SampleBaked(along + 3) - curve.SampleBaked(along - 3)) with { Y = 0 };
                    if (direction.LengthSquared() < .01f)
                        continue;
                    var right = Vector3.Up.Cross(direction.Normalized());
                    var further = curve.SampleBaked(along + RescuePlans.HydrantAlong);
                    var furtherDirection = (
                        curve.SampleBaked(along + RescuePlans.HydrantAlong + 3)
                        - curve.SampleBaked(along + RescuePlans.HydrantAlong - 3)
                    ) with
                    {
                        Y = 0,
                    };
                    if (furtherDirection.LengthSquared() < .01f)
                        continue;
                    var furtherRight = Vector3.Up.Cross(furtherDirection.Normalized());
                    foreach (int side in new[] { 1, -1 })
                    {
                        var p = road + right * side * RescuePlans.SpotVerge;
                        var h = further + furtherRight * side * RescuePlans.HydrantVerge;
                        if (
                            !RescueVergeFree(p, site, RescuePlans.SpotVerge)
                            || !RescueVergeFree(h, site, RescuePlans.HydrantVerge)
                        )
                            continue;
                        candidates.Add((Ground.At(p.X, p.Z), -right * side, Ground.At(h.X, h.Z)));
                    }
                }
            }
            var rng = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + RescueSeed) * 7417UL };
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.RandiRange(0, i);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            foreach (float spacing in new[] { RescuePlans.SpotSpacing, 50f, 35f })
            {
                var picked = new List<(Vector3 At, Vector3 Face, Vector3 Hydrant)>();
                foreach (var p in candidates)
                {
                    bool apart = true;
                    foreach (var q in picked)
                        if (FlatDistance(p.At, q.At) < spacing)
                        {
                            apart = false;
                            break;
                        }
                    if (!apart)
                        continue;
                    picked.Add(p);
                    if (picked.Count == RescuePlans.Spots)
                        return picked.ToArray();
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Where a caller from a wonder of the valley waits, and where a lost young one's mother waits at home: on the verge
    /// of the road the wonder is seen from, towards the wonder.
    /// </summary>
    internal Vector3? RescueLandmarkPoint(int landmark)
    {
        if (landmark < 0 || landmark >= Landmarks.Count)
            return null;
        var wonder = Landmarks[landmark];
        var towards = (wonder.Center - wonder.Road) with { Y = 0 };
        if (towards.LengthSquared() < .01f)
            towards = wonder.Facing * -1;
        var p = wonder.Road + towards.Normalized() * RescuePlans.LandmarkVerge;
        return Ground.At(p.X, p.Z);
    }

    /// <summary>Raises the station, the hydrants by the roads, the St. Bernard beside the gate and the puppy by him.</summary>
    private void BuildRescueStation()
    {
        if (RescuePlace is not { } site)
            return;
        var station = new RescueStation(site, Ground);
        AddChild(station);
        Art.Outline(station.Solid, .025f, .3f);
        RescueStation = station;
        var scenes = new RescueScenes(site, Ground);
        AddChild(scenes);
        Art.Outline(scenes.Hydrants, .025f, .3f);
        RescueScenes = scenes;
        var dog = Character.Create(CharacterCatalog.Rescuer);
        dog.Role = new RescuerRole();
        dog.DressAsStBernard();
        dog.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road, turned a little towards the gate.
        dog.Rotation = new Vector3(0, site.Yaw + Mathf.Pi + .5f, 0);
        AddChild(dog);
        Rescuer = dog;
        station.Rescuer = dog;
        var puppy = new CollectorPet(
            WorldPetCatalog.Dalmatian,
            dog,
            () => station.Stamps,
            RescuePlans.Lessons,
            worldPets.Count
        );
        var seat = site.Local(RescuePlans.PuppySpot);
        puppy.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(puppy);
        AddWorldPet(puppy);
    }

    /// <summary>The St. Bernard is registered after the cat clockmaker, who came before him.</summary>
    private void RegisterRescuer()
    {
        if (Rescuer != null)
            Register(RescuerId, Rescuer);
    }

    /// <summary>The yard, its gate and the St. Bernard's corner, where nothing else grows or stands.</summary>
    internal bool InRescueZone(Vector3 p) =>
        RescuePlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            RescuePlans.ZoneAlongMin,
            RescuePlans.ZoneAlongMax,
            RescuePlans.ZoneAcross
        );
}
