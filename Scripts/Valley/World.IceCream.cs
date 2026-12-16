using System.Collections.Generic;
using System.Globalization;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Graphics;

namespace MathRacer.Valley;

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): a kiosk with a striped awning and a giant
/// cone on its roof, an apron where the car pulls in and two benches, beside a road of the land beyond the old valley as
/// near to the sea's homestead as one fits; and the places by the roads beyond the old valley where his customers wait.
/// Both are chosen after the music glade, from the roads and the ground alone and without random numbers, so nothing that
/// was there moves: the plants that stand on the parlour's ground are planned as before and only left out when it is
/// built (<see cref="InBorderfolkZone"/>). The place and the places of the customers are held by
/// <c>Tests/Worlds/seed-N.icecream.txt</c>.
/// </summary>
public partial class World
{
    internal const int IceCreamManId = ActorIds.IceCreamMan;

    internal static bool IsIceCreamMan(int id) => id == IceCreamManId;

    /// <summary>Where the parlour lies, or null in a valley without room.</summary>
    internal IceCreamSite? IceCreamPlace { get; private set; }

    /// <summary>The places by the roads where the customers wait, in the order they were found.</summary>
    internal IceCreamSpot[] IceCreamSpots { get; private set; } = System.Array.Empty<IceCreamSpot>();

    /// <summary>The kiosk with the awning, the cone on the roof and the benches.</summary>
    internal IceCreamParlour? IceCreamParlour { get; private set; }

    /// <summary>The penguin, zmrzlinář Kornel, in front of his counter.</summary>
    internal Character? IceCreamMan { get; private set; }

    /// <summary>How the parlour's place was chosen, or why there is none, for the fingerprint.</summary>
    internal string IceCreamPlanNote { get; private set; } = "";

    /// <summary>The road side of the parlour keeps this far from the places beside the roads planned before it.</summary>
    private const float IceCreamFromNeighbours = 75;

    /// <summary>
    /// Chooses the parlour's place: of every place beside a road of the land beyond the old valley where it fits
    /// (<see cref="IceCreamFits"/>), the one nearest to the homestead by the sea (the middle of the village where there is
    /// none). The passes after the first allow steeper ground and nearer sights. Then the places of the customers.
    /// </summary>
    private void PlanIceCream()
    {
        var toward = BorderHomes[(int)Border.Sea]?.Road ?? Village.Center;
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
                    var yard = road + inward * (IceCreamPlans.ApronNear + IceCreamPlans.KioskFar) / 2;
                    places.Add((FlatDistance(yard, toward), places.Count, road, inward));
                }
            }
        }
        places.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
        foreach (
            var (slope, sights, loose) in new[]
            {
                (2f, 1f, false),
                (3.5f, 1f, false),
                (5f, 1f, false),
                (7f, .6f, false),
                (10f, .4f, false),
                (14f, .3f, true),
                (20f, .2f, true),
            }
        )
        {
            foreach (var (_, _, road, inward) in places)
            {
                var frame = new IceCreamSite(road, inward, Mathf.Atan2(inward.X, inward.Z));
                if (!IceCreamFits(frame, slope, sights, loose))
                    continue;
                IceCreamPlace = frame;
                IceCreamPlanNote = $"slope {slope.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (sights < 1)
                    IceCreamPlanNote += $" sights {sights.ToString("0.0", CultureInfo.InvariantCulture)}";
                if (loose)
                    IceCreamPlanNote += " loose";
                break;
            }
            if (IceCreamPlace != null)
                break;
        }
        if (IceCreamPlace == null)
            IceCreamPlanNote = $"no place among {places.Count}";
        else
            IceCreamSpots = PlanIceCreamSpots(IceCreamPlace);
    }

    /// <summary>
    /// The apron, the kiosk and the benches are on dry ground inside the valley and beyond the old one, off every other
    /// road, both rivers, the sand and the bridges, clear of every place planned before it and of the things those set by
    /// the roads, of the sheep's meadows and of the rally's arches and gates; its ground is no steeper than
    /// <paramref name="slope"/> metres from its lowest to its highest point. <paramref name="sights"/> scales how far it
    /// keeps from the sights of the valley; a <paramref name="loose"/> pass lets the neighbours come nearer.
    /// </summary>
    private bool IceCreamFits(IceCreamSite site, float slope, float sights, bool loose)
    {
        var middle = site.Middle;
        if (!ValleyBounds.Contains(middle.X, middle.Z, 30))
            return false;
        float neighbours = loose ? 45 : IceCreamFromNeighbours;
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
            || MusicPlace is { } music && FlatDistance(site.Road, music.Road) < neighbours
        )
            return false;
        var borders = WorldLayout.Plan.Borders;
        float low = float.MaxValue,
            high = float.MinValue;
        for (float along = IceCreamPlans.ZoneAlongMin; along <= IceCreamPlans.ZoneAlongMax; along += 2.5f)
        for (float across = -IceCreamPlans.ZoneAcross; across <= IceCreamPlans.ZoneAcross; across += 2.5f)
        {
            var p = site.Local(across, along);
            if (
                Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 8
                || !ValleyBounds.Contains(p.X, p.Z, 6)
                || along > 7 && OutlandRoutes.Distance(p) < 8
                || Routes.Distance(p) < 20
                || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 10
                || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 10
                || borders.Sand(p.X, p.Z) > .05f
                || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 2.5f
                || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 25) != null
                || InBorderfolkZone(p)
                || NearRoadsideThing(p)
            )
                return false;
            float h = Ground.Height(p.X, p.Z);
            low = Mathf.Min(low, h);
            high = Mathf.Max(high, h);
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
    /// The places of the customers: on the verges of the roads beyond the old valley, every
    /// <see cref="IceCreamPlans.SpotStep"/> metres, off the bridges, the rivers, the sand, the trees, every place planned
    /// before and the things by the roads, at most a little above or below the road, and
    /// <see cref="IceCreamPlans.SpotSpacing"/> apart (closer only if too few fit so). Each knows the border it lies towards.
    /// </summary>
    private IceCreamSpot[] PlanIceCreamSpots(IceCreamSite parlour)
    {
        var trees = new Dictionary<Vector2I, List<Vector3>>();
        foreach (var tree in Plants.OutlandTreePositions)
        {
            var key = new Vector2I(Mathf.FloorToInt(tree.X / 8), Mathf.FloorToInt(tree.Z / 8));
            if (!trees.TryGetValue(key, out var cell))
                trees[key] = cell = new List<Vector3>();
            cell.Add(tree);
        }
        bool NearTree(Vector3 p)
        {
            var key = new Vector2I(Mathf.FloorToInt(p.X / 8), Mathf.FloorToInt(p.Z / 8));
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                if (trees.TryGetValue(key + new Vector2I(x, z), out var cell))
                    foreach (var tree in cell)
                        if (FlatDistance(p, tree) < 3.5f)
                            return true;
            return false;
        }
        var candidates = new List<(Vector3 At, Vector3 Face)>();
        var borders = WorldLayout.Plan.Borders;
        foreach (var route in OutlandRoutePoints)
        {
            if (route.Length < 2)
                continue;
            using var curve = WorldPlan.CreateCurve(route);
            float length = curve.GetBakedLength();
            for (float along = 6; along + 6 < length; along += IceCreamPlans.SpotStep / 4)
            {
                var onCurve = curve.SampleBaked(along);
                var road = Ground.At(onCurve.X, onCurve.Z);
                var direction = (curve.SampleBaked(along + 3) - curve.SampleBaked(along - 3)) with { Y = 0 };
                if (direction.LengthSquared() < .01f)
                    continue;
                var right = Vector3.Up.Cross(direction.Normalized());
                foreach (int side in new[] { 1, -1 })
                {
                    var p = road + right * side * IceCreamPlans.SpotVerge;
                    if (
                        Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) < WorldTuning.CoreRadius + 12
                        || !ValleyBounds.Contains(p.X, p.Z, 8)
                        || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 4
                        || borders.BorderRiverDistance(p.X, p.Z) < ValleyBorders.BorderRiverHalfWidth + 4
                        || borders.Sand(p.X, p.Z) > .05f
                        || Ground.Height(p.X, p.Z) < ValleyBorders.SeaLevel + 1.5f
                        || Mathf.Abs(Ground.Height(p.X, p.Z) - road.Y) > 2.5f
                        || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 15) != null
                        || Routes.Distance(p) < 10
                        || OutlandRoutes.Distance(p) < IceCreamPlans.SpotVerge - 1.5f
                        || InBorderfolkZone(p)
                        || NearRoadsideThing(p)
                        || NearLitter(p)
                        || NearStoppedClock(p)
                        || FlatDistance(p, parlour.Middle) < 60
                        || NearTree(p)
                    )
                        continue;
                    candidates.Add((Ground.At(p.X, p.Z), -right * side));
                }
            }
        }
        var picked = new List<(Vector3 At, Vector3 Face)>();
        foreach (float spacing in new[] { IceCreamPlans.SpotSpacing, 45f, 30f })
        {
            picked.Clear();
            foreach (var candidate in candidates)
            {
                bool apart = true;
                foreach (var other in picked)
                    if (FlatDistance(candidate.At, other.At) < spacing)
                    {
                        apart = false;
                        break;
                    }
                if (apart)
                    picked.Add(candidate);
            }
            if (picked.Count >= IceCreamPlans.MinSpots)
                break;
        }
        var spots = new IceCreamSpot[picked.Count];
        for (int i = 0; i < spots.Length; i++)
            spots[i] = new IceCreamSpot(picked[i].At, picked[i].Face, SideOf(picked[i].At));
        return spots;
    }

    /// <summary>The border a point lies towards: the one whose homestead is nearest in direction from the village.</summary>
    internal Border SideOf(Vector3 p)
    {
        var from = (p - Village.Center) with { Y = 0 };
        var best = Border.Sea;
        float bestDot = float.MinValue;
        for (int i = 0; i < BorderHomes.Length; i++)
        {
            if (BorderHomes[i] is not { } home)
                continue;
            var to = (home.Road - Village.Center) with { Y = 0 };
            if (to.LengthSquared() < .01f || from.LengthSquared() < .01f)
                continue;
            float dot = from.Normalized().Dot(to.Normalized());
            if (dot > bestDot)
            {
                bestDot = dot;
                best = (Border)i;
            }
        }
        return best;
    }

    /// <summary>Raises the parlour, Kornel in front of his counter and the penguin chick Kopeček by him.</summary>
    private void BuildIceCream()
    {
        if (IceCreamPlace is not { } site)
            return;
        var parlour = new IceCreamParlour(site, Ground);
        AddChild(parlour);
        Art.Outline(parlour.Solid, .025f, .3f);
        IceCreamParlour = parlour;
        var penguin = Character.Create(CharacterCatalog.IceCreamMan);
        penguin.Role = new IceCreamRole();
        penguin.DressAsPenguin();
        penguin.Position = Ground.At(site.Talk.X, site.Talk.Z);
        // He faces the road and the car that pulls in.
        penguin.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
        AddChild(penguin);
        IceCreamMan = penguin;
        var chick = new CollectorPet(
            WorldPetCatalog.PenguinChick,
            penguin,
            () => parlour.Stamps,
            IceCreamPlans.Stamps,
            worldPets.Count
        );
        var seat = site.Local(IceCreamPlans.ChickSpot);
        chick.SetHome(StandAt(seat.X, seat.Z), site.Yaw + Mathf.Pi);
        AddChild(chick);
        AddWorldPet(chick);
    }

    /// <summary>The penguin is registered after the blackbird, who came before him.</summary>
    private void RegisterIceCreamMan()
    {
        if (IceCreamMan != null)
            Register(IceCreamManId, IceCreamMan);
        // Only now does every character stand where it waits: the places of the customers keep off them.
        var clear = new List<IceCreamSpot>();
        foreach (var spot in IceCreamSpots)
        {
            bool alone = true;
            foreach (var actor in InteractionActors)
                if (FlatDistance(actor.Position, spot.At) <= IceCreamPlans.SpotFromCharacters)
                {
                    alone = false;
                    break;
                }
            if (alone)
                clear.Add(spot);
        }
        IceCreamSpots = clear.ToArray();
    }

    /// <summary>The parlour and its apron, where nothing else grows or stands.</summary>
    internal bool InIceCreamZone(Vector3 p) =>
        IceCreamPlace is { } site
        && InSiteRectangle(
            p,
            site.Road,
            site.Inward,
            IceCreamPlans.ZoneAlongMin,
            IceCreamPlans.ZoneAlongMax,
            IceCreamPlans.ZoneAcross
        );
}
