using MathRacer.Buildings;
using MathRacer.Settlement;

namespace MathRacer.Characters;

/// <summary>
/// The IDs under which characters are stored in saved games. This is the only place that holds the numbers; every
/// other name for an ID (<c>World.FarmerId</c>, <c>Game.BanditActorId</c>…) is an alias of one of these.
/// A saved game stores only the ID, so an ID is never renumbered, reused for another character, or moved to another
/// kind of character. A new kind of character takes the next free number at the end. <c>contract-checks</c> holds
/// the numbers and the role of every ID, and <c>World.Register</c> refuses an ID that is already taken.
/// </summary>
internal static class ActorIds
{
    /// <summary>The roadside friends use their array index. Saves from before there were ten reserved 0–29.</summary>
    public const int FirstRoadside = 0;

    /// <summary>The four village residents, by house.</summary>
    public const int FirstResident = 30;

    public const int Farmer = 34;
    public const int Gardener = 35;
    public const int GemCollector = 36;
    public const int Toymaker = 37;

    /// <summary>The three shop owners, by shop.</summary>
    public const int FirstTrader = 38;

    public const int Witch = 41;
    public const int Sorcerer = 42;

    /// <summary>The bandit representative. Game restores it together with its encounter; World does not register it.</summary>
    public const int Bandit = 43;

    /// <summary>The beaver, who builds the bridge.</summary>
    public const int Beaver = 44;

    /// <summary>The workers of the sawmill, the brickworks and the gravel works.</summary>
    public const int FirstWorks = 45;

    public const int LastWorks = FirstWorks + WorksCatalog.Count - 1;

    /// <summary>The builders of the mill, the tower and the jetty (the bridge's builder is the beaver).</summary>
    public const int FirstBuilder = 48;

    public const int LastBuilder = FirstBuilder + BuildPlans.Count - 2;

    /// <summary>The workers at the quarry, the clay pit and the log yard.</summary>
    public const int FirstSource = 51;

    /// <summary>The workers at the second sites: quarry, clay pit, sand pit and log yard.</summary>
    public const int FirstExtraSource = FirstSource + SourceCatalog.Count;

    public const int LastSource = FirstExtraSource + 4 - 1;

    /// <summary>The newcomers of the building plots, by plot.</summary>
    public const int FirstPlotResident = LastSource + 1;

    public const int LastPlotResident = FirstPlotResident + PlotPlans.Count - 1;

    /// <summary>The worker of the glassworks, which a valley gets after everything else (no actor has an ID between).</summary>
    public const int Glassworks = LastPlotResident + 1;

    /// <summary>The worker of the bakery, the fifth works, which a valley with a wheat field gets after the glassworks.</summary>
    public const int Bakery = Glassworks + 1;

    /// <summary>The farmer at the wheat field outside the village, who loads the trailer for the bakery.</summary>
    public const int FieldFarmer = Bakery + 1;

    /// <summary>The keeper of the playground at the edge of the village, which a valley gets after everything else.</summary>
    public const int Playground = FieldFarmer + 1;

    /// <summary>The mayor on the village square, who sells decorations for the town. Every valley has her.</summary>
    public const int Mayor = Playground + 1;

    /// <summary>The glass lamp maker on the village square, who hands out candles and lamps. Every valley has him.</summary>
    public const int Glassmaker = Mayor + 1;

    /// <summary>The stationmaster of the little railway round the playground, which a valley with a playground gets last.</summary>
    public const int Station = Glassmaker + 1;

    /// <summary>The keeper of the zoo at the edge of the village, which a valley with room for it gets after the stationmaster.</summary>
    public const int ZooKeeper = Station + 1;

    /// <summary>The pirate captain on the village square, who sends the player to dig up a treasure. Every valley has her.</summary>
    public const int Treasurer = ZooKeeper + 1;

    /// <summary>The hunter at his pen at the edge of the village, who sends the player out with a net.</summary>
    public const int Hunter = Treasurer + 1;

    /// <summary>
    /// The keepers of the four borders, at the ends of the roads to them, in the order of <c>Border</c>: the sea (the
    /// lighthouse keeper), the mountains, the border river and the forest.
    /// </summary>
    public const int FirstBorderKeeper = Hunter + 1;

    public const int LastBorderKeeper = FirstBorderKeeper + 3;

    /// <summary>The postman on the village square, who sends letters out to the keepers of the borders.</summary>
    public const int Postman = LastBorderKeeper + 1;

    /// <summary>The dragon on his ledge beside the homestead under the mountains, who wants a warm nest for his egg.</summary>
    public const int Dragon = Postman + 1;

    /// <summary>The balloonist of the balloon station beside a road far beyond the village.</summary>
    public const int Balloonist = Dragon + 1;

    /// <summary>
    /// The animal at the end of the forest keeper's trail followed now, coaxed out of its den: one character without a
    /// body of its own that moves on from den to den.
    /// </summary>
    public const int TrackingAnimal = Balloonist + 1;

    /// <summary>The owl, the mapmaker of the valley, at her stand where the road leaves the old valley.</summary>
    public const int Cartographer = TrackingAnimal + 1;

    /// <summary>The heron at the landing of the ferry beside the homestead of the river border, who goes to the bird island.</summary>
    public const int Birdwatcher = Cartographer + 1;

    /// <summary>The lioness princess at the gate of the castle on the hill, who builds it and holds its feast.</summary>
    public const int Castellan = Birdwatcher + 1;

    /// <summary>The badger engine driver at the hub of the great line across the valley, who builds it and drives its train.</summary>
    public const int Engineer = Castellan + 1;

    /// <summary>The walrus captain at the shipyard on the coast, who builds the ship Albatros and sails it to the turtle island.</summary>
    public const int Captain = Engineer + 1;

    /// <summary>The stork warden at the gate of the traffic park, who teaches the rules of the road.</summary>
    public const int TrafficWarden = Captain + 1;

    /// <summary>The raccoon dustman at the gate of the collection yard, who teaches which container each waste goes in.</summary>
    public const int Recycler = TrafficWarden + 1;

    /// <summary>The cat clockmaker beside the way in of the clock plaza, who teaches the hours of the clock.</summary>
    public const int Clockmaker = Recycler + 1;

    /// <summary>The St. Bernard rescuer beside the gate of the rescue station, who teaches how to call for help.</summary>
    public const int Rescuer = Clockmaker + 1;

    /// <summary>The giraffe crane driver behind the board of the shape yard, who teaches the solids and the places.</summary>
    public const int Crane = Rescuer + 1;

    /// <summary>The two ant carriers before the anthill of the meadow for two, who play only with two cars.</summary>
    public const int Ants = Crane + 1;

    /// <summary>The rooster referee by the football pitch for two, who whistles a match only for two cars.</summary>
    public const int Referee = Ants + 1;

    /// <summary>The goat gardener before the garden maze for two, who opens its gates only for two cars.</summary>
    public const int MazeGardener = Referee + 1;

    /// <summary>The hamster stallholder of the garden and market, who gives out the market book.</summary>
    public const int Grocer = MazeGardener + 1;

    /// <summary>The centipede dancer of the dance meadow, who gives out the dance card.</summary>
    public const int Dancer = Grocer + 1;

    /// <summary>The dormouse of the wheel of the year, who gives out the calendar.</summary>
    public const int Dormouse = Dancer + 1;

    /// <summary>The blackbird bandmaster of the music glade, who gives out the card of music.</summary>
    public const int Bandmaster = Dormouse + 1;

    /// <summary>The penguin of the ice-cream parlour, who sends the cart out on its shifts.</summary>
    public const int IceCreamMan = Bandmaster + 1;

    /// <summary>The highest actor ID that a save may name.</summary>
    public const int Last = IceCreamMan;
}
