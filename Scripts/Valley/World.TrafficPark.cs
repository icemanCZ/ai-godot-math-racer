using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The traffic park of the stork warden (<c>docs/TRAFFIC_PARK_PLAN.md</c>): a fenced little town of streets beside a road
/// of the land beyond the old valley, as near to the old valley as one fits, where a child learns the rules of the road.
/// Its place is chosen after the ship's, from the roads and the ground alone and without random numbers, so nothing that
/// was there moves: the plants that stand there are planned as before and only left out when their block is built
/// (<see cref="InBorderfolkZone"/>). The place is held by <c>Tests/Worlds/seed-N.trafficpark.txt</c>.
/// </summary>
public partial class World
{
    internal const int TrafficWardenId = ActorIds.TrafficWarden;

    internal static bool IsTrafficWarden(int id) => id == TrafficWardenId;

    /// <summary>Where the traffic park stands, or null in a valley without room for it beside a road.</summary>
    internal TrafficParkSite? TrafficParkPlace { get; private set; }

    /// <summary>The streets, the houses, the signs, the light and the ducks of the park.</summary>
    internal TrafficPark? TrafficPark { get; private set; }

    /// <summary>The stork warden, Čáp strážník Kamil, beside the gate.</summary>
    internal Character? TrafficWarden { get; private set; }

    /// <summary>How the park's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string TrafficParkPlanNote { get; private set; } = "";

    /// <summary>How far apart the places along the roads are that the park is tried at.</summary>
    private const float TrafficParkStep = 8;

    /// <summary>The park keeps this far from the homesteads, the lighthouse, the dragon, the balloon and the castle.</summary>
    private const float TrafficParkFromSights = 120;

    /// <summary>
    /// Chooses the park's place: of every place beside a road of the land beyond the old valley where the park fits
    /// (<see cref="TrafficParkFits"/>), the one nearest to the middle of the village, so that the youngest find it soon;
    /// if none fits, the same with looser rules for the slope of its ground.
    /// </summary>
    private void PlanTrafficPark()
    {
        var places = new List<(float Distance, int Order, TrafficParkSite Site)>();
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 10; along + 10 < length; along += TrafficParkStep)
            {
                var middle = curve.SampleBaked(along);
                var direction = (curve.SampleBaked(along + 2) - curve.SampleBaked(along - 2)) with { Y = 0 };
                if (direction.LengthSquared() < .01f)
                    continue;
                var right = Vector3.Up.Cross(direction.Normalized());
                foreach (int side in new[] { 1, -1 })
                {
                    var inward = right * side;
                    var site = new TrafficParkSite(
                        Ground.At(middle.X, middle.Z),
                        inward,
                        Mathf.Atan2(inward.X, inward.Z)
                    );
                    places.Add((FlatDistance(site.Middle, Village.Center), places.Count, site));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (float slope in new[] { 2.5f, 4f, 6f })
        {
            foreach (var (_, _, site) in places)
                if (TrafficParkFits(site, slope))
                {
                    TrafficParkPlace = site;
                    TrafficParkPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                    break;
                }
            if (TrafficParkPlace != null)
                break;
        }
        if (TrafficParkPlace == null)
            TrafficParkPlanNote = $"no place among {places.Count}";
        GD.Print($"TRAFFIC PARK place={TrafficParkPlace != null} {TrafficParkPlanNote}");
    }

    /// <summary>
    /// The whole park, its gate and the way from the road are on dry ground inside the valley and beyond the old one, off
    /// every other road, both rivers, the sand and the bridges, clear of every place planned before it, of the sheep's
    /// meadows and of the rally's arches and gates; its ground is no steeper than <paramref name="slope"/> metres from its
    /// lowest to its highest point.
    /// </summary>
    private bool TrafficParkFits(TrafficParkSite site, float slope)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = TrafficParkPlans.ZoneAlongMin; along <= TrafficParkPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -TrafficParkPlans.ZoneAcross; across <= TrafficParkPlans.ZoneAcross; across += 3.5f)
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
            if (along >= TrafficParkPlans.FenceNear - 1)
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        // Well away from the sights of the valley, so that they do not crowd together.
        foreach (var home in BorderHomes)
            if (home != null && FlatDistance(middle, home.Road) < TrafficParkFromSights)
                return false;
        if (
            LighthousePlace is { } light && FlatDistance(middle, light.Foot) < TrafficParkFromSights
            || QuarryPlace is { } quarry && FlatDistance(middle, quarry.Position) < 80
            || DragonPlace is { } dragon && FlatDistance(middle, dragon.Lair) < TrafficParkFromSights
            || SlopePlace is { } mountain && FlatDistance(middle, mountain.Position) < 80
            || BalloonPlace is { } balloon && FlatDistance(middle, balloon.Pad) < TrafficParkFromSights
            || CastlePlace is { } castle && FlatDistance(middle, castle.Center) < TrafficParkFromSights
        )
            return false;
        // The sheep graze and walk home here and there; the park keeps off their meadows and ways.
        foreach (var spot in SheepSpots)
            if (FlatDistance(middle, spot) < 60)
                return false;
        foreach (var way in SheepWays)
        foreach (var p in way)
            if (FlatDistance(middle, p) < 50)
                return false;
        // The rally's arches and gates stand over the ring road; none may stand by the gate of the park.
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

    /// <summary>Raises the park, the stork warden beside its gate and his snail, who waits by him for a full licence.</summary>
    private void BuildTrafficPark()
    {
        if (TrafficParkPlace is not { } site)
            return;
        var park = new TrafficPark(site, Ground);
        AddChild(park);
        Art.Outline(park.Solid, .025f, .3f);
        TrafficPark = park;
        var warden = Character.Create(CharacterCatalog.TrafficWarden);
        warden.Role = new TrafficWardenRole();
        warden.DressAsStork();
        warden.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road, turned a little towards the gate.
        warden.Rotation = new Vector3(0, site.Yaw + Mathf.Pi + .5f, 0);
        AddChild(warden);
        TrafficWarden = warden;
        park.Warden = warden;
        var snail = new CollectorPet(
            WorldPetCatalog.Snail,
            warden,
            () => park.Stamps,
            TrafficParkPlans.Lessons,
            worldPets.Count
        );
        var seat = site.Local(TrafficParkPlans.WardenSpot + new Vector2(-1.6f, .8f));
        snail.SetHome(Ground.At(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(snail);
        AddWorldPet(snail);
    }

    /// <summary>The warden is registered after the walrus captain, who came before him.</summary>
    private void RegisterTrafficWarden()
    {
        if (TrafficWarden != null)
            Register(TrafficWardenId, TrafficWarden);
    }

    /// <summary>The park, its gate and the way in from the road, where nothing else grows or stands.</summary>
    internal bool InTrafficParkZone(Vector3 p) =>
        TrafficParkPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            TrafficParkPlans.ZoneAlongMin,
            TrafficParkPlans.ZoneAlongMax,
            TrafficParkPlans.ZoneAcross
        );
}
