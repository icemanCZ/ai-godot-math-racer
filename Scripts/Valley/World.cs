using System.Collections.Generic;
using Godot;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Graphics;
using MathRacer.Settlement;

namespace MathRacer.Valley;

public partial class World : Node3D
{
    public const int QuestAnimalCount = 10;

    // World actor IDs are persisted; the numbers live in ActorIds and these are aliases of them.
    internal const int FirstResidentId = ActorIds.FirstResident;
    internal const int FarmerId = ActorIds.Farmer;
    internal const int GardenerId = ActorIds.Gardener;
    internal const int GemCollectorId = ActorIds.GemCollector;
    internal const int ToymakerId = ActorIds.Toymaker;
    internal const int FirstTraderId = ActorIds.FirstTrader;
    internal const int WitchId = ActorIds.Witch;
    internal const int SorcererId = ActorIds.Sorcerer;

    // The newcomers of the building plots take the IDs after the last source worker.
    internal const int FirstPlotResidentId = ActorIds.FirstPlotResident;
    internal const int LastPlotResidentId = ActorIds.LastPlotResident;

    internal const int MayorId = ActorIds.Mayor;

    internal static bool IsMayor(int id) => id == MayorId;

    internal const int GlassmakerId = ActorIds.Glassmaker;

    internal static bool IsGlassmaker(int id) => id == GlassmakerId;

    internal const int TreasurerId = ActorIds.Treasurer;
    internal const int PostmanId = ActorIds.Postman;

    internal static bool IsPostman(int id) => id == PostmanId;

    internal const int DragonId = ActorIds.Dragon;

    internal static bool IsDragon(int id) => id == DragonId;

    /// <summary>The highest actor ID a save may name.</summary>
    internal const int LastActorId = ActorIds.Last;

    internal static bool IsTreasurer(int id) => id == TreasurerId;

    internal static bool IsPlotResident(int id) => id is >= FirstPlotResidentId and <= LastPlotResidentId;

    private readonly SortedList<int, Character> actors = new();
    public Terrain Ground { get; } = new();
    public Roads Routes { get; private set; } = new();
    public Village Village { get; private set; } = new();
    public Vegetation Plants { get; } = new();

    /// <summary>The meshes that are built after the valley, a slice at a time.</summary>
    internal DeferredBuild FarParts { get; } = new();
    internal BorderWater BorderWater { get; } = new() { Name = "BorderWater" };
    internal BorderForest BorderTrees { get; } = new() { Name = "BorderForest" };
    public Grass Grass { get; } = new();
    public Wildlife Wildlife { get; } = new();
    internal Atmosphere Atmosphere { get; } = new();
    internal Character Witch { get; private set; } = null!;
    internal Character Sorcerer { get; private set; } = null!;
    internal Node3D Tower { get; private set; } = null!;
    public Character[] Animals { get; private set; } = System.Array.Empty<Character>();
    internal IEnumerable<Character> InteractionActors => actors.Values;
    internal Vector3[] SpecialPickupSpots { get; private set; } = System.Array.Empty<Vector3>();

    public void Generate()
    {
        GenerateVillage();
        AddChild(Atmosphere);
        Atmosphere.Generate();
        var river = new River();
        AddChild(river);
        river.Generate(Ground);
        foreach (float distance in WorldTuning.BenchDistances)
        {
            var frame = Routes.SampleMain(distance);
            var benchSpot = frame.Center + frame.Forward.Cross(Vector3.Up) * WorldTuning.BenchOffset;
            Bench(Ground.At(benchSpot.X, benchSpot.Z));
        }
        foreach (float distance in WorldTuning.SignDistances)
        {
            var frame = Routes.SampleMain(distance);
            var verge = frame.Center + frame.Forward.Cross(Vector3.Up) * WorldTuning.SignOffset;
            Sign(verge.X, verge.Z, "ZA KAMARÁDY");
        }
        PlaceWitch();
        PlaceSorcerer();
        var animals = new List<Character>();
        foreach (var spec in CharacterCatalog.RoadsideFriends)
        {
            var animal = Character.Create(spec);
            AddChild(animal);
            animals.Add(animal);
        }
        Animals = animals.ToArray();
        RegisterActors();
        PlaceAnimalsBesideRoads();
        SpecialPickupSpots = CreateSpecialPickupSpots();
        PlanFord(river);
        PlanHunter();
        PlanPostOffice();
        AddChild(Plants);
        // The actors stand still while the plants are placed, so their positions are read once.
        var witch = Witch.Position;
        var tower = Tower.Position;
        var sorcerer = Sorcerer.Position;
        Plants.Generate(
            Ground,
            Routes,
            Village,
            Animals,
            p =>
                p.DistanceSquaredTo(witch) < WorldTuning.WitchTreeClearing * WorldTuning.WitchTreeClearing
                || p.DistanceSquaredTo(tower) < WorldTuning.TowerTreeClearing * WorldTuning.TowerTreeClearing
                || p.DistanceSquaredTo(sorcerer) < WorldTuning.SorcererTreeClearing * WorldTuning.SorcererTreeClearing
                || IsPickupApproachReserved(p)
                || IsHaulReserved(p),
            p =>
                InGlassworksZone(p)
                || InFarmZone(p)
                || InBakeryZone(p)
                || InPlaygroundZone(p)
                || InZooZone(p)
                || InHunterZone(p)
                || InPostOfficeZone(p)
        );
        CreateHiddenFriends();
        CreateWorldPets();
        // The mayor is registered last, after every search that keeps clear of the actors, so that none of them moves.
        Register(MayorId, Village.Mayor);
        Register(GlassmakerId, Village.Glassmaker);
        Register(TreasurerId, Village.Treasurer);
        BuildRailway();
        BuildZoo();
        BuildHunter();
        BuildPostOffice();
        CreateTreasure();
        CreateFireflies();
        Village.CreateLamps();
        Village.Lamps.Surface = DriveSurface;
        // The verges are drawn on the final ground and leave out every field way. They and the ground beyond the old
        // valley only draw something, so they are built after the valley, a slice at a time (FarParts).
        var ways = Tracks;
        FarParts.Add("verges", Routes.BuildVerges(Ground, ways));
        FarParts.Add("way verges", () => ways?.BuildVerges(Ground, Routes));
        var wayside = new Wayside { Name = "Wayside" };
        AddChild(wayside);
        wayside.Generate(this);
        // The roads beyond the old valley are laid when everything of it stands, and graded into the outland next.
        PlanOutlandRoads();
        OutlineScenery();
        Ground.BuildMeshes();
        // The far land keeps under the paint of the yards, which are planned before it is built.
        Ground.Paved = InPavedYard;
        FarParts.Add("outland ground", Ground.BuildOutlandLand());
        BuildOutlandRoads();
        // The homesteads of the borders are chosen from the roads to them; the plants keep off them when they are built.
        PlanBorderfolk();
        Plants.GenerateOutland(Ground, Routes, OutlandRoutes, OutlandBlocked);
        var outlandWayside = new Wayside { Name = "OutlandWayside" };
        AddChild(outlandWayside);
        outlandWayside.GenerateOutland(this);
        // The forest keeper's trails keep off every tree, so they are planned once the plants are.
        PlanTracking();
        // The shepherd's sheep graze on open meadows and keep off the dens, so they are planned after the trails.
        PlanSheep();
        // The ferrywoman's rally keeps its gates off the sheep's meadows and the dens, so it is planned after them.
        PlanRally();
        // The owl's map keeps its wonders off everything planned before it, so it is planned last.
        PlanExplorer();
        // The cove of the shells keeps its sign off everything planned before it.
        PlanShells();
        // The ferry to the bird island keeps its landing off everything planned before it.
        PlanFerry();
        // The castle on the hill and its beacons keep off everything planned before them.
        PlanCastle();
        // The great railway keeps its stations, its forge and its track off everything planned before it.
        PlanMainLine();
        // The shipyard on the coast and the turtle island keep off everything planned before them.
        PlanShip();
        // The traffic park keeps off everything planned before it.
        PlanTrafficPark();
        // The collection yard and its piles keep off everything planned before them.
        PlanRecyclingYard();
        // The clock plaza and its stopped clocks keep off everything planned before them.
        PlanClockTower();
        // The rescue station and its places by the roads keep off everything planned before them.
        PlanRescueStation();
        // The shape yard keeps off everything planned before it.
        PlanShapeYard();
        // The ants' meadow for two and their store keep off everything planned before them.
        PlanDuoMeadow();
        // The football pitch for two keeps off everything planned before it, the ants' meadow too.
        PlanFootballPitch();
        // The garden maze for two keeps off everything planned before it, the football pitch too.
        PlanMaze();
        // The garden and market of the hamster keeps off everything planned before it, the garden maze too.
        PlanMarket();
        // The dance meadow of the centipede keeps off everything planned before it, the market too.
        PlanDance();
        // The wheel of the year of the dormouse keeps off everything planned before it, the dance meadow too.
        PlanSeasons();
        // The music glade of the blackbird keeps off everything planned before it, the wheel of the year too.
        PlanMusic();
        // The ice-cream parlour and the places of its customers keep off everything planned before them, the glade too.
        PlanIceCream();
        BuildBorderfolk();
        // The postman stood in front of the post office all along; he is registered last, so that no search that keeps
        // clear of the characters (the treasures, the fireflies, the wayside things) moves for him.
        Register(PostmanId, Postman);
        // The dragon came after the postman, so he is registered after him.
        RegisterDragon();
        // The balloonist came after the dragon.
        RegisterBalloonist();
        // The animal at the end of the forest keeper's trail came after the balloonist.
        RegisterTrackingAnimal();
        // The owl came after that animal.
        RegisterCartographer();
        // The heron came after the owl.
        RegisterBirdwatcher();
        // The princess of the castle came after the heron.
        RegisterCastellan();
        // The engine driver of the great line came after the princess.
        RegisterEngineer();
        // The walrus captain of the ship came after the engine driver.
        RegisterCaptain();
        // The stork warden of the traffic park came after the captain.
        RegisterTrafficWarden();
        // The raccoon dustman of the collection yard came after the stork warden.
        RegisterRecycler();
        // The cat clockmaker of the clock plaza came after the raccoon dustman.
        RegisterClockmaker();
        // The St. Bernard rescuer of the rescue station came after the cat clockmaker.
        RegisterRescuer();
        // The giraffe crane driver of the shape yard came after the St. Bernard rescuer.
        RegisterCrane();
        // The ant carriers of the meadow for two came after the giraffe crane driver.
        RegisterAnts();
        // The rooster referee of the football pitch came after the ant carriers.
        RegisterReferee();
        // The goat gardener of the garden maze came after the rooster referee.
        RegisterMazeGardener();
        // The hamster stallholder of the garden and market came after the goat gardener.
        RegisterGrocer();
        // The centipede dancer of the dance meadow came after the hamster stallholder.
        RegisterDancer();
        // The dormouse of the wheel of the year came after the centipede dancer.
        RegisterDormouse();
        // The blackbird bandmaster of the music glade came after the dormouse.
        RegisterBandmaster();
        // The penguin of the ice-cream parlour came after the blackbird bandmaster.
        RegisterIceCreamMan();
        // The borders round the valley stand on the final ground and change nothing in it.
        AddChild(BorderWater);
        BorderWater.Generate(Ground);
        AddChild(BorderTrees);
        BorderTrees.Generate(Ground);
        FarParts.Afterwards(Roads.ReleaseFieldCache);
    }

    /// <summary>
    /// Gives the buildings, fences, lanterns, rides, animals of the zoo, the train, the boat and the hidden friends the
    /// soft outline of the characters (<see cref="Art.Outline"/>), leaving out parts smaller than a hand. The ground,
    /// the roads, the water, the plants (which have an outline of their own that sways with them), the wild animals
    /// (outlined only near the car), the sky and the characters (which outline themselves) are left as they are.
    /// </summary>
    private void OutlineScenery()
    {
        foreach (var child in GetChildren())
        {
            if (
                child
                is Terrain
                    or Roads
                    or Vegetation
                    or Valley.Grass
                    or Valley.Wildlife
                    or Valley.Atmosphere
                    or River
                    or Valley.Tracks
                    or Wayside
                    or FireflyField
                    or HuntField
                    or Character
            )
                continue;
            // The hidden friends and the pets are small all over, so every part of them is outlined.
            if (child is HiddenFriends or CollectorPet)
                Art.Outline(child, .015f);
            else
                Art.Outline(child, .025f, .3f);
        }
    }

    private void RegisterActors()
    {
        for (int i = 0; i < Animals.Length; i++)
            Register(i, Animals[i]);
        foreach (var resident in Village.Residents)
            Register(FirstResidentId + ((HouseResidentRole)resident.Role).House, resident);
        Register(FarmerId, Village.Farmer);
        Register(GardenerId, Village.Gardener);
        Register(GemCollectorId, Village.GemCollector);
        Register(ToymakerId, Village.Toymaker);
        foreach (var trader in Village.Traders)
            Register(FirstTraderId + ((TraderRole)trader.Role).Index, trader);
        Register(WitchId, Witch);
        Register(SorcererId, Sorcerer);
        foreach (var plot in Village.BuildPlots)
            Register(FirstPlotResidentId + plot.Index, plot.Resident);
    }

    /// <summary>Registers a character under its saved ID; an ID that is already taken is a mistake in the numbering.</summary>
    private void Register(int id, Character actor)
    {
        if (!actors.TryAdd(id, actor))
            throw new System.InvalidOperationException(
                $"Actor ID {id} belongs to {actors[id].DisplayName}, so {actor.DisplayName} cannot be registered under it."
            );
    }

    internal int ActorId(Character actor)
    {
        foreach (var (id, registered) in actors)
            if (registered == actor)
                return id;
        return -1;
    }

    internal Character? ActorAt(int id) => actors.TryGetValue(id, out var actor) ? actor : null;

    /// <summary>
    /// Lays out the terrain, the roads and the village, and generates the roads and the village <b>twice on purpose</b>.
    /// The first pass only discovers where the seeded parcels are, because the village's terrain area is known only after
    /// it has been generated. The ground under the whole settlement is then levelled, and the roads and the village are
    /// built again on the levelled ground (the X/Z positions come out the same, only the heights differ). Nothing else
    /// may be created or restored between the two passes, and the first village is freed completely. The world
    /// fingerprints in <c>Tests/Worlds</c> pin the result for three seeds, and they are never regenerated: turning this
    /// into one pass would move objects and fail them.
    /// </summary>
    internal void GenerateVillage()
    {
        AddChild(Ground);
        Ground.Generate();
        AddChild(Routes);
        Routes.Generate(Ground);
        AddChild(Village);
        Village.Generate(Ground, Routes);
        // Discover the seeded parcels first, then level the whole settlement together.
        // Rebuild before spawning animals or restoring saves, preserving all X/Z positions.
        var area = Village.TerrainArea;
        float height = Mathf.Max(1, Ground.Height(Village.Center.X, Village.Center.Z));
        RemoveChild(Village);
        Village.Free();
        RemoveChild(Routes);
        Routes.Free();
        Ground.LevelVillage(area, height);
        Routes = new Roads();
        AddChild(Routes);
        Routes.Generate(Ground);
        Village = new Village();
        AddChild(Village);
        Village.Generate(Ground, Routes);
    }

    private void PlaceAnimalsBesideRoads()
    {
        var random = new System.Random(Settings.Seed + 413);
        for (int i = 0; i < Animals.Length; i++)
        {
            bool placed = false;
            int startIndex = random.Next(Routes.Samples.Count - 1);
            for (int attempt = 0; attempt < Routes.Samples.Count && !placed; attempt++)
            {
                int index = (startIndex + attempt) % (Routes.Samples.Count - 1);
                var road = Routes.Samples[index];
                var tangent = Routes.Samples[index + 1] - road;
                if (
                    tangent.Length() < WorldTuning.FriendMinRoadStep
                    || tangent.Length() > WorldTuning.FriendMaxRoadStep
                )
                    continue;
                var side = tangent.Normalized().Cross(Vector3.Up);
                foreach (int sign in new[] { i % 2 == 0 ? 1 : -1, i % 2 == 0 ? -1 : 1 })
                {
                    var verge = road + side * sign * WorldTuning.FriendVergeOffset;
                    var position = Ground.At(verge.X, verge.Z);
                    if (
                        new Vector2(position.X, position.Z).Length()
                            > WorldTuning.CorePlayableRadius - WorldTuning.FriendBorderMargin
                        || Village.IsNearVillage(position)
                        || Village.IsReserved(position)
                        || Routes.Distance(position) < WorldTuning.FriendRoadClearance
                        || position.DistanceSquaredTo(Witch.Position)
                            < WorldTuning.FriendWitchClearance * WorldTuning.FriendWitchClearance
                        || position.DistanceSquaredTo(Sorcerer.Position)
                            < WorldTuning.FriendSorcererClearance * WorldTuning.FriendSorcererClearance
                        || River.Distance(position.X, position.Z)
                            < River.HalfWidth(position.Z) + WorldTuning.FriendRiverMargin
                    )
                        continue;
                    bool crowded = false;
                    for (int previous = 0; previous < i; previous++)
                        if (Animals[previous].Position.DistanceTo(position) < WorldTuning.FriendSpacing)
                        {
                            crowded = true;
                            break;
                        }
                    if (crowded)
                        continue;
                    Animals[i].Position = position;
                    var facing = road - verge;
                    Animals[i].Rotation = new Vector3(0, Mathf.Atan2(facing.X, facing.Z), 0);
                    placed = true;
                    break;
                }
            }
            if (!placed)
                throw new System.InvalidOperationException("No free roadside animal spot found.");
        }
    }

    private void PlaceWitch()
    {
        Witch = Character.Create("Čarodějnice Bára", "Vyřeš příklad a vyber, jaké počasí mám přičarovat.", 2, "b6a2c8");
        Witch.Role = new WitchRole();
        Witch.DressAsWitch();
        var villageEdge = Village.TerrainArea.Grow(WorldTuning.WitchVillageEdgeGrow);
        float best = float.PositiveInfinity;
        for (
            float distance = WorldTuning.WitchFirstRoadDistance;
            distance <= WorldTuning.WitchLastRoadDistance;
            distance += WorldTuning.WitchRoadStep
        )
        {
            var (road, forward) = Routes.SampleMain(distance);
            var verge = forward.Cross(Vector3.Up);
            foreach (int side in new[] { 1, -1 })
            {
                var spot = road + verge * (WorldTuning.WitchVergeOffset * side);
                spot.Y = Ground.Height(spot.X, spot.Z);
                float roadHeight = Routes.SurfaceHeight(road, Ground.Height(road.X, road.Z));
                float score =
                    Mathf.Abs(spot.Y - roadHeight)
                    + (distance - WorldTuning.WitchFirstRoadDistance) * WorldTuning.WitchDistancePenalty
                    + (villageEdge.HasPoint(new Vector2(road.X, road.Z)) ? WorldTuning.WitchVillagePenalty : 0)
                    + (villageEdge.HasPoint(new Vector2(spot.X, spot.Z)) ? WorldTuning.WitchVillagePenalty : 0)
                    + (Village.IsReserved(spot) ? WorldTuning.WitchVillagePenalty : 0)
                    + (
                        River.Distance(spot.X, spot.Z) < River.HalfWidth(spot.Z) + WorldTuning.WitchRiverMargin
                            ? WorldTuning.WitchRiverPenalty
                            : 0
                    );
                if (score >= best)
                    continue;
                best = score;
                Witch.Position = spot;
                var facing = -verge * side;
                Witch.Rotation = new(0, Mathf.Atan2(facing.X, facing.Z), 0);
            }
        }
        AddChild(Witch);
        var cauldron = Ground.At(Witch.Position.X + Witch.Basis.X.X * 1.7f, Witch.Position.Z + Witch.Basis.X.Z * 1.7f);
        Art.Ball(this, cauldron + Vector3.Up * .42f, new(.63f, .5f, .63f), "434050");
        Art.Cylinder(this, cauldron + Vector3.Up * .75f, .55f, .62f, .15f, "554b62");
        Art.Cylinder(this, cauldron + Vector3.Up * .83f, .51f, .51f, .025f, "76d7aa");
        Obstacles.Box(this, cauldron + Vector3.Up * .4f, new(1.1f, .8f, 1.1f));
    }

    private void Bench(Vector3 p)
    {
        Art.Block(this, p + new Vector3(0, .65f, 0), new(2.6f, .18f, .8f), "c39770");
        Art.Block(this, p + new Vector3(0, 1.25f, .4f), new(2.6f, .7f, .12f), "d5ac7c");
        foreach (float x in new[] { -.9f, .9f })
            Art.Block(this, p + new Vector3(x, .3f, 0), new(.18f, .6f, .6f), "a77a59");
        Obstacles.Box(this, p + new Vector3(0, .4f, 0), new(2.6f, .8f, .8f));
        Obstacles.Box(this, p + new Vector3(0, 1.25f, .4f), new(2.6f, .7f, .12f));
    }

    private void Sign(float x, float z, string text)
    {
        var p = Ground.At(x, z);
        Art.Cylinder(this, p + Vector3.Up * 1.5f, .13f, .13f, 3, "a77a59");
        Art.Sign(this, p + Vector3.Up * 3, text, 32);
        Obstacles.Trunk(this, p, .13f, 3);
    }
}
