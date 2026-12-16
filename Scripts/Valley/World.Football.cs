using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): a pitch behind low boards with two goals, the referee and
/// a scoreboard beside a road of the land beyond the old valley, as near to the old valley as one fits. Its place is
/// chosen after the ants' meadow, from the roads and the ground alone, so nothing that was there moves: the plants that
/// stand on the pitch are planned as before and only left out when it is built (<see cref="InBorderfolkZone"/>). The
/// place is held by <c>Tests/Worlds/seed-N.football.txt</c>.
/// </summary>
public partial class World
{
    internal const int RefereeId = ActorIds.Referee;

    internal static bool IsReferee(int id) => id == RefereeId;

    /// <summary>Where the pitch lies, or null in a valley without room.</summary>
    internal FootballSite? FootballPlace { get; private set; }

    /// <summary>The pitch with its goals, boards, scoreboard and ball.</summary>
    internal FootballPitch? FootballPitch { get; private set; }

    /// <summary>The rooster referee, Kohout rozhodčí Kryštof, by the board on the road side.</summary>
    internal Character? Referee { get; private set; }

    /// <summary>How the pitch's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string FootballPlanNote { get; private set; } = "";

    /// <summary>The road side of the pitch keeps this far from the gates of the places beside the roads planned before it.</summary>
    private const float FootballFromNeighbours = 75;

    /// <summary>
    /// Chooses the pitch's place: of every place beside a road of the land beyond the old valley where the pitch fits
    /// (<see cref="FootballPitchFits"/>), the one nearest to the middle of the village. The passes after the first allow
    /// steeper ground; the last ones, which run only when no place fitted before, also let it come nearer to the sights
    /// of the valley.
    /// </summary>
    private void PlanFootballPitch()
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
                    var pitch = road + inward * FootballPlans.Mid;
                    places.Add((FlatDistance(pitch, Village.Center), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (var (slope, sights) in new[] { (2.5f, 1f), (4f, 1f), (6f, 1f), (8f, .6f), (11f, .4f), (15f, .3f) })
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new FootballSite(road, inward, Mathf.Atan2(inward.X, inward.Z));
                if (!FootballPitchFits(frame, slope, sights))
                    continue;
                FootballPlace = frame;
                FootballPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    FootballPlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                break;
            }
            if (FootballPlace != null)
                break;
        }
        if (FootballPlace == null)
            FootballPlanNote = $"no place among {places.Count}";
        GD.Print($"FOOTBALL PITCH place={FootballPlace != null} {FootballPlanNote}");
    }

    /// <summary>
    /// The whole pitch with its goals and its road side are on dry ground inside the valley and beyond the old one, off
    /// every other road, both rivers, the sand and the bridges, clear of every place planned before it (the ants' meadow
    /// and their store too) and of the things those set by the roads, of the sheep's meadows and of the rally's arches and
    /// gates; its ground is no steeper than <paramref name="slope"/> metres from its lowest to its highest point.
    /// <paramref name="sights"/> scales how far it keeps from the sights of the valley.
    /// </summary>
    private bool FootballPitchFits(FootballSite site, float slope, float sights)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 40))
            return false;
        if (
            TrafficParkPlace is { } park && FlatDistance(site.Road, park.Road) < FootballFromNeighbours
            || RecyclingPlace is { } yard && FlatDistance(site.Road, yard.Road) < FootballFromNeighbours
            || ClockPlace is { } clock && FlatDistance(site.Road, clock.Road) < FootballFromNeighbours
            || RescuePlace is { } rescue && FlatDistance(site.Road, rescue.Road) < FootballFromNeighbours
            || ShapePlace is { } shapes && FlatDistance(site.Road, shapes.Road) < FootballFromNeighbours
            || DuoPlace is { } duo && FlatDistance(site.Road, duo.Road) < FootballFromNeighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = FootballPlans.ZoneAlongMin; along <= FootballPlans.ZoneAlongMax; along += 3.5f)
        for (float across = -FootballPlans.ZoneAcross; across <= FootballPlans.ZoneAcross; across += 3.5f)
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
            if (FootballPlans.OnPitch(new Vector2(across, along), 1))
            {
                float h = Ground.Height(p.X, p.Z);
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
        }
        if (high - low > slope)
            return false;
        // The cars drive up the apron to the level deck of the pitch, which must not rise too steeply from the road side.
        float level = LevelDeck.LevelOver(
            (x, z) => Ground.Height(site.Local(x, z).X, site.Local(x, z).Z),
            FootballPlans.Deck
        );
        for (float x = FootballPlans.EntryInner; x <= FootballPlans.EntryOuter; x += 1)
            foreach (int side in new[] { -1, 1 })
            {
                var p = site.Local(side * x, FootballPlans.ApronStart);
                if (level - Ground.Height(p.X, p.Z) > FootballPlans.MaxRise)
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

    /// <summary>Raises the pitch, the rooster referee by its board and the chick Míček by him.</summary>
    private void BuildFootballPitch()
    {
        if (FootballPlace is not { } site)
            return;
        var pitch = new FootballPitch(site, Ground);
        AddChild(pitch);
        Art.Outline(pitch.Solid, .025f, .3f);
        FootballPitch = pitch;
        var referee = Character.Create(CharacterCatalog.Referee);
        referee.Role = new FootballRole();
        referee.DressAsRooster();
        // No talk hint in the game for one: the referee answers only two cars (FootballRole.ShowHint).
        referee.SetRewardAvailable(false);
        referee.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road.
        referee.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(referee);
        Referee = referee;
        var pet = new CollectorPet(WorldPetCatalog.Chick, referee, () => pitch.Matches, 1, worldPets.Count);
        var seat = site.Local(FootballPlans.ChickSpot);
        pet.SetHome(StandAt(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(pet);
        AddWorldPet(pet);
    }

    /// <summary>The referee is registered after the ants, who came before him.</summary>
    private void RegisterReferee()
    {
        if (Referee != null)
            Register(RefereeId, Referee);
    }

    /// <summary>
    /// The top of the level deck of the football pitch or the garden maze, or of the tone stairs of the music glade, at a
    /// point of the world, or null off them; the cars drive on it.
    /// </summary>
    internal float? DeckTop(float x, float z) =>
        FootballPitch?.DeckTop(x, z) ?? MazeGarden?.DeckTop(x, z) ?? MusicGlade?.DeckTop(x, z);

    /// <summary>The pitch, its nets and its road side, where nothing else grows or stands.</summary>
    internal bool InFootballZone(Vector3 p) =>
        FootballPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            FootballPlans.ZoneAlongMin,
            FootballPlans.ZoneAlongMax,
            FootballPlans.ZoneAcross
        );
}
