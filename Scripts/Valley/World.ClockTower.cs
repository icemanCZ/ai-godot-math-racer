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
/// The clock plaza of the cat clockmaker (<c>docs/CLOCK_TOWER_PLAN.md</c>): a round plaza with a tower beside a road of
/// the land beyond the old valley, as near to the old valley as one fits, and four stopped clocks by the roads round it.
/// Its place is chosen after the collection yard's, from the roads and the ground alone; the clocks' places and their
/// hours are picked with random numbers of their own (<see cref="ClockSeed"/>), so nothing that was there moves: the
/// plants that stand on the plaza are planned as before and only left out when it is built
/// (<see cref="InBorderfolkZone"/>), and the clocks stand on the verges, where they take nothing away. The place and the
/// clocks are held by <c>Tests/Worlds/seed-N.clock.txt</c>.
/// </summary>
public partial class World
{
    internal const int ClockmakerId = ActorIds.Clockmaker;

    internal static bool IsClockmaker(int id) => id == ClockmakerId;

    /// <summary>Where the plaza stands and where its stopped clocks are, or null in a valley without room for it.</summary>
    internal ClockSite? ClockPlace { get; private set; }

    /// <summary>The plaza, its ring, the stones with the numbers, the tower with the cuckoo and the workshop.</summary>
    internal ClockTower? ClockTower { get; private set; }

    /// <summary>The four stopped clocks on their posts by the roads.</summary>
    internal StoppedClocks? StoppedClocks { get; private set; }

    /// <summary>The cat clockmaker, Kocour hodinář Tobiáš, beside the way in.</summary>
    internal Character? Clockmaker { get; private set; }

    /// <summary>How the plaza's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string ClockPlanNote { get; private set; } = "";

    private const int ClockSeed = 4271;

    /// <summary>How far apart the places along the roads are that the plaza is tried at.</summary>
    private const float ClockStep = 8;

    /// <summary>How far apart the places along the roads are that a stopped clock is tried at.</summary>
    private const float StoppedClockStep = 12;

    /// <summary>The plaza keeps this far from the homesteads, the lighthouse, the dragon, the balloon and the castle.</summary>
    private const float ClockFromSights = 100;

    /// <summary>The way in keeps this far from the gates of the traffic park and of the collection yard.</summary>
    private const float ClockFromNeighbours = 70;

    /// <summary>
    /// Chooses the plaza's place: of every place beside a road of the land beyond the old valley where the plaza fits
    /// (<see cref="ClockTowerFits"/>) and its four clocks find room on the verges round it
    /// (<see cref="PlanStoppedClocks"/>), the one nearest to the middle of the village, so that the youngest find it
    /// soon. The passes after the first allow steeper ground; the last two, which run only when no place fitted before,
    /// also let the plaza come nearer to the sights of the valley.
    /// </summary>
    private void PlanClockTower()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += ClockStep)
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
                    var plaza = road + inward * ClockPlans.Center;
                    places.Add((FlatDistance(plaza, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        var hours = ClockPlans.StoppedHours(Settings.Seed + ClockSeed);
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f) })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new ClockSite(
                    road,
                    inward,
                    Mathf.Atan2(inward.X, inward.Z),
                    new Vector3[0],
                    new Vector3[0],
                    hours
                );
                if (!ClockTowerFits(frame, slope, sights) || PlanStoppedClocks(frame) is not { } clocks)
                    continue;
                ClockPlace = frame with
                {
                    Clocks = clocks.Select(c => c.At).ToArray(),
                    Faces = clocks.Select(c => c.Face).ToArray(),
                };
                ClockPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    ClockPlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (ClockPlace != null)
                break;
        }
        if (ClockPlace == null)
            ClockPlanNote = $"no place among {places.Count}";
        GD.Print($"CLOCK TOWER place={ClockPlace != null} {ClockPlanNote}");
    }

    /// <summary>
    /// The whole plaza, its way in and the cat's corner are on dry ground inside the valley and beyond the old one, off
    /// every other road, both rivers, the sand and the bridges, clear of every place planned before it (the traffic park
    /// and the collection yard too), of the sheep's meadows and of the rally's arches and gates; its ground is no steeper
    /// than <paramref name="slope"/> metres from its lowest to its highest point. <paramref name="sights"/> scales how far
    /// it keeps from the sights of the valley.
    /// </summary>
    private bool ClockTowerFits(ClockSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < ClockFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < ClockFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = ClockPlans.ZoneAlongMin; along <= ClockPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -ClockPlans.ZoneAcross; across <= ClockPlans.ZoneAcross; across += 3.5f)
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
            if (ClockPlans.InPlaza(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        float away = ClockFromSights * sights;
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
    /// The four stopped clocks round a plaza at <paramref name="site"/>: places on the verges of the roads beyond the old
    /// valley, between <see cref="ClockPlans.ClockNearest"/> and <see cref="ClockPlans.ClockFarthest"/> from the plaza
    /// (further only if the roads round it are few), off the bridges, the rivers, the sand, every place planned before,
    /// the piles of the collection yard and the plaza itself, and <see cref="ClockPlans.ClockSpacing"/> apart (closer only
    /// if they do not fit so). They are picked in an order of their own random numbers. Null when fewer than four fit.
    /// </summary>
    private (Vector3 At, Vector3 Face)[]? PlanStoppedClocks(ClockSite site)
    {
        var borders = WorldLayout.Plan.Borders;
        var middle = site.Middle;
        foreach (var (nearest, farthest) in new[] { (ClockPlans.ClockNearest, ClockPlans.ClockFarthest), (60f, 900f) })
        {
            var candidates = new List<(Vector3 At, Vector3 Face)>();
            foreach (var route in OutlandRoutePoints)
            {
                if (route.Length < 2)
                    continue;
                using var curve = WorldPlan.CreateCurve(route);
                float length = curve.GetBakedLength();
                for (float along = 6; along + 6 < length; along += StoppedClockStep)
                {
                    var road = curve.SampleBaked(along);
                    float distance = FlatDistance(road, middle);
                    if (distance < nearest || distance > farthest)
                        continue;
                    var direction = (curve.SampleBaked(along + 3) - curve.SampleBaked(along - 3)) with { Y = 0 };
                    if (direction.LengthSquared() < .01f)
                        continue;
                    var right = Vector3.Up.Cross(direction.Normalized());
                    foreach (int side in new[] { 1, -1 })
                    {
                        var p = road + right * side * ClockPlans.ClockVerge;
                        if (
                            Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 12
                            || !ValleyBounds.Contains(p.X, p.Z, 8)
                            || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 4
                            || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 4
                            || borders.Sand(p.X, p.Z) > .05f
                            || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 1.5f
                            || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 15) != null
                            || Routes.Distance(p) < 10
                            || OutlandRoutes.Distance(p) < ClockPlans.ClockVerge - 1.5f
                            || InBorderfolkZone(p)
                            || NearLitter(p)
                            || InSiteRectangle(
                                p,
                                site.Road,
                                site.Inward,
                                -8,
                                ClockPlans.ZoneAlongMax + 4,
                                ClockPlans.ZoneAcross + 4
                            )
                        )
                            continue;
                        candidates.Add((Ground.At(p.X, p.Z), -right * side));
                    }
                }
            }
            var rng = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + ClockSeed) * 6271UL };
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.RandiRange(0, i);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }
            foreach (float spacing in new[] { ClockPlans.ClockSpacing, 50f, 35f })
            {
                var picked = new List<(Vector3 At, Vector3 Face)>();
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
                    if (picked.Count == ClockPlans.Clocks)
                        return picked.ToArray();
                }
            }
        }
        return null;
    }

    /// <summary>Whether a point is near a pile of waste of the collection yard, which lie on the verges as well.</summary>
    private bool NearLitter(Vector3 p)
    {
        if (RecyclingPlace is not { } yard)
            return false;
        foreach (var pile in yard.Piles)
            if (FlatDistance(p, pile) < 25)
                return true;
        return false;
    }

    /// <summary>Raises the plaza, the stopped clocks, the cat beside the way in and the cuckoo, who waits by him.</summary>
    private void BuildClockTower()
    {
        if (ClockPlace is not { } site)
            return;
        var tower = new ClockTower(site, Ground);
        AddChild(tower);
        Art.Outline(tower.Solid, .025f, .3f);
        ClockTower = tower;
        var clocks = new StoppedClocks(site, Ground);
        AddChild(clocks);
        Art.Outline(clocks, .025f, .3f);
        StoppedClocks = clocks;
        var cat = Character.Create(CharacterCatalog.Clockmaker);
        cat.Role = new ClockmakerRole();
        cat.DressAsCat();
        cat.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road, turned a little towards the way in.
        cat.Rotation = new Vector3(0, site.Yaw + Mathf.Pi - .5f, 0);
        AddChild(cat);
        Clockmaker = cat;
        tower.Clockmaker = cat;
        var cuckoo = new CollectorPet(
            WorldPetCatalog.Cuckoo,
            cat,
            () => tower.Stamps,
            ClockPlans.Lessons,
            worldPets.Count
        );
        var seat = site.Local(ClockPlans.CatSpot + new Vector2(-1.6f, .8f));
        cuckoo.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(cuckoo);
        AddWorldPet(cuckoo);
    }

    /// <summary>The cat is registered after the raccoon dustman, who came before him.</summary>
    private void RegisterClockmaker()
    {
        if (Clockmaker != null)
            Register(ClockmakerId, Clockmaker);
    }

    /// <summary>The plaza, its way in and the cat's corner, where nothing else grows or stands.</summary>
    internal bool InClockZone(Vector3 p) =>
        ClockPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            ClockPlans.ZoneAlongMin,
            ClockPlans.ZoneAlongMax,
            ClockPlans.ZoneAcross
        );
}
