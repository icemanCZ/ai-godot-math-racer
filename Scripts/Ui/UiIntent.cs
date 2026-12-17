using MathRacer.Characters;
using MathRacer.Garage;
using MathRacer.Quizzes;
using MathRacer.Saves;

namespace MathRacer.Ui;

/// <summary>
/// What the player asked for with a button or a tap on a panel. <see cref="GameUi"/> raises one of these through its
/// single <c>Intended</c> event and <c>Game.HandleIntent</c> answers it, so a new button is a new case here and a new
/// line in that switch, not a new event wired up in two places. The set is closed: only the types below derive from it.
/// </summary>
internal abstract record UiIntent
{
    private UiIntent() { }

    // The title screen and the pause menu.
    internal sealed record Play : UiIntent;

    internal sealed record NewGame : UiIntent;

    internal sealed record Resume : UiIntent;

    // The games kept on this computer: the cards of the title screen, the way back to them and the parents' panel.
    internal sealed record ChooseSlot(int Slot) : UiIntent;

    internal sealed record BackToTitle : UiIntent;

    internal sealed record ShowTitle : UiIntent;

    internal sealed record AskParents : UiIntent;

    internal sealed record AnswerParents(string Text) : UiIntent;

    internal sealed record ShowParents : UiIntent;

    internal sealed record SlotHistory(int Slot) : UiIntent;

    internal sealed record SlotArchive : UiIntent;

    internal sealed record RestoreCopy(int Slot, string Path) : UiIntent;

    internal sealed record DeleteSlot(int Slot) : UiIntent;

    internal sealed record ConfirmDeleteSlot(int Slot) : UiIntent;

    /// <summary>A choice of the parents' panel for all the games, switched the other way.</summary>
    internal sealed record ToggleParentOption(ParentChoice Choice) : UiIntent;

    /// <summary>The page of the parents' panel with the kinds of questions of one game.</summary>
    internal sealed record SlotQuizzes(int Slot) : UiIntent;

    /// <summary>A kind of question of one game switched on or off on the parents' panel.</summary>
    internal sealed record ToggleQuizType(int Slot, QuizType Type) : UiIntent;

    /// <summary>The level of the sums of one game, chosen on the parents' panel: two numbers or three.</summary>
    internal sealed record MathLevel(int Slot, bool Advanced) : UiIntent;

    // Leaving a panel, talking to the nearest character, the narrator.
    internal sealed record CloseInteraction : UiIntent;

    internal sealed record Talk : UiIntent;

    internal sealed record Speak(string Text) : UiIntent;

    // Questions.
    internal sealed record Answer(int Choice) : UiIntent;

    internal sealed record ConfirmSyllables : UiIntent;

    // The garage.
    internal sealed record GarageReward(CarReward Reward) : UiIntent;

    internal sealed record ToggleGolem : UiIntent;

    internal sealed record ToggleCollectorPet(CollectorPetKind Kind) : UiIntent;

    // Trips of the village and the buildings.
    internal sealed record VillageFruit : UiIntent;

    internal sealed record Expedition(bool Collection) : UiIntent;

    internal sealed record GolemQuest : UiIntent;

    internal sealed record BuildQuest : UiIntent;

    internal sealed record SupplyQuest : UiIntent;

    internal sealed record MissingSupply : UiIntent;

    internal sealed record HouseTrip : UiIntent;

    internal sealed record PlotTrip : UiIntent;

    internal sealed record PlaygroundTrip : UiIntent;

    internal sealed record RailwayTrip : UiIntent;

    internal sealed record ZooTrip : UiIntent;

    /// <summary>The lamp maker's shop: send the trailer for glasses from the glassworks.</summary>
    internal sealed record GlassmakerTrip : UiIntent;

    internal sealed record Lookout : UiIntent;

    // The pirate captain's treasure hunt.
    internal sealed record StartTreasureHunt : UiIntent;

    // The hunter at his pen.
    internal sealed record StartHunt : UiIntent;

    internal sealed record HutTrip : UiIntent;

    // The post to the four corners of the valley and the lighthouse on the shore.
    internal sealed record TakeLetter : UiIntent;

    internal sealed record LighthouseTrip : UiIntent;

    // The dragon under the mountains: a trip for his nest, the riddle that makes him sneeze and the flight on his back.
    internal sealed record DragonTrip : UiIntent;

    internal sealed record DragonRiddle : UiIntent;

    internal sealed record DragonFlight : UiIntent;

    // The balloon station: a flight in the hot-air balloon, after the question that heats its air.
    internal sealed record BalloonFlight : UiIntent;

    // The forest keeper's book of tracks: out after the first animal's trail.
    internal sealed record TrackingStart : UiIntent;

    // The shepherd's fold: out after his lost sheep, and the sheep that follow the car into the fold.
    internal sealed record SheepStart : UiIntent;

    internal sealed record SheepPen : UiIntent;

    // The owl's map: the wonders seen go into it, and the road arrows lead to the nearest wonder not yet seen.
    internal sealed record ExplorerRecord : UiIntent;

    internal sealed record ExplorerGuide : UiIntent;

    /// <summary>The heron's green check mark at the landing: the next load of the landing, or the crossing.</summary>
    internal sealed record FerryStart : UiIntent;

    /// <summary>The heron's green check mark on the island: the telescope of the hide.</summary>
    internal sealed record FerryTelescope : UiIntent;

    /// <summary>The heron's punt on the island: the crossing home.</summary>
    internal sealed record FerryHome : UiIntent;

    /// <summary>The princess's green check mark: the next load of the castle, the logs of a beacon or the next guest.</summary>
    internal sealed record CastleStart : UiIntent;

    /// <summary>The engine driver's green check mark: the next load of the great line, or stone for the forge.</summary>
    internal sealed record MainLineStart : UiIntent;

    /// <summary>A ride on the train to the end of an arm of the great line (a question first).</summary>
    internal sealed record MainLineRide(int Arm) : UiIntent;

    /// <summary>The ride back to the hub from the end of an arm.</summary>
    internal sealed record MainLineHome : UiIntent;

    /// <summary>The captain's green check mark: the next load of the ship, or stone for its anchor.</summary>
    internal sealed record ShipStart : UiIntent;

    /// <summary>The voyage to the turtle island on the finished ship (a question first).</summary>
    internal sealed record ShipSail : UiIntent;

    /// <summary>The voyage home from the turtle island.</summary>
    internal sealed record ShipHome : UiIntent;

    /// <summary>The round arrow under a card of stamps: the panel asks whether the card is begun again.</summary>
    internal sealed record ResetCard(LessonCard Card) : UiIntent;

    /// <summary>The green check mark of that question: the stamps of the card are gone, what it earned stays.</summary>
    internal sealed record ConfirmResetCard(LessonCard Card) : UiIntent;

    /// <summary>The red X of that question: back to the character's panel, the card as it was.</summary>
    internal sealed record KeepCard(LessonCard Card) : UiIntent;

    /// <summary>A green check mark of the warden's licence: the lesson begins at the gate of the traffic park.</summary>
    internal sealed record TrafficLesson(int Lesson) : UiIntent;

    /// <summary>The green check mark of the raccoon's eco card: the trailer is hitched and the run for the piles begins.</summary>
    internal sealed record RecyclingStart : UiIntent;

    /// <summary>The check mark of the big clean-up: the mixed bag goes onto the trailer.</summary>
    internal sealed record RecyclingCleanup : UiIntent;

    /// <summary>A green check mark of the clockmaker's card: the lesson begins in the way in of the clock plaza.</summary>
    internal sealed record ClockLesson(int Lesson) : UiIntent;

    /// <summary>The sun or the moon under a full card: the car sets the valley's time at the ring.</summary>
    internal sealed record ClockSetTime(bool Night) : UiIntent;

    /// <summary>A green check mark of the little rescuer's card: the lesson begins at the station.</summary>
    internal sealed record RescueLesson(int Lesson) : UiIntent;

    /// <summary>A green check mark of the little builder's card, or the free building: the lesson begins in the yard.</summary>
    internal sealed record ShapesLesson(int Lesson) : UiIntent;

    /// <summary>A green check mark of the hamster's market book, or the free garden: the lesson begins at the gate.</summary>
    internal sealed record MarketLesson(int Lesson) : UiIntent;

    /// <summary>A coin of the wallet or of the till tapped: it goes onto the dish.</summary>
    internal sealed record MarketCoin(int Value) : UiIntent;

    /// <summary>A coin on the dish tapped: it goes back into the wallet or the till.</summary>
    internal sealed record MarketCoinBack(int Value) : UiIntent;

    /// <summary>A decoration of the child's stall bought with the koruny of the wallet.</summary>
    internal sealed record MarketDecor(int Decor) : UiIntent;

    /// <summary>A green check mark of the centipede's dance card, or the free dances: the lesson begins at the gate.</summary>
    internal sealed record DanceLesson(int Lesson) : UiIntent;

    /// <summary>A card of dance steps tapped into the pup's strip (<c>DanceCard</c> as a number).</summary>
    internal sealed record DanceCard(int Card) : UiIntent;

    /// <summary>The last card of the pup's strip taken back.</summary>
    internal sealed record DanceCardBack : UiIntent;

    /// <summary>The green "go" of the strip: the pup walks it.</summary>
    internal sealed record DanceGo : UiIntent;

    /// <summary>A green check mark of the dormouse's calendar: the lesson begins at the gate.</summary>
    internal sealed record SeasonsLesson(int Lesson) : UiIntent;

    /// <summary>A look of the tree tapped in the row of the year (<c>Season</c> as a number).</summary>
    internal sealed record SeasonsLook(int Season) : UiIntent;

    /// <summary>A piece of clothing of the wardrobe tapped: chosen or put back (<c>Clothes</c> as a number).</summary>
    internal sealed record SeasonsClothes(int Clothes) : UiIntent;

    /// <summary>The green check mark of the wardrobe: what was chosen goes onto the trailer.</summary>
    internal sealed record SeasonsLoad : UiIntent;

    /// <summary>The season of the whole valley chosen after the full calendar (<c>ValleySeason</c> as a number).</summary>
    internal sealed record SeasonsValley(int Season) : UiIntent;

    /// <summary>A green check mark of the blackbird's card of music: the lesson begins at the gate.</summary>
    internal sealed record MusicLesson(int Lesson) : UiIntent;

    /// <summary>The song of the singing road chosen after the full card (<c>MusicSong</c> as a number).</summary>
    internal sealed record MusicRoadSong(int Song) : UiIntent;

    /// <summary>The green check mark of Kornel's panel sends the cart out on a shift; the clock, on a rush.</summary>
    internal sealed record IceCreamShift(bool Fever) : UiIntent;

    /// <summary>Kornel's panel ends the shift under way early.</summary>
    internal sealed record IceCreamEnd : UiIntent;

    /// <summary>A season of the witch's panel: the whole valley turns to it (<c>ValleySeason</c> as a number).</summary>
    internal sealed record WitchSeason(int Season) : UiIntent;

    /// <summary>A green check mark of the ants' card for two, or the free play: the lesson begins at the gate.</summary>
    internal sealed record DuoLesson(int Lesson) : UiIntent;

    /// <summary>The green check mark of the referee's panel: a football match for two begins with a kick-off.</summary>
    internal sealed record FootballStart : UiIntent;

    /// <summary>A green check mark of the goat gardener's card, or the free garden: both cars go to the ways in.</summary>
    internal sealed record MazeGarden(int Garden) : UiIntent;

    /// <summary>A key of the rescue station's phone.</summary>
    internal sealed record RescueKey(int Digit) : UiIntent;

    /// <summary>The green handset of the phone: the number dialled is called.</summary>
    internal sealed record RescueDial : UiIntent;

    /// <summary>The red handset of the phone: the number dialled is wiped, or with none the phone is put down.</summary>
    internal sealed record RescueClear : UiIntent;

    /// <summary>The beacon of a full card goes onto the car or comes off it.</summary>
    internal sealed record RescueBeacon : UiIntent;

    // The ferrywoman's rally: a stage waits for the car at its start arch.
    internal sealed record RallyStart(int Stage) : UiIntent;

    // The witch's night panel: the firefly hunt, or the weather question.
    internal sealed record StartFireflyHunt : UiIntent;

    internal sealed record ChangeWeather : UiIntent;

    // The mayor's shop.
    internal sealed record BuyDecoration(string Id) : UiIntent;

    // The glass lamp maker's shop.
    internal sealed record TakeLamp(string Id) : UiIntent;

    // The trailer.
    internal sealed record ToggleTrailer : UiIntent;

    internal sealed record TrailerPaint(string Id) : UiIntent;

    // The game for two, from the buttons in the top right corner: the screen divided or whole, and who drives with what.
    internal sealed record ToggleSplitScreen : UiIntent;

    internal sealed record NextSplitControls : UiIntent;
}
