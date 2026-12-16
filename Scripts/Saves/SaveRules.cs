using System;
using System.Linq;
using System.Text.Json;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Quizzes;
using MathRacer.Settlement;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Saves;

/// <summary>
/// What a save must satisfy to be loaded. Each rule says that a part of the save is invalid, and may read the rest of
/// the save, because the pieces refer to one another (the character being talked to, the panel that is open, the trip
/// under way). A new section brings its rule to <see cref="All"/>; <c>SaveStore</c> does not change.
/// </summary>
internal static class SaveRules
{
    private const int LegacyAnimalCount = 30;

    /// <summary>The rules, by the part of the save they look after. The order is the order they are tried in.</summary>
    internal static readonly (string Name, Func<SaveData, bool> Invalid)[] All =
    {
        ("world progress: postcards, events, vehicle, state", HasInvalidWorldProgress),
        ("references: roadside friends, coins, characters", HasInvalidReferences),
        ("quiz and bandits", HasInvalidQuizState),
        ("shops", HasInvalidTradeProgress),
        ("village houses and collections", HasInvalidVillageProgress),
        ("golem, sorcerer and witch", HasInvalidSpecialActorState),
        ("building plots", HasInvalidPlotState),
        ("playground", HasInvalidPlaygroundState),
        ("railway", HasInvalidRailwayState),
        ("zoo", HasInvalidZooState),
        ("treasure hunt", HasInvalidTreasure),
        ("firefly hunt", HasInvalidFireflies),
        ("hunter's pen and hunt", HasInvalidHunt),
        ("post to the keepers of the borders", OutlandRules.HasInvalidPost),
        ("lighthouse", OutlandRules.HasInvalidLighthouse),
        ("dragon", OutlandRules.HasInvalidDragon),
        ("balloon station", OutlandRules.HasInvalidBalloon),
        ("forest keeper's book of tracks", OutlandRules.HasInvalidTracking),
        ("shepherd's lost sheep", OutlandRules.HasInvalidSheep),
        ("ferrywoman's rally", OutlandRules.HasInvalidRally),
        ("owl's map", OutlandRules.HasInvalidExplorer),
        ("shells of the beach", OutlandRules.HasInvalidShells),
        ("ferry to the bird island", OutlandRules.HasInvalidFerry),
        ("castle on the hill", OutlandRules.HasInvalidCastle),
        ("great railway line", OutlandRules.HasInvalidMainLine),
        ("ship and the turtle island", OutlandRules.HasInvalidShip),
        ("traffic park and its licence", OutlandRules.HasInvalidTrafficPark),
        ("collection yard and its eco card", OutlandRules.HasInvalidRecycling),
        ("clock plaza and its card", OutlandRules.HasInvalidClockTower),
        ("rescue station and its card", OutlandRules.HasInvalidRescue),
        ("shape yard and its card", OutlandRules.HasInvalidShapes),
        ("ants' meadow and its card for two", OutlandRules.HasInvalidDuo),
        ("football pitch and its matches", OutlandRules.HasInvalidFootball),
        ("garden maze and its card", OutlandRules.HasInvalidMaze),
        ("garden and market and its book", OutlandRules.HasInvalidMarket),
        ("dance meadow and its card", OutlandRules.HasInvalidDance),
        ("wheel of the year and its calendar", OutlandRules.HasInvalidSeasons),
        ("music glade and its card", OutlandRules.HasInvalidMusic),
        ("ice-cream parlour and its card", OutlandRules.HasInvalidIceCream),
        ("time of day", HasInvalidDay),
        ("season of the year", HasInvalidYear),
        ("decorations and the mayor's shop", HasInvalidDecorations),
        ("glass lamps and the lamp maker's shop", HasInvalidLamps),
        ("buildings and trailer", HasInvalidBuildState),
        ("works", TripRules.HasInvalidWorksState),
        ("hauled loads", TripRules.HasInvalidHauls),
        ("glassworks and glazed houses", HasInvalidGlass),
        ("bakery and houses given bread", HasInvalidBread),
        ("flour at the mill", HasInvalidFlour),
        ("small friends found", HasInvalidHidden),
        ("wheel trail", HasInvalidTrail),
        ("trailer trip", TripRules.HasInvalidTrip),
        ("expedition cargo", TripRules.HasInvalidPickupCount),
        ("second car of the split screen", HasInvalidSecondCar),
    };

    /// <summary>
    /// The second car of the game for two. <c>SaveMigrations.Repair</c> mends every save this rule would refuse before
    /// it is asked, so the second car never stops a game from loading.
    /// </summary>
    internal static bool HasInvalidSecondCar(SaveData data) =>
        data.SecondCar is not { } car
        || car.Position == null
        || car.Position.Length != 3
        || car.Position.Any(p => !float.IsFinite(p) || Math.Abs(p) > 100000)
        || !float.IsFinite(car.Heading)
        || Math.Abs(car.Heading) > 100
        || car.Look == null
        || (car.Look.Length > 0 && !CarLook.Catalogue.Any(look => look.Id == car.Look))
        || car.Model == null
        || car.Trail == null
        || car.Accessories == null
        || car.Accessories.Any(id => id == null);

    /// <summary>A file can leave a section out or set it to null; the rules and the repairs need all of them.</summary>
    internal static bool MissesSection(SaveData data) =>
        data.Vehicle is null
        || data.Economy is null
        || data.Quiz is null
        || data.Task is null
        || data.Roadside is null
        || data.Village is null
        || data.Buildings is null
        || data.Companions is null
        || data.Postcards is null
        || data.Events is null
        || data.Bandits is null
        || data.Hauls is null
        || data.Hidden is null
        || data.Playground is null
        || data.Decorations is null
        || data.Lamps is null
        || data.Railway is null
        || data.Zoo is null
        || data.Treasure is null
        || data.Fireflies is null
        || data.Hunt is null
        || data.Post is null
        || data.Lighthouse is null
        || data.Dragon is null
        || data.Balloon is null
        || data.Tracking is null
        || data.Sheep is null
        || data.Sheep.Home is null
        || data.Sheep.Following is null
        || data.Rally is null
        || data.Rally.Best is null
        || data.Explorer is null
        || data.Explorer.Spotted is null
        || data.Explorer.Recorded is null
        || data.Shells is null
        || data.Shells.Picked is null
        || data.Shells.Kinds is null
        || data.Ferry is null
        || data.Ferry.Spotted is null
        || data.Ferry.Kinds is null
        || data.Castle is null
        || data.Castle.Beacons is null
        || data.Castle.Guests is null
        || data.MainLine is null
        || data.Ship is null
        || data.Ship.Kinds is null
        || data.TrafficPark is null
        || data.TrafficPark.Stamps is null
        || data.TrafficPark.Earned is null
        || data.Recycling is null
        || data.Recycling.Cleared is null
        || data.Recycling.FirstTry is null
        || data.ClockTower is null
        || data.ClockTower.Stamps is null
        || data.ClockTower.Earned is null
        || data.ClockTower.Fixed is null
        || data.Rescue is null
        || data.Rescue.Stamps is null
        || data.Rescue.Earned is null
        || data.Shapes is null
        || data.Shapes.Stamps is null
        || data.Shapes.Earned is null
        || data.Shapes.Board is null
        || data.Duo is null
        || data.Duo.Stamps is null
        || data.Duo.Earned is null
        || data.Football is null
        || data.Maze is null
        || data.Maze.Stamps is null
        || data.Maze.Earned is null
        || data.Market is null
        || data.Market.Stamps is null
        || data.Market.Earned is null
        || data.Market.Wallet is null
        || data.Market.Beds is null
        || data.Market.Decor is null
        || data.Dance is null
        || data.Dance.Stamps is null
        || data.Dance.Earned is null
        || data.Dance.Program is null
        || data.Seasons is null
        || data.Seasons.Stamps is null
        || data.Seasons.Earned is null
        || data.Music is null
        || data.Music.Stamps is null
        || data.Music.Earned is null
        || data.IceCream is null
        || data.Day is null;

    /// <summary>Throws when the save is not one the game can restore.</summary>
    internal static void Validate(SaveData data)
    {
        if (data.Version != SaveData.CurrentVersion || data.Seed <= 0 || data.Seed >= int.MaxValue - 4096)
            throw new JsonException("Invalid save data: version or seed.");
        // The name of the rule goes into the log, so that a refused save of a player says what was wrong with it.
        foreach (var rule in All)
            if (rule.Invalid(data))
                throw new JsonException($"Invalid save data: {rule.Name}.");
    }

    private static bool HasInvalidWorldProgress(SaveData data) =>
        data.Postcards.Cards == null
        || (
            data.Postcards.Cards.Length != PostcardCatalog.Count
            && !PostcardCatalog.OlderCounts.Contains(data.Postcards.Cards.Length)
        )
        || data.Postcards.Cards.Where(
                (card, i) =>
                    card != null
                    && (
                        card.Jpeg == null
                        || card.Jpeg.Length > 300000
                        || !PostcardCatalog.ValidSelection(i, data.Seed, card)
                    )
            )
            .Any()
        || data.Postcards.Page < -1
        || data.Postcards.Page >= data.Postcards.Cards.Length
        || (data.Postcards.Page >= 0 && data.Postcards.Cards[data.Postcards.Page] == null)
        || data.Events.Active < -1
        || data.Events.Active > 1
        || data.Events.Next < 0
        || data.Events.Next >= DrivingEvents.GateCount
        || data.Events.Wins == null
        || data.Events.Wins.Length != 2
        || data.Events.Wins.Any(w => w < 0 || w > 9999)
        || data.Events.Best == null
        || data.Events.Best.Length != 2
        || data.Events.Best.Any(best => best.Length != 0 && !DrivingEvents.ValidSplits(best))
        || data.Events.Splits == null
        || data.Events.Splits.Length != data.Events.Next
        || (data.Events.Active < 0 && (data.Events.Next != 0 || data.Events.Time != 0))
        || !float.IsFinite(data.Events.Time)
        || data.Events.Time < 0
        || data.Events.Time > 3600
        || data.Events.Splits.Any(t => !float.IsFinite(t) || t < 0 || t > data.Events.Time)
        || data.Vehicle.Position == null
        || data.Vehicle.Position.Length != 3
        || data.Vehicle.Position.Any(p => !float.IsFinite(p))
        || !float.IsFinite(data.Vehicle.Heading)
        || !Enum.IsDefined(data.State)
        || data.State == GameState.Title
        || data.State == GameState.Paused;

    private static bool HasInvalidReferences(SaveData data) =>
        data.Roadside.Animals == null
        || (data.Roadside.Animals.Length != World.QuestAnimalCount && data.Roadside.Animals.Length != LegacyAnimalCount)
        || data.Roadside.Unlocked == null
        || data.Roadside.Completed == null
        || data.Economy.Owned == null
        || data.Economy.Coins < 0
        || data.Economy.RewardCoins < 0
        || (data.Economy.RewardCoins > 0 && data.State != GameState.Reward)
        || data.Vehicle.Accessories == null
        || data.Task.Picked == null
        || data.Quiz.Rejected == null
        || data.Nearby < -1
        || data.Nearby > Math.Max(Game.BanditActorId, World.LastActorId)
        || data.Task.Sender < -1
        || data.Task.Sender > World.SorcererId
        || data.Task.Sender == World.WitchId
        || data.Roadside.Unlocked.Concat(data.Roadside.Completed).Any(i => i < 0 || i >= data.Roadside.Animals.Length)
        || (data.Nearby >= data.Roadside.Animals.Length && data.Nearby < World.FirstResidentId)
        || (data.Task.Sender >= data.Roadside.Animals.Length && data.Task.Sender < World.FirstResidentId);

    private static bool IsHandoverQuestion(IChallenge? question) =>
        question
            is LetterChallenge
                or SyllableChallenge
                or ReadingChallenge
                or CompareChallenge
                or SequenceChallenge
                or ClapChallenge
                or SideChallenge;

    private static bool HasInvalidQuizState(SaveData data) =>
        data.Quiz.Types == QuizType.None
        || (data.Quiz.Types & ~QuizType.All) != 0
        || (data.Quiz.Offered & ~QuizType.All) != 0
        || data.Quiz.Next < 0
        || data.Quiz.Next >= Game.QuizRotationLength
        || (data.Quiz.Challenge is ReadingChallenge reading && !reading.IsValid())
        || (data.Quiz.Challenge is CompareChallenge compare && !compare.IsValid())
        || (data.Quiz.Challenge is SequenceChallenge sequence && !sequence.IsValid())
        || (data.Quiz.Challenge is ClapChallenge clap && !clap.IsValid())
        || (data.Quiz.Challenge is SideChallenge side && !side.IsValid())
        || data.Bandits.Site is < -1 or >= Game.MaxBanditSites
        || data.Bandits.Solved is < 0 or >= Game.BanditQuestionCount
        || !float.IsFinite(data.Bandits.Cooldown)
        || data.Bandits.Cooldown is < 0 or > Game.BanditCooldownTime
        || (
            data.Nearby == Game.BanditActorId
                ? data.State != GameState.Challenge
                    || data.Bandits.Site < 0
                    || data.Bandits.Cooldown != 0
                    || data.Quiz.Handover
                    || data.Quiz.Challenge is DeliveryChallenge
                : data.Bandits.Solved != 0
        )
        || (
            data.Quiz.Handover
            && (
                data.State != GameState.Challenge
                || data.Task.Sender < 0
                || !data.Task.Arrived
                || data.Task.DeliveryReward
                // A handover question replaces cargo counting, when arithmetic is off, with another kind of quiz.
                || !IsHandoverQuestion(data.Quiz.Challenge)
            )
        )
        || (
            data.Quiz.Challenge is SyllableChallenge syllables
                ? !syllables.IsValid() || !data.Quiz.Selection.IsValid(syllables)
                : data.Quiz.Selection != default
        )
        || (data.State is GameState.Challenge or GameState.Reward or GameState.ExpeditionChoice && data.Nearby < 0)
        || (data.State == GameState.Challenge && data.Quiz.Challenge == null)
        || HasInvalidDeparture(data);

    /// <summary>
    /// A trip waits for the open quiz: an ordinary question asked by the character who offers the trip, never a
    /// loading question or a handover. Saves from before this field have none.
    /// </summary>
    private static bool HasInvalidDeparture(SaveData data)
    {
        if (data.Quiz.Departure == 0)
            return data.Quiz.DepartureState != GameState.Title;
        if (
            !Enum.IsDefined((Game.Departure)data.Quiz.Departure)
            || data.State != GameState.Challenge
            || data.Quiz.Challenge is null or LoadChallenge or DeliveryChallenge
            || data.Quiz.Handover
            || data.Nearby == Game.BanditActorId
        )
            return true;
        bool resident = data.Nearby is >= World.FirstResidentId and < World.FarmerId;
        return (Game.Departure)data.Quiz.Departure switch
        {
            Game.Departure.Golem => data.Nearby != World.SorcererId || data.Quiz.DepartureState != GameState.Title,
            Game.Departure.Fruit => !resident || data.Quiz.DepartureState != GameState.Title,
            Game.Departure.Build => !World.IsBuilder(data.Nearby) || data.Quiz.DepartureState != GameState.BuildStatus,
            Game.Departure.Plot => !World.IsPlotResident(data.Nearby)
                || data.Quiz.DepartureState != GameState.PlotStatus,
            Game.Departure.Playground => !World.IsPlaygroundHelper(data.Nearby)
                || data.Quiz.DepartureState != GameState.PlaygroundStatus,
            Game.Departure.Railway => !World.IsStationHelper(data.Nearby)
                || data.Quiz.DepartureState != GameState.RailwayStatus,
            Game.Departure.Zoo => !World.IsZooKeeper(data.Nearby) || data.Quiz.DepartureState != GameState.ZooStatus,
            Game.Departure.House => !resident || data.Quiz.DepartureState != GameState.HouseMaterialOffer,
            Game.Departure.Glassmaker => !World.IsGlassmaker(data.Nearby)
                || data.Quiz.DepartureState != GameState.GlassmakerShop,
            Game.Departure.Hunter => !World.IsHunter(data.Nearby) || data.Quiz.DepartureState != GameState.HunterStatus,
            Game.Departure.Lighthouse => data.Nearby != World.FirstBorderKeeperId
                || data.Quiz.DepartureState != GameState.LighthouseStatus,
            Game.Departure.Dragon => data.Nearby != World.DragonId
                || data.Quiz.DepartureState != GameState.DragonStatus
                || data.Dragon.Stage >= DragonPlans.Trips,
            Game.Departure.Sheep => data.Nearby != World.ShepherdId
                || data.Quiz.DepartureState != GameState.ShepherdStatus
                || !data.Sheep.Started
                || data.Sheep.Following.Length == 0,
            Game.Departure.Explorer => data.Nearby != World.CartographerId
                || data.Quiz.DepartureState != GameState.ExplorerStatus
                || !data.Explorer.Started
                || data.Explorer.Spotted.Length <= data.Explorer.Recorded.Length,
            Game.Departure.Ferry => data.Nearby != World.BirdwatcherId
                || data.Quiz.DepartureState != GameState.FerryStatus
                || data.Ferry.Stage >= FerryPlans.Trips,
            Game.Departure.FerrySail => data.Nearby != World.BirdwatcherId
                || data.Quiz.DepartureState != GameState.FerryStatus
                || data.Ferry.Stage < FerryPlans.Trips,
            Game.Departure.Castle => !World.IsCastellan(data.Nearby)
                || data.Quiz.DepartureState != GameState.CastleStatus
                || data.Castle.Feast,
            Game.Departure.MainLine => !World.IsEngineer(data.Nearby)
                || data.Quiz.DepartureState != GameState.MainLineStatus
                || data.MainLine.Stage >= MainLinePlans.Trips,
            Game.Departure.MainLineRide => !World.IsEngineer(data.Nearby)
                || data.Quiz.DepartureState != GameState.MainLineStatus
                || !MainLinePlans.ArmDone(data.MainLine.Stage, 0),
            Game.Departure.Ship => !World.IsCaptain(data.Nearby)
                || data.Quiz.DepartureState != GameState.ShipStatus
                || data.Ship.Stage >= ShipPlans.Trips,
            Game.Departure.ShipSail => !World.IsCaptain(data.Nearby)
                || data.Quiz.DepartureState != GameState.ShipStatus
                || data.Ship.Stage < ShipPlans.Trips,
            // A turtle's question is asked on the island, where the captain stands by the car.
            Game.Departure.ShipTurtle => !World.IsCaptain(data.Nearby)
                || data.Quiz.DepartureState != GameState.Exploring
                || data.Ship.Stage < ShipPlans.Trips
                || data.Ship.Voyage == 0,
            // A goal's question of the football pitch is never saved, as the match is not.
            Game.Departure.FootballGoal => true,
            // A customer's question of the ice-cream cart is never saved, as the shift is not.
            Game.Departure.IceCream => true,
            // The works' missing goods are asked for from a builder, a newcomer, a resident or the lamp maker.
            Game.Departure.Missing => data.Quiz.DepartureState switch
            {
                GameState.BuildStatus => !World.IsBuilder(data.Nearby),
                GameState.PlotStatus => !World.IsPlotResident(data.Nearby),
                GameState.PlaygroundStatus => !World.IsPlaygroundHelper(data.Nearby),
                GameState.RailwayStatus => !World.IsStationHelper(data.Nearby),
                GameState.ZooStatus => !World.IsZooKeeper(data.Nearby),
                GameState.HouseMaterialOffer => !resident,
                GameState.GlassmakerShop => !World.IsGlassmaker(data.Nearby),
                GameState.HunterStatus => !World.IsHunter(data.Nearby),
                GameState.LighthouseStatus => data.Nearby != World.FirstBorderKeeperId,
                GameState.FerryStatus => !World.IsBirdwatcher(data.Nearby),
                GameState.CastleStatus => !World.IsCastellan(data.Nearby),
                GameState.MainLineStatus => !World.IsEngineer(data.Nearby),
                GameState.ShipStatus => !World.IsCaptain(data.Nearby),
                // The baker of the village shop, whose bakery has run out of bread for his order.
                GameState.TradeStatus => data.Nearby != World.FirstTraderId,
                _ => true,
            },
            _ => true,
        };
    }

    private static bool HasInvalidTradeProgress(SaveData data) =>
        data.Village.TradeCounts == null
        || data.Village.TradeCounts.Length != 3
        || data.Village.TradeCounts.Any(c => c < 0 || c > 1000000)
        || (data.Task.Sender >= World.FirstTraderId && data.Task.Sender < World.WitchId && data.Task.Collection)
        // A shop shows its status while another task is under way: an expedition or a trailer trip. The baker shows his
        // too when his bakery has run out of bread, so that the player can be sent for flour or wheat.
        || (
            data.State == GameState.TradeStatus
            && (
                data.Nearby < World.FirstTraderId
                || (data.Task.Sender < 0 && data.Task.Trip == null && data.Nearby != World.FirstTraderId)
            )
        )
        || (
            data.Nearby >= World.FirstTraderId
            && data.Nearby < World.WitchId
            && data.State == GameState.Challenge
            // The opening quiz may run while another task is active; a shop never quizzes about its own order.
            && (data.Task.Sender == data.Nearby || data.Quiz.Challenge is DeliveryChallenge)
        )
        || (
            data.Task.Sender >= World.FirstTraderId
            && data.Task.Sender < World.WitchId
            && data.Task.DeliveryReward
            && (data.State != GameState.Reward || !data.Task.Arrived)
        );

    private static bool HasInvalidVillageProgress(SaveData data) =>
        data.Village.GemCount < 0
        || data.Village.GemCount > Village.GemNames.Length
        || data.Village.ToyCount < 0
        || data.Village.ToyCount > Village.ToyNames.Length
        || (
            data.Task.Sender == World.GemCollectorId
            && (data.Village.GemCount == Village.GemNames.Length || !data.Task.Collection || data.Task.DeliveryReward)
        )
        || (
            data.Task.Sender == World.ToymakerId
            && (data.Village.ToyCount == Village.ToyNames.Length || !data.Task.Collection || data.Task.DeliveryReward)
        )
        || (data.State == GameState.CollectionStatus && data.Nearby is not (World.GemCollectorId or World.ToymakerId))
        || data.Village.GardenCount < 0
        || data.Village.GardenCount > Village.FlowerNames.Length
        || (
            data.Task.Sender == World.GardenerId
            && (
                data.Village.GardenCount == Village.FlowerNames.Length
                || !data.Task.Collection
                || data.Task.DeliveryReward
            )
        )
        || (data.State == GameState.GardenStatus && data.Nearby != World.GardenerId)
        || data.Village.FarmCount < 0
        || data.Village.FarmCount > Village.FarmKinds.Length
        || (
            data.Task.Sender == World.FarmerId
            && (data.Village.FarmCount == Village.FarmKinds.Length || !data.Task.Collection || data.Task.DeliveryReward)
        )
        || (data.State == GameState.FarmStatus && data.Nearby != World.FarmerId)
        || data.Village.HouseLevels == null
        || data.Village.HouseLevels.Length != 4
        || data.Village.HouseLevels.Any(level => level < 0 || level > Village.Upgrades.Length)
        || (
            data.State == GameState.HouseReward
            && (data.Nearby < World.FirstResidentId || data.Nearby >= World.FarmerId)
        )
        || (
            data.Task.Sender >= World.FirstResidentId
            && data.Task.Sender < World.FirstTraderId
            && (!data.Task.Collection || data.Task.DeliveryReward)
        )
        || (
            data.State == GameState.HouseCollection
            && (
                data.Task.Sender < World.FirstResidentId
                || data.Task.Sender >= World.FarmerId
                || data.Nearby != data.Task.Sender
            )
        )
        || (
            data.State == GameState.HouseFruitOffer
            && (
                data.Nearby < World.FirstResidentId
                || data.Nearby >= World.FarmerId
                || data.Village.HouseLevels[data.Nearby - World.FirstResidentId] >= Village.Upgrades.Length
            )
        )
        || (
            data.State == GameState.HouseMaterialOffer
            && (
                data.Nearby < World.FirstResidentId
                || data.Nearby >= World.FarmerId
                || (
                    SavedTask(data, data.Nearby - World.FirstResidentId)
                        is not (VillageTaskKind.Planks or VillageTaskKind.Bricks)
                    && !IsGlassOrder(data, data.Nearby - World.FirstResidentId)
                    && !IsBreadOrder(data, data.Nearby - World.FirstResidentId)
                )
            )
        )
        || (
            data.Nearby >= World.FirstResidentId
            && data.Nearby < World.FirstTraderId
            && data.State is GameState.Reward or GameState.ExpeditionChoice
        )
        || (
            data.Nearby == World.FarmerId
            && data.State == GameState.Challenge
            && (
                data.Task.Sender == World.FarmerId
                || data.Village.FarmCount == Village.FarmKinds.Length
                || data.Quiz.Challenge is DeliveryChallenge
            )
        )
        || (
            data.Nearby == World.GardenerId
            && data.State == GameState.Challenge
            && (
                data.Task.Sender == World.GardenerId
                || data.Village.GardenCount == Village.FlowerNames.Length
                || data.Quiz.Challenge is DeliveryChallenge
            )
        )
        || (
            data.Nearby >= World.GemCollectorId
            && data.Nearby < World.FirstTraderId
            && data.State == GameState.Challenge
            && (
                data.Task.Sender == data.Nearby
                || (data.Nearby == World.GemCollectorId ? data.Village.GemCount : data.Village.ToyCount)
                    == Village.CollectionNames(data.Nearby == World.ToymakerId).Length
                || data.Quiz.Challenge is DeliveryChallenge
            )
        );

    private static bool HasInvalidSpecialActorState(SaveData data) =>
        (data.Companions.GolemActive && !data.Companions.GolemOwned)
        || (
            data.Task.Sender == World.SorcererId
            && (!data.Task.Collection || data.Companions.GolemOwned || data.Task.DeliveryReward)
        )
        || (data.State == GameState.SorcererStatus && data.Nearby != World.SorcererId)
        || (data.State == GameState.WeatherChoice && data.Nearby != World.WitchId)
        || (
            data.Nearby == World.WitchId
            && (
                data.State
                    is not (
                        GameState.Exploring
                        or GameState.Challenge
                        or GameState.WeatherChoice
                        or GameState.FireflyStatus
                    )
                || (data.State == GameState.Challenge && data.Quiz.Challenge is DeliveryChallenge)
            )
        );

    /// <summary>
    /// The progress of the four buildings, the trailer trip for one of them and the character met at the moment.
    /// The trailer is the bridge's reward; a trip is never set together with an expedition or a supply trip.
    /// </summary>
    private static bool HasInvalidBuildState(SaveData data) =>
        data.Buildings.Stages == null
        || data.Buildings.Stages.Length != BuildPlans.Count
        || data.Buildings.Stages.Any(stage => stage < 0 || stage > BuildPlans.Trips)
        || (data.Buildings.TrailerOwned && data.Buildings.Stages[BuildPlans.Bridge] < BuildPlans.Trips)
        || (data.Buildings.TrailerAttached && !data.Buildings.TrailerOwned)
        || data.Buildings.TrailerPaint == null
        || !Array.Exists(TrailerModel.Paints, paint => paint.Id == data.Buildings.TrailerPaint)
        || TripRules.HasInvalidAsker(data);

    /// <summary>
    /// The progress of the six building plots, each 0–6 deliveries.
    /// </summary>
    private static bool HasInvalidPlotState(SaveData data) =>
        data.Buildings.PlotStages == null
        || data.Buildings.PlotStages.Length != PlotPlans.Count
        || data.Buildings.PlotStages.Any(stage => stage < 0 || stage > PlotPlans.Trips);

    /// <summary>
    /// The number of treasures found is within the limit, the captain's panel is open only beside her, and her question (the
    /// lock of a chest) is open only while a treasure is being looked for, with none of the trips that other characters ask
    /// their questions for.
    /// </summary>
    private static bool HasInvalidTreasure(SaveData data) =>
        data.Treasure.Found is < 0 or > TreasureHunt.Limit
        || (data.State == GameState.TreasureStatus && !World.IsTreasurer(data.Nearby))
        || (data.State == GameState.Challenge && World.IsTreasurer(data.Nearby) && !data.Treasure.Active)
        || (World.IsTreasurer(data.Nearby) && data.Quiz.Handover);

    /// <summary>
    /// The number of fireflies caught is within the limit of the collection, and the witch's firefly panel is open only beside her.
    /// </summary>
    private static bool HasInvalidFireflies(SaveData data) =>
        data.Fireflies.Caught < 0
        || data.Fireflies.Caught > FireflyHunt.Limit
        || (data.State == GameState.FireflyStatus && data.Nearby != World.WitchId);

    /// <summary>
    /// Only animals of the hunt are in the pen, within the limit; an animal on the car needs a hunt under way; the hunter's
    /// panel is open only beside him, and he asks no question.
    /// </summary>
    private static bool HasInvalidHunt(SaveData data) =>
        data.Hunt.Penned == null
        || data.Hunt.Carrying == null
        || data.Hunt.Penned.Length > AnimalHunt.Limit
        || data.Hunt.Penned.Any(name => AnimalHunt.KindOf(name) == null)
        || (data.Hunt.Carrying != "" && (AnimalHunt.KindOf(data.Hunt.Carrying) == null || !data.Hunt.Active))
        || data.Hunt.Hut is < 0 or > HutPlans.Trips
        // The hunter sends no one hunting before his hut stands.
        || ((data.Hunt.Active || data.Hunt.Penned.Length > 0) && data.Hunt.Hut < HutPlans.Trips)
        || (data.State == GameState.HunterStatus && !World.IsHunter(data.Nearby))
        // His only quiz is the one before a trailer trip for the hut.
        || (
            World.IsHunter(data.Nearby)
            && (
                data.Quiz.Handover
                || (
                    data.State == GameState.Challenge
                    && (Game.Departure)data.Quiz.Departure is not (Game.Departure.Hunter or Game.Departure.Missing)
                )
            )
        );

    /// <summary>The clock of the day is a number of seconds within one day.</summary>
    private static bool HasInvalidDay(SaveData data) =>
        !float.IsFinite(data.Day.Clock) || data.Day.Clock < 0 || data.Day.Clock >= Weather.DayLength;

    /// <summary>The season of the year is one of the four, or -1 in a save from before the year turned by itself.</summary>
    internal static bool HasInvalidYear(SaveData data) => data.Day.Season != -1 && !Year.IsKnown(data.Day.Season);

    /// <summary>The progress of the playground, 0 to 6 deliveries.</summary>
    /// <summary>Only known decorations, each at most once, and the shop is open only beside the mayor.</summary>
    private static bool HasInvalidDecorations(SaveData data) =>
        data.Decorations.Owned == null
        || data.Decorations.Owned.Any(id => TownDecorations.Find(id) == null)
        || data.Decorations.Owned.Distinct().Count() != data.Decorations.Owned.Length
        || (data.State == GameState.MayorShop && !World.IsMayor(data.Nearby));

    /// <summary>
    /// Only known lamps, within the limits of the bag and of the valley, standing inside the playable ground with a
    /// finite turn, and the lamp maker's shop is open only beside him.
    /// </summary>
    private static bool HasInvalidLamps(SaveData data) =>
        data.Lamps.Carried == null
        || data.Lamps.Placed == null
        || data.Lamps.Carried.Length > LampField.MaxCarried
        || data.Lamps.Placed.Length > LampField.MaxPlaced
        || data.Lamps.Carried.Any(kind => GlassLamps.Find(kind) == null)
        || data.Lamps.Placed.Any(lamp =>
            lamp == null
            || GlassLamps.Find(lamp.Kind) == null
            || !float.IsFinite(lamp.X)
            || !float.IsFinite(lamp.Z)
            || !float.IsFinite(lamp.Yaw)
            || Math.Abs(lamp.Yaw) > 100
            || !ValleyBounds.Contains(lamp.X, lamp.Z)
        )
        || (data.State == GameState.GlassmakerShop && !World.IsGlassmaker(data.Nearby));

    private static bool HasInvalidPlaygroundState(SaveData data) =>
        data.Playground.Stage is < 0 or > PlaygroundPlans.Trips;

    /// <summary>The progress of the railway, 0 to 6 deliveries.</summary>
    private static bool HasInvalidRailwayState(SaveData data) => data.Railway.Stage is < 0 or > RailwayPlans.Trips;

    /// <summary>The progress of the zoo, 0 to 6 deliveries.</summary>
    private static bool HasInvalidZooState(SaveData data) => data.Zoo.Stage is < 0 or > ZooPlans.Trips;

    /// <summary>A finished house whose resident has not yet been given glasses: the order that follows the tenth task.</summary>
    internal static bool IsGlassOrder(SaveData data, int house) =>
        house is >= 0 and < 4
        && data.Village.HouseLevels is { Length: 4 } levels
        && levels[house] == 10
        && data.Village.Glazed is { Length: 4 } glazed
        && !glazed[house];

    /// <summary>A finished house whose resident has glasses but no bread yet: the order that follows the housewarming.</summary>
    internal static bool IsBreadOrder(SaveData data, int house) =>
        house is >= 0 and < 4
        && data.Village.HouseLevels is { Length: 4 } levels
        && levels[house] == 10
        && data.Village.Glazed is { Length: 4 } glazed
        && glazed[house]
        && data.Village.Baked is { Length: 4 } baked
        && !baked[house];

    /// <summary>The bread stock is within the yard, and only a house that has glasses can have been given bread.</summary>
    private static bool HasInvalidBread(SaveData data) =>
        data.Buildings.BreadStock is < 0 or > Works.Capacity
        || data.Village.Baked == null
        || data.Village.Baked.Length != 4
        || data.Village.Glazed == null
        || data.Village.Glazed.Length != 4
        || data.Village.HouseLevels == null
        || data.Village.HouseLevels.Length != 4
        || Enumerable
            .Range(0, 4)
            .Any(house =>
                data.Village.Baked[house] && (!data.Village.Glazed[house] || data.Village.HouseLevels[house] < 10)
            );

    /// <summary>The finished mill keeps up to a yard of flour; one that is not finished grinds none.</summary>
    private static bool HasInvalidFlour(SaveData data) =>
        data.Buildings.FlourStock is < 0 or > FlourMill.Capacity
        || (data.Buildings.FlourStock > 0 && !MillFinished(data));

    internal static bool MillFinished(SaveData data) =>
        data.Buildings.Stages is { Length: BuildPlans.Count } stages && stages[BuildPlans.Mill] >= BuildPlans.Trips;

    /// <summary>The trail on the wheels is the plain one or a stamp that was bought.</summary>
    private static bool HasInvalidTrail(SaveData data) =>
        !CarTrail.IsKnown(data.Vehicle.Trail)
        || (
            data.Vehicle.Trail != CarTrail.Plain.Id
            && !data.Economy.Owned.Contains(new CarReward(data.Vehicle.Trail, false, false, true))
        );

    /// <summary>The found friends are numbers of the friends that exist, each listed once.</summary>
    private static bool HasInvalidHidden(SaveData data) =>
        data.Hidden.Found == null
        || data.Hidden.Found.Length > HiddenFriends.Total
        || data.Hidden.Found.Any(index => index < 0 || index >= HiddenFriends.Total)
        || data.Hidden.Found.Distinct().Count() != data.Hidden.Found.Length;

    /// <summary>The glass stock is within the yard, and only a finished house can have been given glasses.</summary>
    private static bool HasInvalidGlass(SaveData data) =>
        data.Buildings.GlassStock is < 0 or > Works.Capacity
        || data.Village.Glazed == null
        || data.Village.Glazed.Length != 4
        || data.Village.HouseLevels == null
        || data.Village.HouseLevels.Length != 4
        || Enumerable.Range(0, 4).Any(house => data.Village.Glazed[house] && data.Village.HouseLevels[house] < 10);

    /// <summary>The task of a house's next improvement in a saved valley; null for a finished house or damaged levels.</summary>
    internal static VillageTaskKind? SavedTask(SaveData data, int house) =>
        data.Seed > 0
        && data.Village.HouseLevels is { Length: 4 } levels
        && house is >= 0 and < 4
        && levels[house] is >= 0 and < 10
            ? Village.CreateTasks(data.Seed, house)[levels[house]]
            : null;
}
