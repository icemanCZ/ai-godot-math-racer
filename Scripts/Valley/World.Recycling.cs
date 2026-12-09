using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The collection yard of the raccoon dustman (<c>docs/RECYCLING_PLAN.md</c>): a fenced yard with seven containers beside
/// a road of the land beyond the old valley, as near to the old valley as one fits, and fourteen piles of waste on the
/// verges of the roads round it. Its place is chosen after the traffic park's, from the roads and the ground alone; the
/// order of its containers and its piles are picked with random numbers of their own (<see cref="RecyclingSeed"/>), so
/// nothing that was there moves: the plants that stand in the yard are planned as before and only left out when it is
/// built (<see cref="InBorderfolkZone"/>), and the piles lie on the verges, where they take nothing away. The place, the
/// containers and the piles are held by <c>Tests/Worlds/seed-N.recycling.txt</c>.
/// </summary>
public partial class World
{
    internal const int RecyclerId = ActorIds.Recycler;

    internal static bool IsRecycler(int id) => id == RecyclerId;

    /// <summary>Where the yard stands and where its piles lie, or null in a valley without room for it beside a road.</summary>
    internal RecyclingSite? RecyclingPlace { get; private set; }

    /// <summary>The fence, the containers, the pads and what is made of the waste.</summary>
    internal RecyclingYard? RecyclingYard { get; private set; }

    /// <summary>The piles of waste on the verges and the flowers where they were.</summary>
    internal LitterPiles? LitterPiles { get; private set; }

    /// <summary>The raccoon dustman, Mýval popelář Metoděj, beside the gate.</summary>
    internal Character? Recycler { get; private set; }

    /// <summary>How the yard's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string RecyclingPlanNote { get; private set; } = "";

    private const int RecyclingSeed = 6173;

    /// <summary>How far apart the places along the roads are that the yard is tried at.</summary>
    private const float RecyclingStep = 8;

    /// <summary>How far apart the places along the roads are that a pile is tried at.</summary>
    private const float PileStep = 12;

    /// <summary>The yard keeps this far from the homesteads, the lighthouse, the dragon, the balloon and the castle.</summary>
    private const float RecyclingFromSights = 100;

    /// <summary>The gate of the yard keeps this far from the gate of the traffic park, so that the two are not taken for one.</summary>
    private const float RecyclingFromTrafficPark = 70;

    /// <summary>
    /// Chooses the yard's place: of every place beside a road of the land beyond the old valley where the yard fits
    /// (<see cref="RecyclingYardFits"/>) and its fourteen piles find room on the verges round it
    /// (<see cref="PlanLitter"/>), the one nearest to the middle of the village, so that the youngest find it soon; if
    /// none fits, the same with looser rules for the slope of its ground.
    /// </summary>
    private void PlanRecyclingYard()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += RecyclingStep)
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
                    var yardMiddle = road + inward * (RecyclingPlans.FenceNear + RecyclingPlans.FenceFar) / 2;
                    places.Add((FlatDistance(yardMiddle, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        var slots = RecyclingPlans.SlotsOf(Settings.Seed + RecyclingSeed);
        foreach (float slope in new[] { 2.5f, 4f, 6f })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new RecyclingSite(road, inward, Mathf.Atan2(inward.X, inward.Z), slots, new Vector3[0]);
                if (!RecyclingYardFits(frame, slope) || PlanLitter(frame) is not { } piles)
                    continue;
                RecyclingPlace = frame with { Piles = piles };
                RecyclingPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (RecyclingPlace != null)
                break;
        }
        if (RecyclingPlace == null)
            RecyclingPlanNote = $"no place among {places.Count}";
        GD.Print($"RECYCLING YARD place={RecyclingPlace != null} {RecyclingPlanNote}");
    }

    /// <summary>
    /// The whole yard, its gate and the way from the road are on dry ground inside the valley and beyond the old one, off
    /// every other road, both rivers, the sand and the bridges, clear of every place planned before it (the traffic park
    /// too), of the sheep's meadows and of the rally's arches and gates; its ground is no steeper than
    /// <paramref name="slope"/> metres from its lowest to its highest point.
    /// </summary>
    private bool RecyclingYardFits(RecyclingSite site, float slope)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < RecyclingFromTrafficPark)
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = RecyclingPlans.ZoneAlongMin; along <= RecyclingPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -RecyclingPlans.ZoneAcross; across <= RecyclingPlans.ZoneAcross; across += 3.5f)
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
            if (along >= RecyclingPlans.FenceNear - 1)
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        foreach (var home in BorderHomes)
            if (home != null && FlatDistance(middle, home.Road) < RecyclingFromSights)
                return false;
        if (
            LighthousePlace is { } light && FlatDistance(middle, light.Foot) < RecyclingFromSights
            || QuarryPlace is { } quarry && FlatDistance(middle, quarry.Position) < 80
            || DragonPlace is { } dragon && FlatDistance(middle, dragon.Lair) < RecyclingFromSights
            || SlopePlace is { } mountain && FlatDistance(middle, mountain.Position) < 80
            || BalloonPlace is { } balloon && FlatDistance(middle, balloon.Pad) < RecyclingFromSights
            || CastlePlace is { } castle && FlatDistance(middle, castle.Center) < RecyclingFromSights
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
    /// The fourteen piles of waste round a yard at <paramref name="site"/>: places on the verges of the roads beyond the old
    /// valley, between <see cref="RecyclingPlans.PileNearest"/> and <see cref="RecyclingPlans.PileFarthest"/> from the
    /// yard, off the bridges, the rivers, the sand, every place planned before and the yard itself, and
    /// <see cref="RecyclingPlans.PileSpacing"/> apart (closer only if the roads round the yard are few). They are picked in
    /// an order of their own random numbers; the eight nearest to the yard are of the first row's kinds, so that the
    /// first trips are short. Null when fewer than fourteen places are found.
    /// </summary>
    private Vector3[]? PlanLitter(RecyclingSite site)
    {
        var borders = WorldLayout.Plan.Borders;
        var candidates = new List<Vector3>();
        var middle = site.Middle;
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 6; along + 6 < length; along += PileStep)
            {
                var road = curve.SampleBaked(along);
                float distance = FlatDistance(road, middle);
                if (distance < RecyclingPlans.PileNearest || distance > RecyclingPlans.PileFarthest)
                    continue;
                var direction = (curve.SampleBaked(along + 3) - curve.SampleBaked(along - 3)) with { Y = 0 };
                if (direction.LengthSquared() < .01f)
                    continue;
                var right = Vector3.Up.Cross(direction.Normalized());
                foreach (int side in new[] { 1, -1 })
                {
                    var p = road + right * side * RecyclingPlans.PileVerge;
                    if (
                        Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 12
                        || !ValleyBounds.Contains(p.X, p.Z, 8)
                        || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 4
                        || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 4
                        || borders.Sand(p.X, p.Z) > .05f
                        || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 1.5f
                        || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 15) != null
                        || Routes.Distance(p) < 10
                        || InBorderfolkZone(p)
                        || InSiteRectangle(
                            p,
                            site.Road,
                            site.Inward,
                            -8,
                            RecyclingPlans.ZoneAlongMax + 4,
                            RecyclingPlans.ZoneAcross + 4
                        )
                    )
                        continue;
                    candidates.Add(Ground.At(p.X, p.Z));
                }
            }
        }
        var rng = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + RecyclingSeed) * 7919UL };
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.RandiRange(0, i);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }
        foreach (float spacing in new[] { RecyclingPlans.PileSpacing, 35f, 25f })
        {
            var picked = new List<Vector3>();
            foreach (var p in candidates)
            {
                bool apart = true;
                foreach (var q in picked)
                    if (FlatDistance(p, q) < spacing)
                    {
                        apart = false;
                        break;
                    }
                if (!apart)
                    continue;
                picked.Add(p);
                if (picked.Count == RecyclingPlans.Piles)
                    break;
            }
            if (picked.Count < RecyclingPlans.Piles)
                continue;
            // The nearest eight are the first row's, so the first trips are short; ties keep the picked order.
            var order = new List<int>();
            for (int i = 0; i < picked.Count; i++)
                order.Add(i);
            order.Sort(
                (a, b) =>
                {
                    int by = FlatDistance(picked[a], middle).CompareTo(FlatDistance(picked[b], middle));
                    return by != 0 ? by : a.CompareTo(b);
                }
            );
            var piles = new Vector3[RecyclingPlans.Piles];
            for (int i = 0; i < piles.Length; i++)
                piles[i] = picked[order[i]];
            return piles;
        }
        return null;
    }

    /// <summary>Raises the yard, the piles by the roads, the raccoon beside the gate and his cub, who waits by him.</summary>
    private void BuildRecyclingYard()
    {
        if (RecyclingPlace is not { } site)
            return;
        var yard = new RecyclingYard(site, Ground);
        AddChild(yard);
        Art.Outline(yard.Solid, .025f, .3f);
        RecyclingYard = yard;
        var piles = new LitterPiles(site, Ground);
        AddChild(piles);
        LitterPiles = piles;
        var raccoon = Character.Create(CharacterCatalog.Recycler);
        raccoon.Role = new RecyclerRole();
        raccoon.DressAsRaccoon();
        raccoon.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road, turned a little towards the gate.
        raccoon.Rotation = new Vector3(0, site.Yaw + Mathf.Pi - .5f, 0);
        AddChild(raccoon);
        Recycler = raccoon;
        yard.Recycler = raccoon;
        var cub = new CollectorPet(
            WorldPetCatalog.Raccoon,
            raccoon,
            () => yard.Stamps,
            RecyclingPlans.Piles + 1,
            worldPets.Count
        );
        var seat = site.Local(RecyclingPlans.RecyclerSpot + new Vector2(1.6f, .8f));
        cub.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(cub);
        AddWorldPet(cub);
    }

    /// <summary>The raccoon is registered after the stork warden, who came before him.</summary>
    private void RegisterRecycler()
    {
        if (Recycler != null)
            Register(RecyclerId, Recycler);
    }

    /// <summary>The yard, its gate and the way in from the road, where nothing else grows or stands.</summary>
    internal bool InRecyclingZone(Vector3 p) =>
        RecyclingPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            RecyclingPlans.ZoneAlongMin,
            RecyclingPlans.ZoneAlongMax,
            RecyclingPlans.ZoneAcross
        );
}
