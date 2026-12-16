using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Settlement;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.Characters;

/// <summary>
/// What a character does when the player meets them. <see cref="Game"/> owns the activity flows;
/// a role picks the flow for its character and describes how the character is presented.
/// </summary>
internal abstract class ActorRole
{
    /// <summary>Icon drawn on the task marker, or "" for the plain question mark.</summary>
    public virtual string Icon => "";

    /// <summary>False when the character manages its own task marker instead of the delivery guides.</summary>
    public virtual bool UsesDeliveryGuide => true;

    /// <summary>Whether the talk prompt appears even without a pending quiz or expedition choice.</summary>
    public virtual bool InvitesTalk(bool expeditionActive) => false;

    /// <summary>
    /// A task only for the game for two (<c>docs/DUO_PLAN.md</c>): its marker is red instead of yellow, and it is shown
    /// only while the screen is divided.
    /// </summary>
    public virtual bool ForTwo => false;

    public virtual void ShowHint(GameUi ui, Character actor) { }

    public abstract void Open(Game game, Character actor);

    /// <summary>Continues after the character's quiz is solved. Returns false to use the roadside reward flow.</summary>
    public virtual bool CompleteQuiz(Game game, Character actor, bool handover) => false;
}

/// <summary>A roadside friend: an opening quiz, then a delivery or apple collection with a car reward.</summary>
internal sealed class RoadsideFriendRole : ActorRole
{
    public static RoadsideFriendRole Instance { get; } = new();

    private RoadsideFriendRole() { }

    public override void Open(Game game, Character actor) => game.OpenRoadsideFriend(actor);
}

/// <summary>A village resident whose house improves with each finished task.</summary>
internal sealed class HouseResidentRole : ActorRole
{
    public int House { get; }

    public HouseResidentRole(int house) => House = house;

    public override string Icon => "person";

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.HouseHint();

    public override void Open(Game game, Character actor) => game.OpenHouse(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        // A handover belongs to the expedition; Game finishes it.
        if (handover)
            return false;
        game.CompleteHouseQuiz(actor);
        return true;
    }
}

/// <summary>A shop owner with repeatable road deliveries.</summary>
internal sealed class TraderRole : ActorRole
{
    public int Index { get; }

    public TraderRole(int index) => Index = index;

    public override string Icon => "hand";

    public override void ShowHint(GameUi ui, Character actor) => ui.TradeHint(actor);

    public override void Open(Game game, Character actor) => game.OpenTrade(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.StartTrade();
        return true;
    }
}

internal sealed class WitchRole : ActorRole
{
    public override string Icon => "cloud";
    public override bool UsesDeliveryGuide => false;

    public override void ShowHint(GameUi ui, Character actor) => ui.WitchHint();

    public override void Open(Game game, Character actor) => game.OpenWeatherChallenge();

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.OfferWeatherChoice();
        return true;
    }
}

internal sealed class SorcererRole : ActorRole
{
    public override string Icon => "sorcerer";
    public override bool UsesDeliveryGuide => false;

    public override void ShowHint(GameUi ui, Character actor) => ui.SorcererHint();

    public override void Open(Game game, Character actor) => game.OpenSorcerer();
}

/// <summary>
/// The character who gives the work for one building: Bóďa the beaver for the bridge, later the miller, the
/// stargazer and the fisherman. They send the trailer with the next delivery and run their own task marker.
/// </summary>
internal sealed class BuilderRole : ActorRole
{
    public int Project { get; }

    public BuilderRole(int project) => Project = project;

    public override string Icon =>
        Project switch
        {
            BuildPlans.Mill => "mill",
            BuildPlans.Tower => "tower",
            BuildPlans.Jetty => "jetty",
            _ => "bridge",
        };
    public override bool UsesDeliveryGuide => false;

    public override void ShowHint(GameUi ui, Character actor) => ui.BuilderHint(Project);

    public override void Open(Game game, Character actor) => game.OpenBuilder(actor);

    /// <summary>A builder's only quiz is the loading question for a raw load that has no worker of its own.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The newcomer of a building plot. Talking to them offers the next delivery of material for their house; once the
/// house is finished they live in it. They send the trailer and run their own task marker, like a builder.
/// </summary>
internal sealed class PlotResidentRole : ActorRole
{
    public HousePlot Plot { get; }

    public PlotResidentRole(HousePlot plot) => Plot = plot;

    public override string Icon => "plot";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.PlotHint(Plot.Complete);

    public override void Open(Game game, Character actor) => game.OpenPlot(actor);

    /// <summary>A newcomer asks no quiz of their own: the loading questions come from the works' workers.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The keeper of the playground. Talking to them offers the next delivery of goods for the yard; once it is finished
/// the children play and she is glad of it. She sends the trailer and runs her own task marker, like a builder.
/// </summary>
internal sealed class PlaygroundRole : ActorRole
{
    public Playground Playground { get; }

    public PlaygroundRole(Playground playground) => Playground = playground;

    public override string Icon => "playground";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.PlaygroundHint();

    public override void Open(Game game, Character actor) => game.OpenPlayground(actor);

    /// <summary>The keeper asks no quiz of her own: the loading questions come from the works' workers.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The stationmaster of the little railway. Talking to them offers the next delivery of goods for the station and the
/// track; once it is finished the train runs and they are glad of it. They send the trailer and run their own task marker.
/// </summary>
internal sealed class StationRole : ActorRole
{
    public Railway Railway { get; }

    public StationRole(Railway railway) => Railway = railway;

    public override string Icon => "railway";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.RailwayHint();

    public override void Open(Game game, Character actor) => game.OpenRailway(actor);

    /// <summary>The stationmaster asks no quiz of their own: the loading questions come from the works' workers.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The keeper of the zoo. Talking to him offers the next delivery of goods for the paths and enclosures; once it is
/// finished the animals are at home and he is glad of it. He sends the trailer and runs his own task marker.
/// </summary>
internal sealed class ZooRole : ActorRole
{
    public Zoo Zoo { get; }

    public ZooRole(Zoo zoo) => Zoo = zoo;

    public override string Icon => "zoo";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.ZooHint();

    public override void Open(Game game, Character actor) => game.OpenZoo(actor);

    /// <summary>The keeper asks no quiz of his own: the loading questions come from the works' workers.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The mayor of the village, who stands on the square and sells decorations for the town for coins. She sends no trip and
/// asks no quiz: talking to her opens her shop.
/// </summary>
internal sealed class MayorRole : ActorRole
{
    public override string Icon => "flag";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.MayorHint();

    public override void Open(Game game, Character actor) => game.OpenMayor(actor);
}

/// <summary>
/// The glass lamp maker on the village square. He sends no trip and asks no quiz: talking to him opens a card for every
/// lamp he blows, and the player takes the ones they like.
/// </summary>
internal sealed class GlassmakerRole : ActorRole
{
    public override string Icon => "lamp";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.GlassmakerHint();

    public override void Open(Game game, Character actor) => game.OpenGlassmaker(actor);
}

/// <summary>
/// The pirate captain on the village square, who sends the player to dig up a treasure. Talking to her opens her panel,
/// where a new hunt begins; the question that opens the chest is asked on her behalf at the digging spot.
/// </summary>
internal sealed class TreasureRole : ActorRole
{
    public override string Icon => "treasure";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.TreasureHint();

    public override void Open(Game game, Character actor) => game.OpenTreasurer(actor);

    /// <summary>The only question of this role is the lock of the chest: solving it opens the chest.</summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.OpenTreasureChest();
        return true;
    }
}

/// <summary>
/// The hunter at his pen at the edge of the village. Talking to him opens his panel, where a hunt begins; he hands over a
/// new net when the old one is lost, and takes the caught animal into the pen. He asks no question.
/// </summary>
internal sealed class HunterRole : ActorRole
{
    public override string Icon => "hunter";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.HunterHint();

    public override void Open(Game game, Character actor) => game.OpenHunter(actor);

    /// <summary>
    /// The hunter asks no quiz of his own: the one before a trip for his hut starts the trip elsewhere, and the loading
    /// questions of the hut come from the works' workers, so nothing is left to do but close the panel.
    /// </summary>
    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.FinishInteraction();
        return true;
    }
}

/// <summary>
/// The worker at the sawmill, brickworks, gravel works or glassworks. They show the stock and, for building trips, load the
/// goods and ask the loading question from afar. Raw-material trips are started by the worker at the source.
/// </summary>
internal sealed class WorksRole : ActorRole
{
    public int Index { get; }

    public WorksRole(int index) => Index = index;

    public override string Icon => WorksCatalog.All[Index].Icon;
    public override bool UsesDeliveryGuide => false;

    public override void ShowHint(GameUi ui, Character actor) => ui.WorksHint(Index);

    public override void Open(Game game, Character actor) => game.OpenWorks(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>
/// The worker at the quarry, the clay pit or the log yard. Talking to them offers the trip that takes the raw
/// material to its works; the loading question follows at once, asked by the worker.
/// </summary>
internal sealed class SourceRole : ActorRole
{
    public HaulLoad Load { get; }

    /// <summary>Position in <see cref="SourceCatalog.All"/>; -1 for the sand pit's worker, whose sand goes to the glassworks.</summary>
    public int Index => SourceCatalog.IndexOf(Load);

    public SourceRole(HaulLoad load) => Load = load;

    public override string Icon => SourceCatalog.IconOf(Load);
    public override bool UsesDeliveryGuide => false;

    public override void ShowHint(GameUi ui, Character actor) => ui.SourceHint(Load);

    public override void Open(Game game, Character actor) => game.OpenSource(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteHaulLoading();
        return true;
    }
}

/// <summary>A resident who fills a village display, one off-road expedition per item.</summary>
internal abstract class CollectorRole : ActorRole
{
    public override string Icon => "basket";

    public override bool InvitesTalk(bool expeditionActive) => !expeditionActive;

    public override void Open(Game game, Character actor) => game.OpenCollector(actor, this);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.StartCollectorExpedition(actor, this);
        return true;
    }

    public abstract int Count(Village village);
    public abstract int Total { get; }

    /// <summary>
    /// First of this collector's slots in <see cref="World.SpecialPickupSpots"/>, which holds the farm,
    /// garden, gem and toy pickups in that order; item n uses slot offset + n.
    /// </summary>
    public abstract int PickupSlotOffset { get; }
    public abstract GameState StatusState { get; }

    /// <summary>Celebration text for a delivered item that does not complete the companion.</summary>
    public abstract string DeliveredMessage { get; }
    public abstract void Restore(Village village, int count);
    public abstract void ShowStatus(
        GameUi ui,
        Village village,
        Character owner,
        Expedition? expedition,
        bool returned = false
    );
}

internal sealed class FarmerRole : CollectorRole
{
    public override void ShowHint(GameUi ui, Character actor) => ui.FarmHint();

    public override int Count(Village village) => village.FarmCount;

    public override int Total => Village.FarmKinds.Length;
    public override int PickupSlotOffset => 0;
    public override GameState StatusState => GameState.FarmStatus;
    public override string DeliveredMessage => "Zvířátko je doma! Děkujeme!";

    public override void Restore(Village village, int count) => village.RestoreFarm(count);

    public override void ShowStatus(
        GameUi ui,
        Village village,
        Character owner,
        Expedition? expedition,
        bool returned = false
    ) => ui.FarmStatus(village, expedition, returned);
}

internal sealed class GardenerRole : CollectorRole
{
    public override void ShowHint(GameUi ui, Character actor) => ui.GardenHint();

    public override int Count(Village village) => village.GardenCount;

    public override int Total => Village.FlowerNames.Length;
    public override int PickupSlotOffset => Village.FarmKinds.Length;
    public override GameState StatusState => GameState.GardenStatus;
    public override string DeliveredMessage => "Nová květina na zahrádce!";

    public override void Restore(Village village, int count) => village.RestoreGarden(count);

    public override void ShowStatus(
        GameUi ui,
        Village village,
        Character owner,
        Expedition? expedition,
        bool returned = false
    ) => ui.GardenStatus(village, expedition, returned);
}

/// <summary>The gem collector's museum or, with <see cref="Toys"/>, the toymaker's playground.</summary>
internal sealed class ExhibitCollectorRole : CollectorRole
{
    public bool Toys { get; }

    public ExhibitCollectorRole(bool toys) => Toys = toys;

    public override void ShowHint(GameUi ui, Character actor) => ui.CollectionHint(Toys);

    public override int Count(Village village) => village.CollectionCount(Toys);

    public override int Total => Village.CollectionNames(Toys).Length;
    public override int PickupSlotOffset =>
        Village.FarmKinds.Length + Village.FlowerNames.Length + (Toys ? Village.GemNames.Length : 0);
    public override GameState StatusState => GameState.CollectionStatus;
    public override string DeliveredMessage => "Nový poklad ve sbírce! Děkujeme!";

    public override void Restore(Village village, int count) => village.RestoreCollection(Toys, count);

    public override void ShowStatus(
        GameUi ui,
        Village village,
        Character owner,
        Expedition? expedition,
        bool returned = false
    ) => ui.CollectionStatus(village, owner, expedition, returned);
}

/// <summary>
/// The keeper of a border, at the end of the road to it. Talking to them shows the stamps they have given; a letter
/// that the player brings for them is handed over with a question, and the lighthouse keeper by the sea also builds the
/// lighthouse. The only quizzes are that handover and, for the lighthouse, the question before a trip and the loading
/// question at the coast quarry, which has no worker of its own.
/// </summary>
internal sealed class BorderKeeperRole : ActorRole
{
    public Valley.Border Border { get; }

    public BorderKeeperRole(Valley.Border border) => Border = border;

    public override string Icon =>
        Border switch
        {
            Valley.Border.Sea => "sea",
            Valley.Border.Mountains => "mountains",
            Valley.Border.River => "river",
            _ => "forest",
        };
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.KeeperHint();

    public override void Open(Game game, Character actor) => game.OpenBorderKeeper(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteKeeperQuiz(actor);
        return true;
    }
}

/// <summary>
/// The dragon under the mountains (<c>docs/DRAGON_PLAN.md</c>). Talking to him shows his nest: the trailer trips that
/// build it, then the riddle that makes him sneeze his fire back, then the flight on his back. His quizzes are the one
/// before a trip, the loading question at the mountain slope, which has no worker of its own, and the riddle.
/// </summary>
internal sealed class DragonRole : ActorRole
{
    public override string Icon => "dragon";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.DragonHint();

    public override void Open(Game game, Character actor) => game.OpenDragon(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteDragonQuiz(actor);
        return true;
    }
}

/// <summary>
/// The balloonist of the balloon station (<c>docs/BALLOON_PLAN.md</c>). Talking to her shows the stars caught so far and
/// the button of a flight; her one quiz heats the air in the envelope before the take-off.
/// </summary>
internal sealed class BalloonistRole : ActorRole
{
    public override string Icon => "balloon";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.BalloonHint();

    public override void Open(Game game, Character actor) => game.OpenBalloonist(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteBalloonQuiz(actor);
        return true;
    }
}

/// <summary>
/// The animal at the end of the forest keeper's trail followed now (<c>docs/TRACKING_PLAN.md</c>), in front of its den.
/// Talking to it asks the question that coaxes it out; then the next trail begins at its den.
/// </summary>
internal sealed class TrackingAnimalRole : ActorRole
{
    public override string Icon => "paw";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.TrackingDenHint();

    public override void Open(Game game, Character actor) => game.OpenTrackingAnimal(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteTrackingQuiz(actor);
        return true;
    }
}

/// <summary>
/// The owl, the mapmaker of the valley (<c>docs/EXPLORER_PLAN.md</c>), at her stand where the road leaves the old valley.
/// Talking to her shows her map of the valley with the wonders found so far; her one quiz writes the wonders the car
/// has seen into the map.
/// </summary>
internal sealed class CartographerRole : ActorRole
{
    public override string Icon => "map";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.CartographerHint();

    public override void Open(Game game, Character actor) => game.OpenCartographer(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteCartographerQuiz(actor);
        return true;
    }
}

/// <summary>
/// The heron at the landing of the ferry (<c>docs/FERRY_PLAN.md</c>), beside the homestead of the river border, and on the
/// bird island while the car is there. Talking to her shows the landing and the punt still to be built, or the atlas of
/// the birds; her one quiz before a trailer trip or a crossing sends the player off.
/// </summary>
internal sealed class BirdwatcherRole : ActorRole
{
    public override string Icon => "binoculars";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.BirdwatcherHint();

    public override void Open(Game game, Character actor) => game.OpenBirdwatcher(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteBirdwatcherQuiz(actor);
        return true;
    }
}

/// <summary>
/// The lioness princess at the gate of the castle on the hill (<c>docs/CASTLE_PLAN.md</c>). Talking to her shows the
/// castle still to be built, the beacons still dark or the guests of the feast; her one quiz before a trailer trip sends
/// the player off, and she asks the loading question of the stone from afar, since its places have no worker.
/// </summary>
internal sealed class CastleRole : ActorRole
{
    public override string Icon => "castle";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.CastellanHint();

    public override void Open(Game game, Character actor) => game.OpenCastellan(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteCastellanQuiz(actor);
        return true;
    }
}

/// <summary>
/// The badger engine driver at the hub of the great line (<c>docs/MAINLINE_PLAN.md</c>). Talking to him shows the line
/// still to be built, the forge and the arms that carry the car; his one quiz before a trailer trip or a ride sends the
/// player off, and he asks the loading question of the rails from afar, since the forge has no worker.
/// </summary>
internal sealed class EngineerRole : ActorRole
{
    public override string Icon => "train";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.EngineerHint();

    public override void Open(Game game, Character actor) => game.OpenEngineer(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteEngineerQuiz(actor);
        return true;
    }
}

/// <summary>
/// The walrus captain at the shipyard on the coast (<c>docs/SHIP_PLAN.md</c>). Talking to him shows the ship still to be
/// built, or once it floats the voyage to the turtle island and the treasures of his cabin; his one quiz before a trailer
/// trip or a voyage sends the player off, and he asks the loading question of the anchor from afar, since the forge has no
/// worker.
/// </summary>
internal sealed class CaptainRole : ActorRole
{
    public override string Icon => "ship";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.CaptainHint();

    public override void Open(Game game, Character actor) => game.OpenCaptain(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.CompleteCaptainQuiz(actor);
        return true;
    }
}

/// <summary>
/// The stork warden at the gate of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>). Talking to him shows the driving
/// licence with a stamp for every lesson and a green check mark that starts it; he asks no question.
/// </summary>
internal sealed class TrafficWardenRole : ActorRole
{
    public override string Icon => "trafficlight";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.TrafficWardenHint();

    public override void Open(Game game, Character actor) => game.OpenTrafficWarden(actor);
}

/// <summary>
/// The raccoon dustman at the gate of the collection yard (<c>docs/RECYCLING_PLAN.md</c>). Talking to him shows the eco
/// card with a stamp for every pile taken to its container and a green check mark that sends the car for the waste; he
/// asks no question.
/// </summary>
internal sealed class RecyclerRole : ActorRole
{
    public override string Icon => "recycle";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.RecyclerHint();

    public override void Open(Game game, Character actor) => game.OpenRecycler(actor);
}

/// <summary>
/// The cat clockmaker beside the way in of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>). Talking to him shows the
/// clockmaker's card with a stamp for every lesson and a green check mark that starts it; he asks no question.
/// </summary>
internal sealed class ClockmakerRole : ActorRole
{
    public override string Icon => "clock";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.ClockmakerHint();

    public override void Open(Game game, Character actor) => game.OpenClockmaker(actor);
}

/// <summary>
/// The St. Bernard rescuer beside the gate of the rescue station (<c>docs/RESCUE_PLAN.md</c>). Talking to him shows the
/// rescue card with a stamp for every lesson and a green check mark that starts it; he asks no question.
/// </summary>
internal sealed class RescuerRole : ActorRole
{
    public override string Icon => "rescue";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.RescuerHint();

    public override void Open(Game game, Character actor) => game.OpenRescuer(actor);
}

/// <summary>
/// The giraffe crane driver behind the board of the shape yard (<c>docs/SHAPES_PLAN.md</c>). Talking to her shows the
/// little builder's card with a stamp for every lesson and a green check mark that starts it; she asks no question.
/// </summary>
internal sealed class CraneRole : ActorRole
{
    public override string Icon => "shapes";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.CraneHint();

    public override void Open(Game game, Character actor) => game.OpenCrane(actor);
}

/// <summary>
/// The two ant carriers before the anthill of the meadow for two (<c>docs/DUO_PLAN.md</c>). Their task is only for the
/// game for two: their marker is red and shows only while the screen is divided (<see cref="ActorRole.ForTwo"/>), and
/// only then do they invite to talk. Talking to them shows the card for two; in the game for one they ask for a second
/// car.
/// </summary>
internal sealed class DuoRole : ActorRole
{
    public override string Icon => "duo";
    public override bool UsesDeliveryGuide => false;
    public override bool ForTwo => true;

    /// <summary>Whether the screen is divided now; the game sets it.</summary>
    internal bool TwoPlaying { get; set; }

    public override bool InvitesTalk(bool expeditionActive) => TwoPlaying;

    public override void ShowHint(GameUi ui, Character actor)
    {
        if (TwoPlaying)
            ui.AntsHint();
    }

    public override void Open(Game game, Character actor) => game.OpenAnts(actor);
}

/// <summary>
/// The rooster referee by the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>). His match is only for the game for
/// two: his marker is red and shows only while the screen is divided (<see cref="ActorRole.ForTwo"/>), and only then
/// does he invite to talk. Talking to him shows the matches played and the whistle for a new one; in the game for one he
/// asks for a second car.
/// </summary>
internal sealed class FootballRole : ActorRole
{
    public override string Icon => "football";
    public override bool UsesDeliveryGuide => false;
    public override bool ForTwo => true;

    /// <summary>Whether the screen is divided now; the game sets it.</summary>
    internal bool TwoPlaying { get; set; }

    public override bool InvitesTalk(bool expeditionActive) => TwoPlaying;

    public override void ShowHint(GameUi ui, Character actor)
    {
        if (TwoPlaying)
            ui.RefereeHint();
    }

    public override void Open(Game game, Character actor) => game.OpenReferee(actor);
}

/// <summary>
/// The goat gardener before the garden maze for two (<c>docs/MAZE_PLAN.md</c>). His garden is only for the game for
/// two: his marker is red and shows only while the screen is divided (<see cref="ActorRole.ForTwo"/>), and only then
/// does he invite to talk. Talking to him shows the card of three gardens; in the game for one he asks for a second
/// car.
/// </summary>
internal sealed class MazeRole : ActorRole
{
    public override string Icon => "maze";
    public override bool UsesDeliveryGuide => false;
    public override bool ForTwo => true;

    /// <summary>Whether the screen is divided now; the game sets it.</summary>
    internal bool TwoPlaying { get; set; }

    public override bool InvitesTalk(bool expeditionActive) => TwoPlaying;

    public override void ShowHint(GameUi ui, Character actor)
    {
        if (TwoPlaying)
            ui.MazeGardenerHint();
    }

    public override void Open(Game game, Character actor) => game.OpenMazeGardener(actor);
}

/// <summary>
/// The hamster stallholder of the garden and market (<c>docs/MARKET_PLAN.md</c>). Talking to her shows the market book
/// with a stamp for every lesson and a green check mark that starts it; while a price or change waits, her panel is the
/// dish with the coins. She asks no question.
/// </summary>
internal sealed class MarketRole : ActorRole
{
    public override string Icon => "market";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.GrocerHint();

    public override void Open(Game game, Character actor) => game.OpenGrocer(actor);
}

/// <summary>
/// The centipede dancer of the dance meadow (<c>docs/DANCE_PLAN.md</c>). Talking to her shows the dance card with a
/// stamp for every lesson and a green check mark that starts it; while the pup waits for its strip of cards, her panel
/// is the strip. She asks no question.
/// </summary>
internal sealed class DanceRole : ActorRole
{
    public override string Icon => "dance";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.DancerHint();

    public override void Open(Game game, Character actor) => game.OpenDancer(actor);
}

/// <summary>
/// The dormouse of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>). Talking to her shows the calendar with a stamp
/// for every lesson and a green check mark that starts it; while the looks of the tree wait to be put in order, her panel
/// is that row, and after the full calendar it chooses the season of the whole valley. She asks no question.
/// </summary>
internal sealed class SeasonsRole : ActorRole
{
    public override string Icon => "seasons";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.DormouseHint();

    public override void Open(Game game, Character actor) => game.OpenDormouse(actor);
}

/// <summary>
/// The blackbird bandmaster Bedřich by the gate of the music glade (<c>docs/MUSIC_PLAN.md</c>). Talking to him opens
/// the card of music: a row of notes for the eight lessons and a green check mark that starts one; after the full card
/// it chooses the song of the singing road. He asks no question.
/// </summary>
internal sealed class MusicRole : ActorRole
{
    public override string Icon => "music";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.BandmasterHint();

    public override void Open(Game game, Character actor) => game.OpenBandmaster(actor);
}

/// <summary>
/// The penguin Kornel in front of his ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>). Talking to him opens the
/// ice-cream card: its eight stamps, a green check mark that sends the cart out on a shift and a clock that starts the
/// rush of ice cream, or ends the shift under way. He asks no question himself; every customer does.
/// </summary>
internal sealed class IceCreamRole : ActorRole
{
    public override string Icon => "icecream";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.IceCreamManHint();

    public override void Open(Game game, Character actor) => game.OpenIceCreamMan(actor);
}

/// <summary>
/// The postman on the village square. Talking to him opens the stamp album and gives out the next letter for a keeper
/// of the borders; he asks no question.
/// </summary>
internal sealed class PostmanRole : ActorRole
{
    public override string Icon => "letter";
    public override bool UsesDeliveryGuide => false;

    public override bool InvitesTalk(bool expeditionActive) => true;

    public override void ShowHint(GameUi ui, Character actor) => ui.PostmanHint();

    public override void Open(Game game, Character actor) => game.OpenPostman(actor);

    public override bool CompleteQuiz(Game game, Character actor, bool handover)
    {
        game.FinishInteraction();
        return true;
    }
}
