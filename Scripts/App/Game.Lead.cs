using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The leading car of the game for two: the one the valley answers to. The characters talk to it, the trips, the
/// trailer and the arrows go with it and the panels are answered with its controls. The first car leads while the game
/// is for one. In the game for two the lead passes to the other car when that one comes to a character or presses its
/// talk key, but only while the leading car is on nothing of its own (<see cref="LeadBusy"/>): whoever starts a task
/// leads it to its end. The save always keeps the first car as the car of the game; when the screen is made whole while
/// the second car leads, what rides on it goes over to the first car, which stays where it is.
/// </summary>
public partial class Game
{
    /// <summary>Whether the second car leads; only while there is one.</summary>
    private bool secondLeads;

    /// <summary>When the other car was last told to wait, so that the space bar that brakes does not repeat it.</summary>
    private ulong otherCarToldToWait;

    /// <summary>The car the valley answers to: the first car, or the second while it leads in the game for two.</summary>
    private Vehicle vehicle => secondLeads && secondCar != null ? secondCar : firstCar;

    /// <summary>The camera of the leading car: the sounds are heard from it and the marks of the panels drawn for it.</summary>
    private FollowCamera followCamera => secondLeads && secondCamera != null ? secondCamera : firstCamera;

    /// <summary>The car of the game for two that does not lead, or null while the game is for one.</summary>
    private Vehicle? OtherCar =>
        secondCar == null ? null
        : secondLeads ? firstCar
        : secondCar;

    internal bool SecondLeads => secondLeads && secondCar != null;

    internal Vehicle LeadCar => vehicle;

    /// <summary>
    /// Whether the leading car is on something of its own: a panel, a task, a trip, a lesson, a run or a ride. The lead
    /// stays with it until that ends. A new feature with a run of its own adds it here.
    /// </summary>
    /// <summary>
    /// Where the car nearer to a point is, measured over the ground: the leading car, or in the game for two the other
    /// one, so that either child can find what is hidden or picked up there.
    /// </summary>
    private Vector3 NearerCar(Vector3 point)
    {
        var lead = vehicle.Position;
        if (OtherCar is not { } other)
            return lead;
        var help = other.Position;
        float toLead = new Vector2(lead.X - point.X, lead.Z - point.Z).LengthSquared();
        float toHelp = new Vector2(help.X - point.X, help.Z - point.Z).LengthSquared();
        return toHelp < toLead ? help : lead;
    }

    private bool LeadBusy =>
        State != GameState.Exploring
        || CelebrationShowing
        || Haul != null
        || Delivery != null
        || trailer.Attached
        || letterTrip != null
        || Post.Carrying >= 0
        || explorerTrip != null
        || clockTrip != null
        || recyclingTrip != null
        || rescueTrip != null
        || shapeTrip != null
        || clockLesson != null
        || shapeLesson != null
        || marketLesson != null
        || danceLesson != null
        || seasonsLesson != null
        || musicLesson != null
        || iceShift != null
        || rescueLesson != null
        || duoLesson != null
        || footballMatch.Playing
        || mazeRun != null
        || trafficLesson != null
        || recyclingRun != null
        || rallyRun != null
        || Sheep.FollowingCount > 0
        || Hunt.Active
        || treasure.Active
        || fireflies.Active
        || Lamps.Carried.Count > 0
        || Events.Active >= 0
        || LeadRiding;

    /// <summary>
    /// A ride that takes the leading car off the roads: the balloon, the dragon, the ship, the punt, the islands, the
    /// train, the telescope and the lookout. The screen is not made whole during one while the second car leads.
    /// </summary>
    private bool LeadRiding =>
        BalloonFlying
        || DragonFlying
        || ShipSailing
        || ShipLaunching
        || FerrySailing
        || OnBirdIsland
        || OnTurtleIsland
        || LineRiding
        || telescopeOn
        || LookingAround;

    /// <summary>
    /// The place of the first car in the save: as <see cref="CarPoseToSave"/> has it while it leads, where it stands
    /// while the second car does.
    /// </summary>
    private (Vector3 Position, float Heading) FirstCarPose() =>
        SecondLeads ? (firstCar.Position, firstCar.Heading) : CarPoseToSave();

    /// <summary>The character <paramref name="car"/> would talk to: one with a task waiting first, then the closest.</summary>
    private Character? NearestActor(Vehicle car) =>
        world
            .InteractionActors.Where(a =>
                !a.Away
                && !FerryHolds(a)
                && !LineHolds(a)
                && !ShipHolds(a)
                && a.Position.DistanceTo(car.Position) < Settings.InteractionRange
            )
            .OrderByDescending(a => a.RewardAvailable || CanChooseExpedition(a))
            .ThenBy(a => a.Position.DistanceSquaredTo(car.Position))
            .FirstOrDefault();

    /// <summary>
    /// Gives the lead to <paramref name="car"/>: the trailer, the cargo, the arrows of the trip under way and what hangs
    /// on the leading car (the lantern, the net, the light bar) go over to it.
    /// </summary>
    private void HandLeadTo(Vehicle car)
    {
        if (car == vehicle || (car != firstCar && car != secondCar))
            return;
        secondLeads = car == secondCar;
        trailer.Follow(car);
        world.Sparks.Follow(car);
        world.HuntGrounds.Follow(car);
        rescueLivery?.Follow(car);
        danceFlags?.Follow(car);
        Delivery?.Follow(car);
        Haul?.Follow(car);
        letterTrip?.Follow(car);
        explorerTrip?.Follow(car);
        clockTrip?.Follow(car);
        recyclingTrip?.Follow(car);
        rescueTrip?.Follow(car);
        shapeTrip?.Follow(car);
        iceTrip?.Follow(car);
        followCamera.Current = true;
        nearby = State == GameState.Exploring ? NearestActor(car) : nearby;
        ApplySplitLead();
    }

    /// <summary>
    /// The other car takes the lead on its own when it comes to a character while the leading car is at none and is on
    /// nothing of its own, so that the hint to talk shows for it.
    /// </summary>
    private void PassLeadToCharacter()
    {
        if (OtherCar is not { } other || nearby != null || LeadBusy || NearestActor(other) == null)
            return;
        HandLeadTo(other);
    }

    /// <summary>
    /// The talk key of the car that does not lead: it takes the lead and talks when the leading car is on nothing of its
    /// own; otherwise a character near it says that the other car has a task to finish first.
    /// </summary>
    private bool TalkFromOtherCar(InputEvent e)
    {
        if (OtherCar is not { } other || !DriveControls.IsPressed(e, other.Device, "talk"))
            return false;
        if (CollectHiddenBy(other))
            return true;
        if (LeadBusy)
        {
            ulong now = Time.GetTicksMsec();
            if (NearestActor(other) != null && now - otherCarToldToWait > 8000)
            {
                otherCarToldToWait = now;
                Speak(Texts.DruheAutickoMaUkol);
            }
            return true;
        }
        HandLeadTo(other);
        Interact();
        return true;
    }

    /// <summary>The panels are answered and the hints shown for the controls of the leading car.</summary>
    private void ApplySplitLead()
    {
        if (secondCar == null)
            return;
        ui.SplitLead(vehicle.Device, OtherCar!.Device);
    }
}
