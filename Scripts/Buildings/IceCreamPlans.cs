using Godot;

namespace MathRacer.Buildings;

/// <summary>The flavour of a scoop, which is its colour (saved nowhere: a customer's wish lasts one shift).</summary>
internal enum Flavour
{
    Strawberry,
    Chocolate,
    Vanilla,
    Pistachio,
    Blueberry,
}

/// <summary>Who waits for an ice cream: one of the valley's animals, a guest from the map or the dragon.</summary>
internal enum CustomerKind
{
    /// <summary>An animal of the valley that stands by the road and waves.</summary>
    Animal,

    /// <summary>A character of the land beyond the old valley who wants one now and then (<see cref="IceCreamGuest"/>).</summary>
    Guest,

    /// <summary>The dragon Kvído, who wants a giant cone of five scoops, a question for each.</summary>
    Dragon,
}

/// <summary>The guests of the parlour, the bits of <c>SaveData.IceCream.Guests</c> (saved by number, never renumbered).</summary>
internal enum IceCreamGuest
{
    /// <summary>The shepherd hare Bohouš by his fold under the mountains.</summary>
    Shepherd,

    /// <summary>The ferrywoman fox Vendula by the border river.</summary>
    Ferrywoman,

    /// <summary>The owl Mapka at her stand of maps.</summary>
    Cartographer,

    /// <summary>The balloonist fox Amálka by her balloon.</summary>
    Balloonist,

    /// <summary>The engine driver badger Kuba at the great station.</summary>
    Engineer,

    /// <summary>The postman Pepa in front of the post office.</summary>
    Postman,
}

/// <summary>The eight stamps of the ice-cream card, in the order of the card (saved by number).</summary>
internal enum IceCreamStamp
{
    /// <summary>The first customer served.</summary>
    FirstCustomer,

    /// <summary>A whole shift driven, every cone of the cart sold.</summary>
    FullShift,

    /// <summary>A guest from the map served.</summary>
    Guest,

    /// <summary>A shift with customers served by all four borders.</summary>
    AllBorders,

    /// <summary>An ice-cream rush with at least <see cref="IceCreamPlans.FeverStamp"/> customers.</summary>
    Fever,

    /// <summary>The dragon's giant cone.</summary>
    Dragon,

    /// <summary><see cref="IceCreamPlans.ManyServed"/> customers served in all.</summary>
    Many,

    /// <summary>Every guest of this valley served.</summary>
    AllGuests,
}

/// <summary>
/// The plan of the ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>) in the frame of its site
/// (<see cref="Valley.IceCreamSite"/>): X across, Y along from the road into the yard; and the numbers of a shift.
/// </summary>
internal static class IceCreamPlans
{
    // ---- The parlour ----

    /// <summary>The paved apron in front of the kiosk, where the car pulls in.</summary>
    public const float ApronNear = 4,
        ApronFar = 14,
        ApronAcross = 11;

    /// <summary>The kiosk with its counter towards the road.</summary>
    public const float KioskNear = 14,
        KioskFar = 19,
        KioskAcross = 4.5f,
        KioskHeight = 3.6f;

    public const float ZoneAlongMin = 3,
        ZoneAlongMax = KioskFar + 4,
        ZoneAcross = ApronAcross + 2.5f;

    public static bool OnApron(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= ApronAcross + margin && p.Y >= ApronNear - margin && p.Y <= ApronFar + margin;

    /// <summary>Where Kornel stands, in front of his counter on the left as seen from the road, and his chick.</summary>
    public static readonly Vector2 PenguinSpot = new(-6.5f, 12),
        ChickSpot = new(-8.6f, 11.4f);

    /// <summary>Where a shift begins and ends: the car on the apron, facing out to the road.</summary>
    public static readonly Vector2 CartSpot = new(3, 9.5f),
        CartDirection = new(0, -1);

    /// <summary>Two benches on the right of the apron.</summary>
    public static readonly Vector2[] Benches = { new(8.5f, 9), new(8.5f, 12.5f) };

    // ---- The places of the customers ----

    /// <summary>How far from the middle of a road of the land beyond the old valley a customer stands.</summary>
    public const float SpotVerge = 6;

    /// <summary>The places are tried this far apart along each road.</summary>
    public const float SpotStep = 40;

    /// <summary>The places keep this far from each other.</summary>
    public const float SpotSpacing = 70;

    /// <summary>
    /// A place keeps this far from every character one can talk to, so that the car that stops by a customer does not
    /// stop by someone else too.
    /// </summary>
    public const float SpotFromCharacters = 20;

    /// <summary>Fewer places than this and the parlour does not fit the valley.</summary>
    public const int MinSpots = 24;

    // ---- A shift ----

    /// <summary>The cones a cart takes on a shift.</summary>
    public const int Cones = 8;

    /// <summary>Customers that wait at once.</summary>
    public const int Waiting = 3;

    /// <summary>A new customer comes this far from the car or farther, and no farther than the second number.</summary>
    public const float CustomerNear = 250,
        CustomerFar = 900;

    /// <summary>
    /// The car stops this near a customer and is served (a guest by its house a little farther, the dragon farther
    /// still); slower than <see cref="StoppedSpeed"/>.
    /// </summary>
    public const float ServeReach = 12,
        GuestReach = 14,
        DragonReach = 22,
        StoppedSpeed = 1.5f;

    /// <summary>The car must leave a customer this far before a question closed without an answer is asked again.</summary>
    public const float LeaveReach = 20;

    /// <summary>The scoops of the dragon's giant cone, each a question.</summary>
    public const int DragonScoops = 5;

    /// <summary>The rush of ice cream: so many seconds, with no limit of cones.</summary>
    public const float FeverSeconds = 180;

    /// <summary>A guest wants one when the customer's number in the shift is one of these (2nd and 6th).</summary>
    public static bool GuestTurn(int number) => number % 4 == 1;

    // ---- Coins and the card ----

    public const int CustomerCoins = 2,
        TipPer = 200,
        GuestCoins = 5,
        DragonCoins = 20,
        ShiftCoins = 5,
        StampCoins = 10;

    public const int Stamps = 8,
        FeverStamp = 8,
        ManyServed = 50;

    /// <summary>The coins of a customer served <paramref name="distance"/> metres from the parlour.</summary>
    public static int Coins(CustomerKind kind, float distance) =>
        kind == CustomerKind.Dragon
            ? DragonCoins
            : CustomerCoins
                + Mathf.FloorToInt(Mathf.Max(0, distance) / TipPer)
                + (kind == CustomerKind.Guest ? GuestCoins : 0);

    /// <summary>The colour of a scoop.</summary>
    public static string ScoopColor(Flavour flavour) =>
        flavour switch
        {
            Flavour.Strawberry => "f28aa6",
            Flavour.Chocolate => "8a5534",
            Flavour.Vanilla => "f7e7a6",
            Flavour.Pistachio => "a8d57e",
            _ => "8c9cf0",
        };

    public const string WaferColor = "d9a35b",
        CocoaColor = "6b3d22",
        MugColor = "e8524a",
        AwningPink = "f28aa6",
        AwningWhite = "fff6ec";
}
