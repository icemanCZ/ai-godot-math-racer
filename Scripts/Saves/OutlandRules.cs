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
/// The rules of <see cref="SaveRules"/> about what lies beyond the old valley: the post, the lighthouse, the dragon,
/// the balloon, the tracks, the sheep, the rally, the map, the shells, the ferry, the castle, the great railway, the ship,
/// the traffic park and the collection yard. A card of stamps can be begun again (<see cref="StampCard"/>): its
/// stamps and the stamps it ever earned hold together by <see cref="StampCard.Valid"/>, and what a rule below allows
/// "only with a full card" it allows with a card that was full once (<see cref="StampCard.WasFull"/>).
/// </summary>
internal static class OutlandRules
{
    /// <summary>
    /// The post: a count of letters for each of the four keepers, at most one letter or one reply on its way (to a keeper,
    /// or to one of the four houses), the postman's and the keepers' panels with their own characters, and a question at a
    /// keeper only for the letter that is carried there, or for the lighthouse's trip.
    /// </summary>
    internal static bool HasInvalidPost(SaveData data)
    {
        var post = data.Post;
        if (
            post.Delivered is not { Length: Post.Keepers }
            || post.Delivered.Any(count => count is < 0 or > Post.Limit)
            || post.Carrying is < -1 or >= Post.Keepers
            || post.Reply is < -1 or >= 4
            || (post.Carrying >= 0 && post.Reply >= 0)
            || (data.State == GameState.PostStatus && !World.IsPostman(data.Nearby))
            || (data.State == GameState.KeeperStatus && !World.IsBorderKeeper(data.Nearby))
            || (World.IsPostman(data.Nearby) && (data.State == GameState.Challenge || data.Quiz.Handover))
            || (World.IsBorderKeeper(data.Nearby) && data.Quiz.Handover)
        )
            return true;
        if (data.State != GameState.Challenge || !World.IsBorderKeeper(data.Nearby))
            return false;
        // The question of the letter, the one before the lighthouse's trip, or the stone's loading question.
        bool letter = data.Quiz.Departure == 0 && post.Carrying == (int)World.BorderOf(data.Nearby);
        bool lighthouse =
            data.Nearby == World.FirstBorderKeeperId && (Game.Departure)data.Quiz.Departure == Game.Departure.Lighthouse
            || TripRules.AsksForLighthouse(data);
        // The question before the shepherd's sheep go into his fold.
        bool sheep = data.Nearby == World.ShepherdId && (Game.Departure)data.Quiz.Departure == Game.Departure.Sheep;
        return !letter && !lighthouse && !sheep && !AsksAsGuest(data);
    }

    /// <summary>The lighthouse has 0 to 8 deliveries, begun only after the first letter to the keeper of the sea.</summary>
    internal static bool HasInvalidLighthouse(SaveData data) =>
        data.Lighthouse.Stage is < 0 or > LighthousePlans.Trips
        || (data.Lighthouse.Stage > 0 && data.Post.Delivered is { Length: > 0 } delivered && delivered[0] == 0)
        || (data.State == GameState.LighthouseStatus && data.Nearby != World.FirstBorderKeeperId);

    /// <summary>
    /// The dragon's nest has 0 to 6 deliveries, his riddle 0 to 3 answers, given only once the nest is finished, and the
    /// player has flown on him only after the egg has hatched. His panel is his own, and a question he asks is the one
    /// before a trip, the loading question at the mountain slope or one of the riddle.
    /// </summary>
    internal static bool HasInvalidDragon(SaveData data)
    {
        var dragon = data.Dragon;
        if (
            dragon.Stage is < 0 or > DragonPlans.Trips
            || dragon.Riddle is < 0 or > DragonPlans.Riddles
            || (dragon.Riddle > 0 && dragon.Stage < DragonPlans.Trips)
            || (dragon.Flown && dragon.Riddle < DragonPlans.Riddles)
            || (data.State == GameState.DragonStatus && !World.IsDragon(data.Nearby))
        )
            return true;
        if (!World.IsDragon(data.Nearby))
            return false;
        if (data.Quiz.Handover || data.Quiz.Challenge is DeliveryChallenge)
            return true;
        if (data.State != GameState.Challenge)
            return data.State is not (GameState.Exploring or GameState.DragonStatus);
        // The question before a trip, the loading question at the slope, or an answer of the riddle.
        bool departure = (Game.Departure)data.Quiz.Departure == Game.Departure.Dragon;
        bool riddle =
            data.Quiz.Departure == 0
            && data.Quiz.Challenge is not LoadChallenge
            && dragon.Stage == DragonPlans.Trips
            && dragon.Riddle < DragonPlans.Riddles
            && data.Task.Trip is not { Kind: TripKinds.Dragon };
        return !departure && !riddle && !TripRules.AsksForDragon(data);
    }

    /// <summary>
    /// The balloon station: a count of flights within the limit and no more stars than its flights had, the
    /// balloonist's panel only beside her, and her one question, the one before a take-off, which hands nothing over.
    /// </summary>
    internal static bool HasInvalidBalloon(SaveData data)
    {
        var balloon = data.Balloon;
        if (
            balloon.Flights is < 0 or > BalloonPlans.FlightLimit
            || balloon.Stars < 0
            || balloon.Stars > (long)balloon.Flights * BalloonFlight.Stars
            || (data.State == GameState.BalloonStatus && !World.IsBalloonist(data.Nearby))
        )
            return true;
        if (!World.IsBalloonist(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge or LoadChallenge
            || data.State is not (GameState.Exploring or GameState.BalloonStatus or GameState.Challenge)
            || (data.State == GameState.Challenge && data.Quiz.Departure != 0);
    }

    /// <summary>
    /// The book of tracks: no more animals found than it has, none before the keeper sent the player out, her book's
    /// panel only at the keeper of the forest, and the animal at the end of a trail asks only the question that coaxes
    /// it out, while a trail is followed, and shows only the coins it paid.
    /// </summary>
    internal static bool HasInvalidTracking(SaveData data)
    {
        var tracking = data.Tracking;
        int forester = World.FirstBorderKeeperId + (int)Border.Forest;
        if (
            tracking.Found is < 0 or > TrackingPlans.Animals
            || (tracking.Found > 0 && !tracking.Started)
            || (
                tracking.Started
                && data.Post.Delivered is { Length: > (int)Border.Forest } delivered
                && delivered[(int)Border.Forest] == 0
            )
            || (data.State == GameState.TrackingStatus && data.Nearby != forester)
        )
            return true;
        if (!World.IsTrackingAnimal(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge or LoadChallenge
            || data.State is not (GameState.Exploring or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && (data.Quiz.Departure != 0 || !tracking.Started || tracking.Found >= TrackingPlans.Animals)
            )
            || (data.State == GameState.Reward && tracking.Found == 0);
    }

    /// <summary>
    /// The shepherd's sheep: known numbers, each at most once and never both at home and found, none of either before
    /// he sent the player out, and his fold's panel only at the shepherd.
    /// </summary>
    internal static bool HasInvalidSheep(SaveData data)
    {
        var sheep = data.Sheep;
        var all = sheep.Home.Concat(sheep.Following).ToArray();
        return all.Any(number => number is < 0 or >= SheepPlans.Sheep)
            || all.Distinct().Count() != all.Length
            || (!sheep.Started && all.Length > 0)
            || (data.State == GameState.ShepherdStatus && data.Nearby != World.ShepherdId);
    }

    /// <summary>
    /// The rally: a best time for each of its four stages, none longer than an hour, none before the post brought the
    /// ferrywoman her first letter, and her card's panel only at the ferrywoman.
    /// </summary>
    internal static bool HasInvalidRally(SaveData data)
    {
        var best = data.Rally.Best;
        return best.Length != RallyPlans.Stages
            || best.Any(tenths => tenths is < 0 or > RallyPlans.LongestTenths)
            || (
                best.Any(tenths => tenths > 0)
                && data.Post.Delivered is { Length: > (int)Border.River } delivered
                && delivered[(int)Border.River] == 0
            )
            || (data.State == GameState.RallyStatus && data.Nearby != World.FerrywomanId);
    }

    /// <summary>
    /// The owl's map: known wonders, each seen and written in at most once, written in only once seen and once she has
    /// shown her map, her arrows only to a wonder not yet seen, her panel only beside her, and her one question, the one
    /// before the wonders seen go into her map.
    /// </summary>
    internal static bool HasInvalidExplorer(SaveData data)
    {
        var map = data.Explorer;
        if (
            map.Spotted.Concat(map.Recorded).Any(kind => kind is < 0 or >= ExplorerPlans.Landmarks)
            || map.Spotted.Distinct().Count() != map.Spotted.Length
            || map.Recorded.Distinct().Count() != map.Recorded.Length
            || map.Recorded.Any(kind => !map.Spotted.Contains(kind))
            || (!map.Started && map.Recorded.Length > 0)
            || map.Guided < -1
            || map.Guided >= ExplorerPlans.Landmarks
            || (map.Guided >= 0 && map.Spotted.Contains(map.Guided))
            || (data.State == GameState.ExplorerStatus && !World.IsCartographer(data.Nearby))
        )
            return true;
        if (!World.IsCartographer(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge or LoadChallenge
            || data.State
                is not (GameState.Exploring or GameState.ExplorerStatus or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && (Game.Departure)data.Quiz.Departure != Game.Departure.Explorer
                && !AsksAsGuest(data)
            );
    }

    /// <summary>
    /// The shells: a tide that is not negative, each of its shells picked up at most once, and a count that is not
    /// negative for each of the kinds.
    /// </summary>
    internal static bool HasInvalidShells(SaveData data)
    {
        var shells = data.Shells;
        return shells.Tide < 0
            || shells.Picked.Any(shell => shell is < 0 or >= ShellPlans.PerTide)
            || shells.Picked.Distinct().Count() != shells.Picked.Length
            || shells.Kinds.Length != ShellPlans.Kinds
            || shells.Kinds.Any(count => count is < 0 or > ShellPlans.MostOfAKind);
    }

    /// <summary>
    /// The ferry: a landing of 0 to 5 deliveries, crossings that are not negative, each bird of the last crossing seen at
    /// most once and none before the first crossing, a count that is not negative for each kind and that holds the birds
    /// of the crossing seen, the heron's panel only beside her, and her questions only those before a trailer trip for the
    /// landing, before the goods missing for it, or before a crossing.
    /// </summary>
    internal static bool HasInvalidFerry(SaveData data)
    {
        var ferry = data.Ferry;
        if (
            ferry.Stage is < 0 or > FerryPlans.Trips
            || ferry.Visit is < 0 or > FerryPlans.MostVisits
            || ferry.Spotted.Any(bird => bird is < 0 or >= FerryPlans.PerVisit)
            || ferry.Spotted.Distinct().Count() != ferry.Spotted.Length
            || (ferry.Visit == 0 && ferry.Spotted.Length > 0)
            || (ferry.Visit > 0 && ferry.Stage < FerryPlans.Trips)
            || ferry.Kinds.Length != FerryPlans.Kinds
            || ferry.Kinds.Any(count => count is < 0 or > FerryPlans.MostOfAKind)
            || ferry.Kinds.Sum(count => (long)count) < ferry.Spotted.Length
            || (data.State == GameState.FerryStatus && !World.IsBirdwatcher(data.Nearby))
        )
            return true;
        if (!World.IsBirdwatcher(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge
            || data.State
                is not (GameState.Exploring or GameState.FerryStatus or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && data.Quiz.Departure != 0
                && (Game.Departure)data.Quiz.Departure
                    is not (Game.Departure.Ferry or Game.Departure.FerrySail or Game.Departure.Missing)
            );
    }

    /// <summary>
    /// The castle: 0 to 16 deliveries, beacons of known borders and guests of known chairs, each at most once and none
    /// before the castle stands, the feast only with a guest at the table, the princess's panel only beside her, and her
    /// questions only those before a trailer trip, before the goods missing for it, or the stone's loading question.
    /// </summary>
    internal static bool HasInvalidCastle(SaveData data)
    {
        var castle = data.Castle;
        if (
            castle.Stage is < 0 or > CastlePlans.Trips
            || castle.Beacons.Any(border => border is < 0 or >= CastlePlans.Beacons)
            || castle.Beacons.Distinct().Count() != castle.Beacons.Length
            || castle.Guests.Any(chair => chair is < 0 or >= CastlePlans.Guests)
            || castle.Guests.Distinct().Count() != castle.Guests.Length
            || (castle.Stage < CastlePlans.Trips && (castle.Beacons.Length > 0 || castle.Guests.Length > 0))
            || (castle.Feast && castle.Guests.Length == 0)
            || (data.State == GameState.CastleStatus && !World.IsCastellan(data.Nearby))
        )
            return true;
        if (!World.IsCastellan(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge
            || data.State
                is not (GameState.Exploring or GameState.CastleStatus or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && data.Quiz.Departure != 0
                && (Game.Departure)data.Quiz.Departure is not (Game.Departure.Castle or Game.Departure.Missing)
            );
    }

    /// <summary>
    /// The great line: 0 to 17 deliveries and 0 to 4 rails in the forge, none before the third stretch of the first arm
    /// wants them, the driver's panel only beside him, and his questions only those before a trailer trip or a ride, before
    /// the goods missing for it, or the loading question of the rails.
    /// </summary>
    internal static bool HasInvalidMainLine(SaveData data)
    {
        var line = data.MainLine;
        if (
            line.Stage is < 0 or > MainLinePlans.Trips
            || line.Rails is < 0 or > MainLinePlans.RailCapacity
            || (line.Rails > 0 && line.Stage < MainLinePlans.RailStep(0))
            || (data.State == GameState.MainLineStatus && !World.IsEngineer(data.Nearby))
        )
            return true;
        if (!World.IsEngineer(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge
            || data.State
                is not (GameState.Exploring or GameState.MainLineStatus or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && data.Quiz.Departure != 0
                && (Game.Departure)data.Quiz.Departure
                    is not (Game.Departure.MainLine or Game.Departure.MainLineRide or Game.Departure.Missing)
            );
    }

    /// <summary>
    /// The ship: 0 to 14 deliveries, the anchor forged only while it is the next delivery, voyages only once the ship
    /// floats, a count for each kind of treasure and no more treasures than two a voyage, the captain's panel only beside
    /// him, and his questions only those before a trailer trip or a voyage, a turtle's on the island, before the goods
    /// missing for a delivery, or the loading question of the anchor.
    /// </summary>
    internal static bool HasInvalidShip(SaveData data)
    {
        var ship = data.Ship;
        if (
            ship.Stage is < 0 or > ShipPlans.Trips
            || (ship.Anchor && ship.Stage != ShipPlans.AnchorStep)
            || ship.Voyage < 0
            || (ship.Voyage > 0 && ship.Stage < ShipPlans.Trips)
            || ship.Kinds.Length != ShipPlans.Kinds
            || ship.Kinds.Any(count => count is < 0 or > ShipPlans.MostOfAKind)
            || ship.Kinds.Sum(count => (long)count) > (long)ship.Voyage * ShipPlans.PerVoyage
            || (data.State == GameState.ShipStatus && !World.IsCaptain(data.Nearby))
        )
            return true;
        if (!World.IsCaptain(data.Nearby))
            return false;
        return data.Quiz.Handover
            || data.Quiz.Challenge is DeliveryChallenge
            || data.State
                is not (GameState.Exploring or GameState.ShipStatus or GameState.Challenge or GameState.Reward)
            || (
                data.State == GameState.Challenge
                && data.Quiz.Departure != 0
                && (Game.Departure)data.Quiz.Departure
                    is not (
                        Game.Departure.Ship
                        or Game.Departure.ShipSail
                        or Game.Departure.ShipTurtle
                        or Game.Departure.Missing
                    )
            );
    }

    /// <summary>
    /// The traffic park: a stamp for each lesson, each one only after the stamps of all the lessons before it, the
    /// warden's panel only beside him, and no question of his, for he asks none.
    /// </summary>
    internal static bool HasInvalidTrafficPark(SaveData data)
    {
        var stamps = data.TrafficPark.Stamps;
        if (
            stamps.Length != TrafficParkPlans.Lessons
            || !StampCard.Valid(stamps, data.TrafficPark.Earned)
            || (data.State == GameState.TrafficParkStatus && !World.IsTrafficWarden(data.Nearby))
        )
            return true;
        return World.IsTrafficWarden(data.Nearby)
            && data.State is not (GameState.Exploring or GameState.TrafficParkStatus);
    }

    /// <summary>
    /// The collection yard: a value for each pile, the first try only of a pile that went in, a pile of the second row
    /// only once the first row's piles are all in, the cup only with every pile in, the raccoon's panel only beside him,
    /// and no question of his, for he asks none.
    /// </summary>
    internal static bool HasInvalidRecycling(SaveData data)
    {
        var save = data.Recycling;
        var cleared = save.Cleared;
        if (
            cleared.Length != RecyclingPlans.Piles
            || save.FirstTry.Length != RecyclingPlans.Piles
            || Enumerable.Range(0, RecyclingPlans.Piles).Any(pile => save.FirstTry[pile] && !cleared[pile])
            || cleared.Skip(RecyclingPlans.RowOnePiles).Any(pile => pile)
                && !cleared.Take(RecyclingPlans.RowOnePiles).All(pile => pile)
            || save.Cup && !cleared.All(pile => pile)
            || (data.State == GameState.RecyclingStatus && !World.IsRecycler(data.Nearby))
        )
            return true;
        return World.IsRecycler(data.Nearby) && data.State is not (GameState.Exploring or GameState.RecyclingStatus);
    }

    /// <summary>
    /// The clock plaza: a stamp for each lesson, each only after the one before it, a stopped clock going again only
    /// once the five lessons before the stopped clocks have their stamps, the stamp of the stopped clocks exactly when
    /// all four go, the cat's panel only beside him, and no question of his, for he asks none.
    /// </summary>
    internal static bool HasInvalidClockTower(SaveData data)
    {
        var save = data.ClockTower;
        var stamps = save.Stamps;
        var going = save.Fixed;
        int stopped = (int)ClockLessonKind.Stopped;
        if (
            stamps.Length != ClockPlans.Lessons
            || going.Length != ClockPlans.Clocks
            || !StampCard.Valid(stamps, data.ClockTower.Earned)
            || going.Any(clock => clock) && !stamps.Take(stopped).All(stamp => stamp)
            || stamps[stopped] != going.All(clock => clock)
            || (data.State == GameState.ClockStatus && !World.IsClockmaker(data.Nearby))
        )
            return true;
        return World.IsClockmaker(data.Nearby) && data.State is not (GameState.Exploring or GameState.ClockStatus);
    }

    /// <summary>
    /// The rescue station: a stamp for each lesson, each only after the one before it, the beacon only with a full card,
    /// the St. Bernard's panel only beside him, and no question of his, for he asks none.
    /// </summary>
    internal static bool HasInvalidRescue(SaveData data)
    {
        var stamps = data.Rescue.Stamps;
        if (
            stamps.Length != RescuePlans.Lessons
            || !StampCard.Valid(stamps, data.Rescue.Earned)
            || data.Rescue.Beacon && !StampCard.WasFull(stamps, data.Rescue.Earned)
            || (data.State == GameState.RescueStatus && !World.IsRescuer(data.Nearby))
        )
            return true;
        return World.IsRescuer(data.Nearby) && data.State is not (GameState.Exploring or GameState.RescueStatus);
    }

    /// <summary>
    /// The shape yard: a stamp for each lesson, each only after the one before it, a board of nine cells of at most five
    /// known pieces that is built on only with a full card, the giraffe's panel only beside her, and no question of hers.
    /// </summary>
    internal static bool HasInvalidShapes(SaveData data)
    {
        var stamps = data.Shapes.Stamps;
        var board = data.Shapes.Board;
        if (
            stamps.Length != ShapePlans.Lessons
            || !StampCard.Valid(stamps, data.Shapes.Earned)
            || !ShapeBoard.ValidCodes(board)
            || board.Any(cell => cell.Length > 0) && !StampCard.WasFull(stamps, data.Shapes.Earned)
            || (data.State == GameState.ShapesStatus && !World.IsCrane(data.Nearby))
        )
            return true;
        return World.IsCrane(data.Nearby) && data.State is not (GameState.Exploring or GameState.ShapesStatus);
    }

    /// <summary>
    /// The ants' meadow for two: a stamp for each lesson, each only after the one before it, the ants' panel only beside
    /// them, and no question of theirs.
    /// </summary>
    internal static bool HasInvalidDuo(SaveData data)
    {
        var stamps = data.Duo.Stamps;
        if (
            stamps.Length != DuoPlans.Lessons
            || !StampCard.Valid(stamps, data.Duo.Earned)
            || (data.State == GameState.DuoStatus && !World.IsAnts(data.Nearby))
        )
            return true;
        return World.IsAnts(data.Nearby) && data.State is not (GameState.Exploring or GameState.DuoStatus);
    }

    /// <summary>
    /// The football pitch for two: no fewer than no matches, a last result only after a match and then one that a match
    /// to five can end with, the referee's panel only beside him, and no question of his in a save.
    /// </summary>
    internal static bool HasInvalidFootball(SaveData data)
    {
        var football = data.Football;
        if (
            football.Matches < 0
            || (
                football.Matches == 0
                    ? football.LastFirst != 0 || football.LastSecond != 0
                    : !FootballRules.ValidResult(football.LastFirst, football.LastSecond)
            )
            || (data.State == GameState.FootballStatus && !World.IsReferee(data.Nearby))
        )
            return true;
        return World.IsReferee(data.Nearby) && data.State is not (GameState.Exploring or GameState.FootballStatus);
    }

    /// <summary>
    /// The garden maze for two: a stamp for each garden, each only after the one before it, free gardens only with a full
    /// card, the gardener's panel only beside him, and no question of his.
    /// </summary>
    internal static bool HasInvalidMaze(SaveData data)
    {
        var maze = data.Maze;
        var stamps = maze.Stamps;
        if (
            stamps.Length != MazePlans.Gardens
            || !StampCard.Valid(stamps, data.Maze.Earned)
            || maze.Free < 0
            || maze.Free > 0 && !StampCard.WasFull(stamps, maze.Earned)
            || (data.State == GameState.MazeStatus && !World.IsMazeGardener(data.Nearby))
        )
            return true;
        return World.IsMazeGardener(data.Nearby) && data.State is not (GameState.Exploring or GameState.MazeStatus);
    }

    /// <summary>
    /// The garden and market: a stamp for each lesson, each only after the one before it; koruny in the wallet, beds sown in
    /// the free garden and decorations of the child's stall only with a full book; five counts of coins from 0 to
    /// <see cref="MarketPlans.MaxCoins"/>, six beds of the known stages, three decorations; the hamster's panel only beside
    /// her, and no question of hers.
    /// </summary>
    internal static bool HasInvalidMarket(SaveData data)
    {
        var market = data.Market;
        var stamps = market.Stamps;
        if (
            stamps.Length != MarketPlans.Lessons
            || !StampCard.Valid(stamps, data.Market.Earned)
            || !Coins.Valid(market.Wallet)
            || market.Beds.Length != MarketPlans.Beds
            || market.Beds.Any(stage => stage is < MarketPlans.BedEmpty or > MarketPlans.BedRipe)
            || market.Decor.Length != MarketPlans.Decors
            || !StampCard.WasFull(stamps, market.Earned)
                && (market.Wallet.Any(n => n > 0) || market.Beds.Any(stage => stage > 0) || market.Decor.Any(d => d))
            || (data.State == GameState.MarketStatus && !World.IsGrocer(data.Nearby))
        )
            return true;
        return World.IsGrocer(data.Nearby) && data.State is not (GameState.Exploring or GameState.MarketStatus);
    }

    /// <summary>
    /// The dance meadow: a stamp for each lesson, each only after the one before it; the strip of the free dance only with
    /// a full card, of at most <see cref="DancePlans.FreeCards"/> cards that are each forward, heart or pencil; the
    /// dancer's panel only beside her, and no question of hers.
    /// </summary>
    internal static bool HasInvalidDance(SaveData data)
    {
        var dance = data.Dance;
        var stamps = dance.Stamps;
        if (
            stamps.Length != DancePlans.Lessons
            || !StampCard.Valid(stamps, data.Dance.Earned)
            || dance.Program.Length > DancePlans.FreeCards
            || dance.Program.Any(card => card is < (int)DanceCard.Forward or > (int)DanceCard.Pencil)
            || !StampCard.WasFull(stamps, dance.Earned) && dance.Program.Length > 0
            || (data.State == GameState.DanceStatus && !World.IsDancer(data.Nearby))
        )
            return true;
        return World.IsDancer(data.Nearby) && data.State is not (GameState.Exploring or GameState.DanceStatus);
    }

    /// <summary>
    /// The wheel of the year: a stamp for each lesson, each only after the one before it; a season of the valley other
    /// than the summer only with a full calendar; the dormouse's panel only beside her, and no question of hers.
    /// </summary>
    internal static bool HasInvalidSeasons(SaveData data)
    {
        var seasons = data.Seasons;
        var stamps = seasons.Stamps;
        if (
            stamps.Length != SeasonsPlans.Lessons
            || !StampCard.Valid(stamps, data.Seasons.Earned)
            || seasons.Valley is < (int)ValleySeason.Summer or > (int)ValleySeason.Winter
            || !StampCard.WasFull(stamps, seasons.Earned) && seasons.Valley != (int)ValleySeason.Summer
            || (data.State == GameState.SeasonsStatus && !World.IsDormouse(data.Nearby))
        )
            return true;
        return World.IsDormouse(data.Nearby) && data.State is not (GameState.Exploring or GameState.SeasonsStatus);
    }

    /// <summary>
    /// The music glade: a note for each lesson, each only after the one before it; a known song of the road, another than
    /// the first only with a full card; the blackbird's panel only beside him, and no question of his.
    /// </summary>
    internal static bool HasInvalidMusic(SaveData data)
    {
        var music = data.Music;
        if (
            music.Stamps.Length != MusicPlans.Lessons
            || !StampCard.Valid(music.Stamps, music.Earned)
            || !Enum.IsDefined((MusicSong)music.RoadSong)
            || !StampCard.WasFull(music.Stamps, music.Earned) && music.RoadSong != (int)MusicPlans.FirstRoadSong
            || (data.State == GameState.MusicStatus && !World.IsBandmaster(data.Nearby))
        )
            return true;
        return World.IsBandmaster(data.Nearby) && data.State is not (GameState.Exploring or GameState.MusicStatus);
    }

    /// <summary>
    /// The ice-cream parlour: no count below nothing, no more guests than there are, giant cones, guests and rushes
    /// only among the customers served; Kornel's panel only beside him, and no question of a customer, as the shift
    /// is never saved.
    /// </summary>
    internal static bool HasInvalidIceCream(SaveData data)
    {
        var ice = data.IceCream;
        if (
            ice.Served < 0
            || ice.Shifts < 0
            || ice.BestFever < 0
            || ice.Dragons < 0
            || (ice.Guests & ~IceCreamRules.AllGuestBits) != 0
            || ice.Dragons > ice.Served
            || ice.BestFever > ice.Served
            || System.Numerics.BitOperations.PopCount((uint)ice.Guests) > ice.Served
            || ice.AllBorders && ice.Served < 4
            || (data.State == GameState.IceCreamStatus && !World.IsIceCreamMan(data.Nearby))
            || data.Quiz.Departure == (int)Game.Departure.IceCream
        )
            return true;
        return World.IsIceCreamMan(data.Nearby)
            && data.State is not (GameState.Exploring or GameState.IceCreamStatus);
    }

    /// <summary>
    /// A guest of the castle's feast asks the question at home before getting on the trailer's bench: a question that is
    /// not of the loading kind, while the trailer of that guest's trip stands empty.
    /// </summary>
    internal static bool AsksAsGuest(SaveData data) =>
        data.State == GameState.Challenge
        && data.Quiz.Departure == 0
        && data.Quiz.Challenge is not (LoadChallenge or DeliveryChallenge)
        && !data.Quiz.Handover
        && data.Task.Trip is { Kind: TripKinds.CastleGuest, Loaded: false } trip
        && trip.Index is >= 0 and < CastlePlans.Guests
        && World.CastleGuestId(trip.Index) == data.Nearby;
}
