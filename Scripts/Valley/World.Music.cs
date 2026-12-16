using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The music glade of the blackbird bandmaster Bedřich (<c>docs/MUSIC_PLAN.md</c>): a fenced glade with the tone stairs
/// in the middle (a ramp of eight coloured bars of a xylophone, from the deep c at its foot to the high c at its top),
/// the singing road round them, the stage of the band, the shed of the instruments, the woodpecker's stump with the cards
/// of rhythm, the nest, the big drum and six bushes, beside a road of the land beyond the old valley, as near to the old
/// valley as one fits. Its place is chosen after the wheel of the year, from the roads and the ground alone, so nothing
/// that was there moves: the plants that stand in the glade are planned as before and only left out when it is built
/// (<see cref="InBorderfolkZone"/>). The place is held by <c>Tests/Worlds/seed-N.music.txt</c>.
/// </summary>
public partial class World
{
    internal const int BandmasterId = ActorIds.Bandmaster;

    internal static bool IsBandmaster(int id) => id == BandmasterId;

    /// <summary>Where the glade lies, or null in a valley without room.</summary>
    internal MusicSite? MusicPlace { get; private set; }

    /// <summary>The music glade with all it holds.</summary>
    internal MusicGlade? MusicGlade { get; private set; }

    /// <summary>The blackbird, kapelník Bedřich, by the gate.</summary>
    internal Character? Bandmaster { get; private set; }

    /// <summary>How the glade's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string MusicPlanNote { get; private set; } = "";

    /// <summary>The road side of the glade keeps this far from the places beside the roads planned before it.</summary>
    private const float MusicFromNeighbours = 75;

    /// <summary>
    /// Chooses the glade's place: of every place beside a road of the land beyond the old valley where the glade fits
    /// (<see cref="MusicFits"/>), the one nearest to the middle of the village. The passes after the first allow steeper
    /// ground; the last ones, which run only when no place fitted before, also let it come nearer to the sights of the
    /// valley.
    /// </summary>
    private void PlanMusic()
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
                    var yard = road + inward * (MusicPlans.FenceNear + MusicPlans.FenceFar) / 2;
                    places.Add((FlatDistance(yard, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (
            var (slope, sights, loose) in new[]
            {
                (2.5f, 1f, false),
                (4f, 1f, false),
                (6f, 1f, false),
                (8f, .6f, false),
                (11f, .4f, false),
                (15f, .3f, false),
                (20f, .2f, true),
            }
        )
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new MusicSite(road, inward, Mathf.Atan2(inward.X, inward.Z));
                if (!MusicFits(frame, slope, sights, loose))
                    continue;
                MusicPlace = frame;
                MusicPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    MusicPlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (loose)
                    MusicPlanNote += " loose";
                break;
            }
            if (MusicPlace != null)
                break;
        }
        if (MusicPlace == null)
            MusicPlanNote = $"no place among {places.Count}";
        GD.Print($"MUSIC place={MusicPlace != null} {MusicPlanNote}");
    }

    /// <summary>
    /// The whole glade and its gate are on dry ground inside the valley and beyond the old one, off every other road, both
    /// rivers, the sand and the bridges, clear of every place planned before it (the wheel of the year too) and of the things
    /// those set by the roads, of the sheep's meadows and of the rally's arches and gates; its ground is no steeper than
    /// <paramref name="slope"/> metres from its lowest to its highest point. <paramref name="sights"/> scales how far it
    /// keeps from the sights of the valley; a <paramref name="loose"/> pass, the last, lets the neighbours come nearer.
    /// </summary>
    private bool MusicFits(MusicSite site, float slope, float sights, bool loose)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        float neighbours = loose ? 45 : MusicFromNeighbours;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < neighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < neighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < neighbours
            || RescuePlace is { } rescue && FlatDistance(site.Road, rescue.Road) < neighbours
            || ShapePlace is { } shapes && FlatDistance(site.Road, shapes.Road) < neighbours
            || DuoPlace is { } duo && FlatDistance(site.Road, duo.Road) < neighbours
            || FootballPlace is { } pitch && FlatDistance(site.Road, pitch.Road) < neighbours
            || MazePlace is { } maze && FlatDistance(site.Road, maze.Road) < neighbours
            || MarketPlace is { } market && FlatDistance(site.Road, market.Road) < neighbours
            || DancePlace is { } dance && FlatDistance(site.Road, dance.Road) < neighbours
            || SeasonsPlace is { } seasons && FlatDistance(site.Road, seasons.Road) < neighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = MusicPlans.ZoneAlongMin; along <= MusicPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -MusicPlans.ZoneAcross; across <= MusicPlans.ZoneAcross; across += 3.5f)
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
            if (MusicPlans.InYard(new Vector2(across, along), 1))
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

    /// <summary>
    /// Raises the glade, Bedřich right of the gate by his music stand and the woodpecker chick Ťukálek by him, who
    /// comes along with the car once the whole card of the music is stamped.
    /// </summary>
    private void BuildMusic()
    {
        if (MusicPlace is not { } site)
            return;
        var glade = new MusicGlade(site, Ground);
        AddChild(glade);
        Art.Outline(glade.Solid, .025f, .3f);
        MusicGlade = glade;
        var blackbird = Character.Create(CharacterCatalog.Bandmaster);
        blackbird.Role = new MusicRole();
        blackbird.DressAsBlackbird();
        blackbird.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the gate and the car that comes in.
        blackbird.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(blackbird);
        Bandmaster = blackbird;
        var chick = new CollectorPet(
            WorldPetCatalog.WoodpeckerChick,
            blackbird,
            () => glade.Stamps,
            MusicPlans.Lessons,
            worldPets.Count
        );
        var seat = site.Local(MusicPlans.WoodpeckerChickSpot);
        chick.SetHome(StandAt(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(chick);
        AddWorldPet(chick);
    }

    /// <summary>The blackbird is registered after the dormouse, who came before him.</summary>
    private void RegisterBandmaster()
    {
        if (Bandmaster != null)
            Register(BandmasterId, Bandmaster);
    }

    /// <summary>The glade and its gate, where nothing else grows or stands.</summary>
    internal bool InMusicZone(Vector3 p) =>
        MusicPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            MusicPlans.ZoneAlongMin,
            MusicPlans.ZoneAlongMax,
            MusicPlans.ZoneAcross
        );
}
