using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;
using MathRacer.Valley;

namespace MathRacer.App;

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): an activity across the whole land beyond
/// the old valley that asks the game's own questions as it goes. Kornel's panel (state
/// <see cref="GameState.IceCreamStatus"/>) sends the cart out on a shift (<see cref="IceCreamShift"/>): the trailer takes
/// eight cones, three customers wait at once by the roads, each by another border where it can, and the arrows lead to
/// the nearest. A car that stops by a customer opens its question (<see cref="Departure.IceCream"/>); the right answer
/// gives it its scoop and it pays, a wrong one brings another question. Now and then a guest from the map wants one, and
/// the dragon a giant cone of five scoops. An empty cart goes back to Kornel, who pays for the shift. The rush is three
/// minutes with no limit of cones. Only the tally is saved (<c>SaveData.IceCream</c>); the stamps follow from it.
/// </summary>
public partial class Game
{
    private IceCreamTally iceTally;
    private IceCreamShift? iceShift;
    private IceCreamTrip? iceTrip;
    private readonly Dictionary<IceCreamCustomer, (Character Actor, Node3D Wish, bool Own)> iceCustomers = new();

    /// <summary>The customer the arrows lead to, and whether the talk key chose it.</summary>
    private IceCreamCustomer? iceTarget;

    /// <summary>The customer the other car found last, in the game for two.</summary>
    private IceCreamCustomer? iceHelped;
    private bool iceTargetChosen;

    /// <summary>The customer whose question is open, and one whose question was closed without an answer.</summary>
    private IceCreamCustomer? iceAsking,
        iceLeft;

    /// <summary>How many shifts were begun since the game started, which draws their customers.</summary>
    private int iceShiftsBegun;

    private string iceCargoKey = "";
    private int iceFlashCoins;
    private double iceFlashTime;
    private double iceClock;

    /// <summary>Customers served who go a moment later, the cone in their paw.</summary>
    private readonly List<(double At, Character Actor, Node3D Cone, bool Own)> iceLeaving = new();

    private bool IceCreamWanted =>
        world.IceCreamParlour != null
        && world.IceCreamMan != null
        && world.IceCreamPlace != null
        && world.IceCreamSpots.Length > 0;

    /// <summary>A shift hitches the trailer: no other task may use it meanwhile.</summary>
    private bool IceCreamUsesTrailer => iceShift != null;

    /// <summary>The cart is free to go out: no trailer trip, delivery, run or lesson is on.</summary>
    private bool IceCreamFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && duoLesson == null
        && !footballMatch.Playing
        && mazeRun == null
        && marketLesson == null
        && danceLesson == null
        && seasonsLesson == null
        && musicLesson == null;

    /// <summary>Kornel shows his mark before the first shift, and when the cart is empty and comes back.</summary>
    private bool IceCreamManAwaits =>
        IceCreamWanted && (iceShift == null ? IceCreamFree && iceTally.Shifts == 0 : iceShift.Over);

    /// <summary>It is winter or it rains: the customers want hot chocolate.</summary>
    private bool IceCreamCocoa =>
        Weather.Year.Season == ValleySeason.Winter || Weather.Current is WeatherKind.Rain or WeatherKind.Storm;

    /// <summary>The guests of this valley, a bit for each.</summary>
    private int IceGuestBits =>
        System
            .Enum.GetValues<IceCreamGuest>()
            .Where(guest => GuestActor(guest) != null)
            .Aggregate(0, (bits, guest) => bits | 1 << (int)guest);

    /// <summary>The stamps of the card as the tally holds them.</summary>
    private bool[] IceStamps => IceCreamRules.Stamps(iceTally, IceGuestBits);

    /// <summary>The shift under way, the tally, the customers and the stamps, for the checks.</summary>
    internal IceCreamShift? IceCreamShiftNow => iceShift;

    internal IceCreamTally IceCreamTallyNow => iceTally;

    internal bool[] IceCreamStamps => IceStamps;

    internal IceCreamCustomer? IceCreamTarget => iceTarget;

    internal Vector3? IceCreamArrowsTo => iceTrip?.Target;

    /// <summary>Where a customer waits now (a guest may have moved).</summary>
    internal Vector3 IceCreamCustomerAt(IceCreamCustomer customer) =>
        iceCustomers.TryGetValue(customer, out var held) ? held.Actor.Position : customer.At;

    /// <summary>Where the cart starts and ends: on the apron, facing the road.</summary>
    internal Vector3 IceCreamHome =>
        world.IceCreamParlour?.WorldAt(IceCreamPlans.CartSpot, .15f) ?? world.IceCreamMan?.Position ?? Vector3.Zero;

    private Character? GuestActor(IceCreamGuest guest) =>
        guest switch
        {
            IceCreamGuest.Shepherd => world.Keepers[(int)Border.Mountains],
            IceCreamGuest.Ferrywoman => world.Keepers[(int)Border.River],
            IceCreamGuest.Cartographer => world.Cartographer,
            IceCreamGuest.Balloonist => world.Balloonist,
            IceCreamGuest.Engineer => world.Engineer,
            _ => world.Postman,
        };

    /// <summary>Kornel's panel; an empty cart that came back ends its shift first.</summary>
    internal void OpenIceCreamMan(Character kornel)
    {
        if (kornel.Role is not IceCreamRole || !IceCreamWanted)
            return;
        string? done = iceShift is { Over: true } ? FinishIceCreamShift() : null;
        ClearChallenge();
        EnterInteraction(GameState.IceCreamStatus, kornel);
        ShowIceCream();
        Speak(
            done != null ? done
                : !IceCreamFree ? IceCreamTexts.Busy
                : iceShift != null ? IceCreamTexts.UnderWay
                : iceTally.Shifts == 0 && iceTally.Served == 0 ? kornel.Greeting + "\n" + IceCreamTexts.Wanted
                : IceCreamRules.Count(IceStamps) == IceCreamPlans.Stamps ? IceCreamTexts.AllStamps
                : IceCreamTexts.Again,
            kornel
        );
    }

    private void ShowIceCream()
    {
        if (nearby is not { Role: IceCreamRole } kornel)
            return;
        ui.IceCreamPanel(
            kornel,
            IceStamps,
            IceCreamFree,
            iceShift != null,
            iceTally.Served,
            iceTally.BestFever,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.PenguinChick)
        );
    }

    /// <summary>The green check mark or the clock: the car stands on the apron with the cart, and customers come.</summary>
    internal void BeginIceCreamShift(bool fever)
    {
        if (
            State != GameState.IceCreamStatus
            || nearby is not { Role: IceCreamRole } kornel
            || !IceCreamWanted
            || !IceCreamFree
            || iceShift != null
        )
            return;
        kornel.Celebrate();
        CloseInteraction();
        iceShift = new IceCreamShift(fever);
        iceShiftsBegun++;
        iceTarget = null;
        iceTargetChosen = false;
        iceAsking = iceLeft = null;
        iceCargoKey = "";
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        var site = world.IceCreamPlace!;
        vehicle.SetPose(IceCreamHome, site.Heading(IceCreamPlans.CartDirection));
        FillIceCreamCustomers(iceShift);
        LeadIceCream();
        UpdatePostGuides();
        Speak(IceCreamTexts.Intro(fever, IceCreamCocoa), kornel);
    }

    /// <summary>Kornel's red stop: the shift ends here, what was paid stays.</summary>
    internal void StopIceCreamShift()
    {
        if (State != GameState.IceCreamStatus || iceShift is not { } shift)
            return;
        if (shift.Fever)
            iceTally = iceTally with { BestFever = Mathf.Max(iceTally.BestFever, shift.Served) };
        EndIceCreamShift(null);
        ShowIceCream();
        Speak(IceCreamTexts.Ended, nearby);
        SaveProgress();
    }

    /// <summary>Customers come until three wait or the cart has no cone for one more.</summary>
    private void FillIceCreamCustomers(IceCreamShift shift)
    {
        for (int guard = 0; guard < IceCreamPlans.Waiting && shift.WantsMore; guard++)
            AddIceCreamCustomer(shift);
    }

    /// <summary>
    /// One more customer: the dragon on his turn, a guest on its turn while one stands at home, else an animal of the
    /// valley at a place by a road far enough from the car and the others, by a border the shift has not been to.
    /// </summary>
    private void AddIceCreamCustomer(IceCreamShift shift)
    {
        int number = shift.Came;
        var draw = IceCreamRules.Draw(Settings.Seed, iceShiftsBegun, number);
        var flavour = IceCreamRules.NextFlavour(draw);
        bool cocoa = IceCreamCocoa;
        var parlour = world.IceCreamPlace!.Middle;
        int waitingGuests = 0;
        int sides = shift.Sides;
        foreach (var other in shift.Waiting)
        {
            sides |= 1 << (int)other.Side;
            if (other.Guest is { } g)
                waitingGuests |= 1 << (int)g;
        }
        Character actor;
        bool own = false;
        IceCreamCustomer customer;
        if (
            IceCreamRules.DragonTurn(shift.Fever, iceTally.Shifts, number)
            && world.Dragon is { } dragon
            && shift.Waiting.All(c => c.Kind != CustomerKind.Dragon)
        )
        {
            actor = dragon;
            customer = new IceCreamCustomer
            {
                Number = number,
                Kind = CustomerKind.Dragon,
                At = dragon.Position,
                Side = world.SideOf(dragon.Position),
                Flavour = flavour,
                Cocoa = false,
                Distance = Flat(dragon.Position, parlour),
            };
        }
        else if (
            IceCreamPlans.GuestTurn(number)
            && IceCreamRules.NextGuest(IceGuestBits & ~waitingGuests, iceTally.Guests, draw) is { } guest
            && GuestActor(guest) is { } host
        )
        {
            actor = host;
            customer = new IceCreamCustomer
            {
                Number = number,
                Kind = CustomerKind.Guest,
                Guest = guest,
                At = host.Position,
                Side = world.SideOf(host.Position),
                Flavour = flavour,
                Cocoa = cocoa,
                Distance = Flat(host.Position, parlour),
            };
        }
        else
        {
            var taken = shift.Waiting.Select(c => IceCreamCustomerAt(c)).ToList();
            int index = IceCreamRules.NextSpot(world.IceCreamSpots, vehicle.Position, taken, sides, draw);
            if (index < 0)
                return;
            var spot = world.IceCreamSpots[index];
            var (name, kind, fur) = IceCreamTexts.Animals[draw.Next(IceCreamTexts.Animals.Length)];
            actor = Character.Create(name, "", kind, fur);
            actor.Name = $"IceCreamCustomer{number}";
            actor.Position = spot.At;
            actor.Rotation = new Vector3(0, Mathf.Atan2(spot.Face.X, spot.Face.Z), 0);
            world.AddChild(actor);
            actor.Guide(false);
            own = true;
            customer = new IceCreamCustomer
            {
                Number = number,
                Kind = CustomerKind.Animal,
                Spot = index,
                At = spot.At,
                Side = spot.Side,
                Flavour = flavour,
                Cocoa = cocoa,
                Distance = Flat(spot.At, parlour),
            };
        }
        var wish = IceCreamModels.Wish(customer.Flavour, customer.Cocoa, customer.Scoops);
        bool dragonWish = customer.Kind == CustomerKind.Dragon;
        wish.Position = new Vector3(0, dragonWish ? 11 : 4.6f, 0);
        wish.Scale = Vector3.One * (dragonWish ? 2.2f : 1.2f);
        actor.AddChild(wish);
        iceCustomers[customer] = (actor, wish, own);
        shift.Add(customer);
    }

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    /// <summary>
    /// The talk key on a shift, away from every character: the arrows lead to the next waiting customer. Returns
    /// whether the key was the shift's.
    /// </summary>
    private bool NextIceCreamTarget()
    {
        if (iceShift is not { Over: false } shift || shift.Waiting.Count < 2)
            return false;
        var waiting = shift.Waiting;
        int at = iceTarget == null ? -1 : IndexOf(waiting, iceTarget);
        iceTarget = waiting[(at + 1) % waiting.Count];
        iceTargetChosen = true;
        LeadIceCream();
        Speak(IceCreamTexts.Next);
        return true;
    }

    private static int IndexOf(IReadOnlyList<IceCreamCustomer> list, IceCreamCustomer customer)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i] == customer)
                return i;
        return -1;
    }

    /// <summary>The arrows lead to the chosen customer, the nearest one, or home when the shift is over.</summary>
    private void LeadIceCream()
    {
        if (iceShift is not { } shift)
            return;
        if (iceTarget != null && IndexOf(shift.Waiting, iceTarget) < 0)
        {
            iceTarget = null;
            iceTargetChosen = false;
        }
        if (!iceTargetChosen)
            iceTarget = shift
                .Waiting.OrderBy(c => Flat(IceCreamCustomerAt(c), vehicle.Position))
                .ThenBy(c => c.Number)
                .FirstOrDefault();
        var to = shift.Over || iceTarget == null ? IceCreamHome : IceCreamCustomerAt(iceTarget);
        if (iceTrip == null)
        {
            iceTrip = new IceCreamTrip(world, vehicle, to);
            world.AddChild(iceTrip);
        }
        else
            iceTrip.Lead(to);
    }

    /// <summary>
    /// The shift moves on: a rush runs out, customers come, a car that stops by a customer opens its question, an empty
    /// cart that comes back to the apron ends the shift; the arrows, the wishes, the cart and the corner panel follow.
    /// </summary>
    private void TickIceCream(double delta)
    {
        if (State is GameState.Title || world.IceCreamParlour is not { } parlour)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        iceClock += dt;
        parlour.Tick(dt);
        TickIceCreamLeaving();
        if (iceShift is not { } shift)
        {
            ui.IceCreamHud(false, false, 0, 0, System.Array.Empty<IceCreamWaiting>(), vehicle, "");
            return;
        }
        if (!IceCreamFree)
        {
            EndIceCreamShift(IceCreamTexts.Stopped);
            return;
        }
        bool exploring = State == GameState.Exploring;
        if (exploring && dt > 0)
        {
            // A question shut without an answer: that customer asks again once the car has left it.
            if (iceAsking != null)
            {
                iceLeft = iceAsking;
                iceAsking = null;
            }
            bool wasOver = shift.Over;
            shift.Tick(dt);
            if (shift.Fever && !wasOver && shift.Over)
                EndIceCreamFever(shift);
            if (shift.WantsMore)
            {
                FillIceCreamCustomers(shift);
                LeadIceCream();
            }
            if (iceLeft != null && Flat(vehicle.Position, IceCreamCustomerAt(iceLeft)) > IceCreamPlans.LeaveReach)
                iceLeft = null;
            if (Mathf.Abs(vehicle.Speed) < IceCreamPlans.StoppedSpeed && ServeNearIceCream())
                return;
            if (shift.Over && Flat(vehicle.Position, IceCreamHome) < 9 && Mathf.Abs(vehicle.Speed) < 3)
            {
                string words = FinishIceCreamShift();
                Speak(words, world.IceCreamMan);
                return;
            }
            if (!iceTargetChosen && iceClock % 1 < dt)
                LeadIceCream();
            HelpFindIceCreamCustomer(shift);
        }
        iceTrip?.Tick(delta, exploring);
        AnimateIceCreamWishes();
        ShowIceCreamCart(shift);
        ShowIceCreamHud(shift, exploring);
    }

    /// <summary>
    /// In the game for two the other car helps to find customers: a customer it drives up to waves, and the arrows of
    /// the car with the cart lead there. Only the cart serves.
    /// </summary>
    private void HelpFindIceCreamCustomer(IceCreamShift shift)
    {
        if (OtherCar is not { } helper || shift.Over)
            return;
        foreach (var customer in shift.Waiting)
        {
            if (customer == iceHelped || Flat(helper.Position, IceCreamCustomerAt(customer)) > customer.Reach + 8)
                continue;
            iceHelped = customer;
            iceTarget = customer;
            iceTargetChosen = true;
            LeadIceCream();
            if (iceCustomers.TryGetValue(customer, out var held))
            {
                held.Actor.Celebrate();
                Speak(IceCreamTexts.Found, held.Actor);
            }
            return;
        }
    }

    /// <summary>A car stopped by a waiting customer opens its question. Returns whether one was opened.</summary>
    private bool ServeNearIceCream()
    {
        if (iceShift is not { } shift)
            return false;
        foreach (var customer in shift.Waiting)
        {
            if (customer == iceLeft)
                continue;
            if (Flat(vehicle.Position, IceCreamCustomerAt(customer)) > customer.Reach)
                continue;
            AskIceCream(customer, IceCreamTexts.Ask(customer.Kind, customer.Flavour, customer.Cocoa));
            return true;
        }
        return false;
    }

    /// <summary>A customer's question, with what it says first.</summary>
    private void AskIceCream(IceCreamCustomer customer, string words)
    {
        if (!iceCustomers.TryGetValue(customer, out var held))
            return;
        iceAsking = customer;
        iceLeft = null;
        nearby = held.Actor;
        vehicle.Active = false;
        AskBeforeDeparture(Departure.IceCream);
        Speak(words + " " + QuizInstruction(held.Actor, CurrentChallenge!), held.Actor);
    }

    /// <summary>
    /// The customer's question is solved: a scoop. The dragon asks again until his cone has five; anyone else takes its
    /// cone, pays and goes, and a new customer comes elsewhere.
    /// </summary>
    private void ServeIceCream(bool _)
    {
        var customer = iceAsking;
        iceAsking = null;
        if (iceShift is not { } shift || customer == null || !iceCustomers.TryGetValue(customer, out var held))
        {
            CloseInteraction();
            return;
        }
        var before = IceStamps;
        int coins = shift.Scoop(customer);
        if (customer.Done < customer.Scoops)
        {
            held.Actor.Celebrate();
            AskIceCream(customer, IceCreamTexts.MoreScoops);
            return;
        }
        iceTally = iceTally with
        {
            Served = iceTally.Served + 1,
            Guests = iceTally.Guests | (customer.Guest is { } g ? 1 << (int)g : 0),
            Dragons = iceTally.Dragons + (customer.Kind == CustomerKind.Dragon ? 1 : 0),
        };
        AddCoins(coins);
        iceFlashCoins = coins;
        iceFlashTime = 4;
        held.Actor.Celebrate();
        held.Wish.QueueFree();
        iceCustomers.Remove(customer);
        var cone = customer.Cocoa
            ? IceCreamModels.Mug(.5f)
            : IceCreamModels.Cone(Enumerable.Repeat(customer.Flavour, customer.Scoops).ToList(), .45f);
        cone.Position = customer.Kind == CustomerKind.Dragon ? new Vector3(0, 7, 3) : new Vector3(.75f, 1.2f, .6f);
        if (customer.Kind == CustomerKind.Dragon)
            cone.Scale = Vector3.One * 3;
        held.Actor.AddChild(cone);
        iceLeaving.Add((iceClock + 4, held.Actor, cone, held.Own));
        CloseInteraction();
        var words = new List<string> { IceCreamTexts.Served(customer.Cocoa, coins) };
        words.AddRange(IceCreamStampWords(before));
        if (shift.Over)
            words.Add(IceCreamTexts.CartEmpty);
        Speak(string.Join(" ", words), held.Actor);
        if (shift.WantsMore)
            FillIceCreamCustomers(shift);
        LeadIceCream();
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The words of the stamps the tally has earned since <paramref name="before"/>, which pay their coins.</summary>
    private List<string> IceCreamStampWords(bool[] before)
    {
        var words = new List<string>();
        var after = IceStamps;
        for (int i = 0; i < after.Length; i++)
            if (after[i] && !before[i])
            {
                AddCoins(IceCreamPlans.StampCoins);
                words.Add(IceCreamTexts.NewStamp((IceCreamStamp)i, IceCreamPlans.StampCoins));
            }
        int count = IceCreamRules.Count(after);
        if (count == IceCreamPlans.Stamps && IceCreamRules.Count(before) < IceCreamPlans.Stamps)
            words.Add(IceCreamTexts.Chick);
        RefreshIceCreamWorld();
        return words;
    }

    /// <summary>The rush has run out: its customers go home, its count is kept, and the arrows lead back.</summary>
    private void EndIceCreamFever(IceCreamShift shift)
    {
        foreach (var held in iceCustomers.Values)
            ForgetIceCreamCustomer(held);
        iceCustomers.Clear();
        iceTarget = null;
        iceTargetChosen = false;
        var before = IceStamps;
        iceTally = iceTally with { BestFever = Mathf.Max(iceTally.BestFever, shift.Served) };
        var words = new List<string> { IceCreamTexts.FeverDone(shift.Served, iceTally.BestFever) };
        words.AddRange(IceCreamStampWords(before));
        Speak(string.Join(" ", words), world.IceCreamMan);
        LeadIceCream();
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// An empty cart back on the apron: a whole shift counts, with its bonus and the borders it went to; a rush was
    /// counted when it ran out. Returns what Kornel says.
    /// </summary>
    private string FinishIceCreamShift()
    {
        if (iceShift is not { } shift)
            return "";
        var before = IceStamps;
        var words = new List<string>();
        if (!shift.Fever)
        {
            iceTally = iceTally with
            {
                Shifts = iceTally.Shifts + 1,
                AllBorders = iceTally.AllBorders || IceCreamRules.AllSides(shift.Sides),
            };
            AddCoins(IceCreamPlans.ShiftCoins);
            words.Add(IceCreamTexts.ShiftDone(IceCreamPlans.ShiftCoins));
        }
        else
            words.Add(IceCreamTexts.FeverThanks);
        words.AddRange(IceCreamStampWords(before));
        EndIceCreamShift(null);
        SaveProgress();
        return string.Join(" ", words);
    }

    /// <summary>The shift ends: its customers go, the arrows and the cart's load are gone, an open question is put away.</summary>
    private void EndIceCreamShift(string? note)
    {
        bool trailerUsed = iceShift != null;
        if (iceShift == null && iceCustomers.Count == 0 && iceTrip == null)
            return;
        foreach (var held in iceCustomers.Values)
            ForgetIceCreamCustomer(held);
        iceCustomers.Clear();
        iceShift = null;
        iceTarget = null;
        iceTargetChosen = false;
        iceLeft = null;
        if (State == GameState.Challenge && quiz.Departure == Departure.IceCream)
        {
            quiz.Departure = Departure.None;
            iceAsking = null;
            CloseInteraction();
        }
        iceAsking = null;
        if (iceTrip != null)
        {
            iceTrip.GetParent()?.RemoveChild(iceTrip);
            iceTrip.QueueFree();
            iceTrip = null;
        }
        iceCargoKey = "";
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        ui.IceCreamHud(false, false, 0, 0, System.Array.Empty<IceCreamWaiting>(), vehicle, "");
        UpdatePostGuides();
        if (note == null)
            return;
        Speak(note, world.IceCreamMan);
    }

    /// <summary>A customer of the shift is gone: an animal of the valley leaves the road, a guest keeps standing.</summary>
    private static void ForgetIceCreamCustomer((Character Actor, Node3D Wish, bool Own) held)
    {
        if (held.Own)
        {
            held.Actor.GetParent()?.RemoveChild(held.Actor);
            held.Actor.QueueFree();
        }
        else if (GodotObject.IsInstanceValid(held.Wish))
            held.Wish.QueueFree();
    }

    /// <summary>Served customers keep their cone a moment and wave, then an animal goes and a guest puts it away.</summary>
    private void TickIceCreamLeaving()
    {
        for (int i = iceLeaving.Count - 1; i >= 0; i--)
        {
            var (at, actor, cone, own) = iceLeaving[i];
            if (iceClock < at)
            {
                if (own && GodotObject.IsInstanceValid(actor))
                    actor.GreetPlayer(vehicle.Position, true);
                continue;
            }
            iceLeaving.RemoveAt(i);
            if (own && GodotObject.IsInstanceValid(actor))
            {
                actor.GetParent()?.RemoveChild(actor);
                actor.QueueFree();
            }
            else if (GodotObject.IsInstanceValid(cone))
                cone.QueueFree();
        }
    }

    /// <summary>
    /// The wishes bob over the customers and face the camera, so that the ice cream is always seen in front of its
    /// bubble; the customers wave at a car that comes near.
    /// </summary>
    private void AnimateIceCreamWishes()
    {
        float bob = Mathf.Sin((float)iceClock * 2.2f) * .25f;
        var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? vehicle.Position;
        foreach (var (customer, held) in iceCustomers)
        {
            if (!GodotObject.IsInstanceValid(held.Wish))
                continue;
            float baseHeight = customer.Kind == CustomerKind.Dragon ? 11 : 4.6f;
            held.Wish.Position = new Vector3(0, baseHeight + bob, 0);
            var to = eye - held.Wish.GlobalPosition;
            held.Wish.GlobalRotation = new Vector3(0, Mathf.Atan2(to.X, to.Z), 0);
            if (held.Own)
                held.Actor.GreetPlayer(vehicle.Position, true);
        }
    }

    /// <summary>The cart on the trailer shows the cones it still has, or the kettle and mugs of hot chocolate.</summary>
    private void ShowIceCreamCart(IceCreamShift shift)
    {
        bool cocoa = IceCreamCocoa;
        string key = $"{shift.ConesShown}:{cocoa}";
        if (key == iceCargoKey || trailer.Dumping || !trailer.Attached)
            return;
        iceCargoKey = key;
        var cart = IceCreamModels.Cart(shift.ConesShown, cocoa);
        Graphics.Art.Outline(cart, .015f);
        trailer.SetCargo(cart);
    }

    /// <summary>The corner panel: the cones or the time left, the waiting customers and a note.</summary>
    private void ShowIceCreamHud(IceCreamShift shift, bool exploring)
    {
        if (exploring && iceFlashTime > 0)
            iceFlashTime -= GetProcessDeltaTime();
        var waiting = shift
            .Waiting.Select(c => new IceCreamWaiting(
                c.Cocoa,
                c.Flavour,
                c.Scoops - c.Done,
                IceCreamCustomerAt(c),
                c == iceTarget && !shift.Over
            ))
            .ToList();
        ui.IceCreamHud(
            exploring,
            shift.Fever,
            shift.ConesLeft,
            shift.TimeLeft,
            waiting,
            vehicle,
            IceCreamTexts.HudNote(shift.Over, iceFlashTime > 0 ? iceFlashCoins : 0)
        );
    }

    /// <summary>The parlour shows the card: its stamps for the chick.</summary>
    private void RefreshIceCreamWorld()
    {
        if (world.IceCreamParlour is { } parlour)
            parlour.Stamps = IceCreamRules.Count(IceStamps);
    }

    /// <summary>Puts the tally back from a save, before the pets are; a shift is never saved.</summary>
    private void RestoreIceCream(IceCreamSave save)
    {
        EndIceCreamShift(null);
        iceTally = new IceCreamTally(
            save.Served,
            save.Shifts,
            save.Guests,
            save.AllBorders,
            save.BestFever,
            save.Dragons
        );
        RefreshIceCreamWorld();
    }

    private IceCreamSave CaptureIceCream() =>
        new()
        {
            Served = iceTally.Served,
            Shifts = iceTally.Shifts,
            Guests = iceTally.Guests,
            AllBorders = iceTally.AllBorders,
            BestFever = iceTally.BestFever,
            Dragons = iceTally.Dragons,
        };

    /// <summary>
    /// A save never holds a customer's question, because the shift is not: the game is saved as driving where the car
    /// stands.
    /// </summary>
    private static SaveData WithoutIceCreamQuestion(SaveData data)
    {
        if ((Departure)data.Quiz.Departure != Departure.IceCream)
            return data;
        if (data.State == GameState.Challenge)
            data.State = GameState.Exploring;
        data.Nearby = -1;
        data.Quiz.Departure = 0;
        data.Quiz.DepartureState = GameState.Title;
        data.Quiz.Challenge = null;
        data.Quiz.Rejected = System.Array.Empty<int>();
        data.Quiz.Selection = default;
        data.Quiz.Handover = false;
        return data;
    }

    /// <summary>Whether the corner panel of a shift shows, its count and its rows, for the checks.</summary>
    internal bool IceCreamHudShown => ui.IceCreamHudShown;

    internal string IceCreamHudCount => ui.IceCreamHudCount;

    internal int IceCreamHudRows => ui.IceCreamHudRows;

    /// <summary>Whether a customer's question is open.</summary>
    internal bool IceCreamAsked => State == GameState.Challenge && quiz.Departure == Departure.IceCream;

    /// <summary>Kornel's panel or a customer's question shuts, as its back button shuts it; for the checks.</summary>
    internal void CloseIceCreamPanel()
    {
        if (State == GameState.IceCreamStatus || IceCreamAsked)
            CloseInteraction();
    }
}
