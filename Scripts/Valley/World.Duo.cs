using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>): a meadow behind a fence of twigs with the anthill, two grids of
/// numbered leaves, a board and a pile of logs beside a road of the land beyond the old valley, as near to the old valley
/// as one fits, and the ants' store further along the same road. Its place is chosen after the shape yard's, from the
/// roads and the ground alone, so nothing that was there moves: the plants that stand on the meadow are planned as
/// before and only left out when it is built (<see cref="InBorderfolkZone"/>). The place is held by
/// <c>Tests/Worlds/seed-N.duo.txt</c>.
/// </summary>
public partial class World
{
    internal const int AntsId = ActorIds.Ants;

    internal static bool IsAnts(int id) => id == AntsId;

    /// <summary>Where the meadow stands, or null in a valley without room.</summary>
    internal DuoSite? DuoPlace { get; private set; }

    /// <summary>The meadow with all it holds, and the store.</summary>
    internal DuoMeadow? DuoMeadow { get; private set; }

    /// <summary>The ant carriers, Mravenci nosiči Tik a Tak, before the anthill.</summary>
    internal Character? Ants { get; private set; }

    /// <summary>How the meadow's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string DuoPlanNote { get; private set; } = "";

    /// <summary>How the store's place was chosen, for the fingerprint.</summary>
    internal string DuoStoreNote { get; private set; } = "";

    /// <summary>The gate keeps this far from the gates of the places beside the roads planned before it.</summary>
    private const float DuoFromNeighbours = 75;

    /// <summary>
    /// Chooses the meadow's place: of every place beside a road of the land beyond the old valley where the meadow fits
    /// (<see cref="DuoMeadowFits"/>), the one nearest to the middle of the village. The passes after the first allow
    /// steeper ground; the last ones, which run only when no place fitted before, also let it come nearer to the sights
    /// of the valley. Then the store is found along the same road.
    /// </summary>
    private void PlanDuoMeadow()
    {
        var places = new List<(float Distance, int Order, Vector3 Road, Vector3 Inward, int Route, float Along)>();
        var routes = OutlandRoutePoints;
        for (int r = 0; r < routes.Length; r++)
        {
            var route = routes[r];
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
                    var meadow = road + inward * (DuoPlans.FenceNear + DuoPlans.FenceFar) / 2;
                    places.Add((FlatDistance(meadow, Village.Center), places.Count, road, inward, r, along));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f), (15f, .3f) })
        {
            foreach (var (_, _, road, inward, route, along) in places)
            {
                var frame = new DuoSite(road, inward, Mathf.Atan2(inward.X, inward.Z), road);
                if (!DuoMeadowFits(frame, slope, sights))
                    continue;
                DuoPlace = frame with { Store = DuoStore(frame, routes[route], along) };
                DuoPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    DuoPlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (DuoPlace != null)
                break;
        }
        if (DuoPlace == null)
            DuoPlanNote = $"no place among {places.Count}";
        GD.Print($"DUO MEADOW place={DuoPlace != null} {DuoPlanNote} store {DuoStoreNote}");
    }

    /// <summary>
    /// The ants' store: beside the same road on the meadow's side, at the first of <see cref="DuoPlans.StoreDistances"/>
    /// along the road either way where it stands on dry ground off the roads, the rivers and every place planned before.
    /// When none fits, looser passes try every 10 m from 60 to 300 m and farther from the road, so the valleys that had a
    /// store keep it where it was; a valley without any such place has it in the far corner of the meadow.
    /// </summary>
    private Vector3 DuoStore(DuoSite site, Vector3[] route, float along)
    {
        using var curve = WorldPlan.CreateCurve(route);
        float length = curve.GetBakedLength();
        var borders = WorldLayout.Plan.Borders;
        var looser = Enumerable.Range(6, 25).Select(step => step * 10f).ToArray();
        foreach (
            var (distances, off, gap) in new[]
            {
                (DuoPlans.StoreDistances, 9f, 12f),
                (looser, 9f, 8f),
                (looser, 15f, 8f),
            }
        )
        foreach (float distance in distances)
        foreach (int way in new[] { 1, -1 })
        {
            float at = along + way * distance;
            if (at < 4 || at > length - 4)
                continue;
            var middle = curve.SampleBaked(at);
            var direction = (curve.SampleBaked(at + 2) - curve.SampleBaked(at - 2)) with { Y = 0 };
            if (direction.LengthSquared() < .01f)
                continue;
            var side = Vector3.Up.Cross(direction.Normalized());
            if (side.Dot(site.Inward) < 0)
                side = -side;
            var p = Ground.At(middle.X + side.X * off, middle.Z + side.Z * off);
            bool fits = true;
            for (int i = 0; i < 8 && fits; i++)
            {
                float angle = i * Mathf.Tau / 8;
                var q = p + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (i == 0 ? 0 : 4.5f);
                fits =
                    ValleyBounds.Contains(q.X, q.Z, 8)
                    && Mathf.Max(Mathf.Abs(q.X), Mathf.Abs(q.Z)) >= WorldTuning.CoreRadius + 8
                    && Routes.Distance(q) >= gap
                    && OutlandRoutes.Distance(q) >= 4
                    && River.Distance(q.X, q.Z) >= River.HalfWidth(q.Z) + 8
                    && borders.BorderRiverDistance(q.X, q.Z) >= ValleyBorders.BorderRiverHalfWidth + 8
                    && borders.Sand(q.X, q.Z) <= .05f
                    && Ground.Height(q.X, q.Z) >= ValleyBorders.SeaLevel + 3
                    && WorldLayout.Plan.Outland.BridgeAt(q.X, q.Z, 20) == null
                    && !InBorderfolkZone(q)
                    && !NearRoadsideThing(q)
                    && !DuoPlans.InMeadow(site.ToLocal(q), 6);
            }
            if (!fits)
                continue;
            DuoStoreNote =
                $"road {(way * distance).ToString("0", CultureInfo.InvariantCulture)}"
                + (off > 9 || gap < 12 ? $" off {off.ToString("0", CultureInfo.InvariantCulture)} loose" : "");
            return p;
        }
        DuoStoreNote = "in meadow";
        var corner = site.Local(DuoPlans.FenceAcross - 5, DuoPlans.FenceFar - 5);
        return Ground.At(corner.X, corner.Z);
    }

    /// <summary>
    /// The whole meadow and its gate are on dry ground inside the valley and beyond the old one, off every other road,
    /// both rivers, the sand and the bridges, clear of every place planned before it (the shape yard too) and of the
    /// things those set by the roads, of the sheep's meadows and of the rally's arches and gates; its ground is no steeper
    /// than <paramref name="slope"/> metres from its lowest to its highest point. <paramref name="sights"/> scales how far
    /// it keeps from the sights of the valley.
    /// </summary>
    private bool DuoMeadowFits(DuoSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < DuoFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < DuoFromNeighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < DuoFromNeighbours
            || RescuePlace is { } rescue && FlatDistance(site.Road, rescue.Road) < DuoFromNeighbours
            || ShapePlace is { } shapes && FlatDistance(site.Road, shapes.Road) < DuoFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = DuoPlans.ZoneAlongMin; along <= DuoPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -DuoPlans.ZoneAcross; across <= DuoPlans.ZoneAcross; across += 3.5f)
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
            if (DuoPlans.InMeadow(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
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

    /// <summary>Raises the meadow and the store, the ants before the anthill and the little ant Drobek by them.</summary>
    private void BuildDuoMeadow()
    {
        if (DuoPlace is not { } site)
            return;
        var meadow = new DuoMeadow(site, Ground);
        AddChild(meadow);
        Art.Outline(meadow.Solid, .025f, .3f);
        meadow.OutlineStore();
        DuoMeadow = meadow;
        var ants = Character.Create(CharacterCatalog.Ants);
        ants.Role = new DuoRole();
        ants.DressAsAnts();
        // No talk hint in the game for one: the ants answer only two cars (DuoRole.ShowHint).
        ants.SetRewardAvailable(false);
        ants.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // They face the gate over the leaves.
        ants.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(ants);
        Ants = ants;
        var pet = new CollectorPet(WorldPetCatalog.Ant, ants, () => meadow.Stamps, DuoPlans.Lessons, worldPets.Count);
        var seat = site.Local(DuoPlans.PetSpot);
        pet.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(pet);
        AddWorldPet(pet);
    }

    /// <summary>The ants are registered after the giraffe, who came before them.</summary>
    private void RegisterAnts()
    {
        if (Ants != null)
            Register(AntsId, Ants);
    }

    /// <summary>The meadow, its gate and the store, where nothing else grows or stands.</summary>
    internal bool InDuoZone(Vector3 p) =>
        DuoPlace is { } site
        && (
            InSiteRectangle(
                p,
                site.Road,
                site.Inward,
                DuoPlans.ZoneAlongMin,
                DuoPlans.ZoneAlongMax,
                DuoPlans.ZoneAcross
            )
            || FlatDistance(p, site.Store) < 9
        );
}
