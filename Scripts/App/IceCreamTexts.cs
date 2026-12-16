using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): what he and his
/// customers say, the notes of the corner panel for a parent who reads along and the names of the stamps. A child who
/// does not read hears every wish; the corner panel shows it as a picture. Texts with values inside are methods.
/// </summary>
internal static class IceCreamTexts
{
    public const string ManHint = "Tučňák Kornel";

    public const string Wanted =
        "Zmáčkni zelenou fajfku. Dostaneš vozík s osmi kornouty. Kdo u silnice mává, chce zmrzlinu: zastav u něj a "
        + "vyřeš úlohu. Hodiny jsou zmrzlinová horečka: tři minuty a co nejvíc zákazníků.";
    public const string Again = "Ahoj! Vyjedeš zase se zmrzlinou? Celý kraj má žízeň.";
    public const string Busy = "Vozík je teď zapřažený k něčemu jinému. Až to dokončíš, přijeď za mnou.";
    public const string UnderWay =
        "Zákazníci čekají! Šipky tě k nim dovedou. Chceš už skončit? Zmáčkni červený křížek.";
    public const string AllStamps = "Celá zmrzlinová karta! Jsi nejlepší zmrzlinář v kraji. Jezdi rozvážet, kdy chceš.";

    public const string ShiftSpoken = "Vyjet se zmrzlinou";
    public const string FeverSpoken = "Zmrzlinová horečka na tři minuty";
    public const string EndSpoken = "Skončit směnu";

    public const string Next = "Jedeme k dalšímu zákazníkovi.";
    public const string CartEmpty = "Vozík je prázdný! Jeď zpátky ke Kornelovi.";
    public const string Stopped = "Směna skončila, vozík potřebuješ na něco jiného.";
    public const string Ended = "Dobře, dnešní směna končí. Přijeď zase!";
    public const string Found = "Tady jsem! Přivez mi zmrzlinu, prosím.";
    public const string FeverThanks = "Díky za horečku! Zákazníci jsou spokojení. Přijeď zase!";
    public const string MoreScoops = "Mňam! Ještě kopeček! Další úloha.";
    public const string Chick = "Celá zmrzlinová karta! Tučňáček Kopeček teď jezdí s tebou.";

    public const string HudFind = "Jeď k zákazníkovi, zastav u něj.";
    public const string HudTalk = "Klávesou mluvení vybereš jiného zákazníka.";
    public const string HudBack = "Zpátky ke Kornelovi!";

    /// <summary>Kornel sends the cart out.</summary>
    public static string Intro(bool fever, bool cocoa) =>
        fever
            ? "Zmrzlinová horečka! Máš tři minuty. Obsluž co nejvíc zákazníků! Šipky tě vedou k nejbližšímu."
            : cocoa
                ? "Dnes je zima, vezeš horkou čokoládu! Osm hrnků čeká. Šipky tě dovedou k zákazníkovi."
                : "Vozík je plný! Osm kornoutů čeká. Šipky tě dovedou k zákazníkovi.";

    /// <summary>The flavour as a customer asks for it.</summary>
    public static string FlavourWord(Flavour flavour) =>
        flavour switch
        {
            Flavour.Strawberry => "jahodovou",
            Flavour.Chocolate => "čokoládovou",
            Flavour.Vanilla => "vanilkovou",
            Flavour.Pistachio => "pistáciovou",
            _ => "borůvkovou",
        };

    /// <summary>What a customer says when the car stops by it, before its question.</summary>
    public static string Ask(CustomerKind kind, Flavour flavour, bool cocoa) =>
        kind == CustomerKind.Dragon
            ? "Uf, je mi horko od ohně! Dám si obří kornout s pěti kopečky. Za každý kopeček jedna úloha!"
            : cocoa
                ? "Brr, to je zima! Jeden hrnek horké čokolády, prosím."
                : kind == CustomerKind.Guest
                    ? $"Zmrzlina až ke mně? To je překvapení! Jednu {FlavourWord(flavour)}, prosím."
                    : $"Dobrý den! Jednu {FlavourWord(flavour)}, prosím.";

    /// <summary>A customer has what it wanted and pays.</summary>
    public static string Served(bool cocoa, int coins) =>
        (cocoa ? "Mňam, ta hřeje! Děkuju." : "Mňam! Děkuju.") + $" Tady máš {coins} {Coins(coins)}.";

    /// <summary>The end of a shift: the customers served and the bonus.</summary>
    public static string ShiftDone(int bonus) =>
        $"Hotovo! Všechno je rozdané. Za celou směnu máš {bonus} {Coins(bonus)} navíc.";

    /// <summary>The end of a rush.</summary>
    public static string FeverDone(int served, int best) =>
        $"Horečka skončila! Obsloužených zákazníků: {served}. Nejlepší horečka: {best}. Jeď zpátky ke Kornelovi.";

    /// <summary>A new stamp of the card.</summary>
    public static string NewStamp(IceCreamStamp stamp, int coins) =>
        $"Nové razítko do zmrzlinové karty: {StampName(stamp)}! +{coins}";

    /// <summary>The name of a stamp, for the tooltip and the flash.</summary>
    public static string StampName(IceCreamStamp stamp) =>
        stamp switch
        {
            IceCreamStamp.FirstCustomer => "první zákazník",
            IceCreamStamp.FullShift => "celá směna",
            IceCreamStamp.Guest => "vzácný host",
            IceCreamStamp.AllBorders => "zákazníci u všech čtyř hranic",
            IceCreamStamp.Fever => $"horečka s {IceCreamPlans.FeverStamp} zákazníky",
            IceCreamStamp.Dragon => "obří kornout pro draka",
            IceCreamStamp.Many => $"{IceCreamPlans.ManyServed} zákazníků",
            _ => "všichni vzácní hosté",
        };

    /// <summary>The note of the corner panel.</summary>
    public static string HudNote(bool back, int coins) =>
        back ? HudBack : coins > 0 ? $"{HudFind} +{coins}" : HudFind + " " + HudTalk;

    /// <summary>The names of the animals who wait for ice cream, with the kind and fur of their model.</summary>
    public static readonly (string Name, int Kind, string Fur)[] Animals =
    {
        ("Zajíček Ušáček", 0, "f3e8d5"),
        ("Králíček Hopsálek", 0, "c9b8a6"),
        ("Liška Zrzinka", 1, "e9a16a"),
        ("Lišák Rafael", 1, "d9824a"),
        ("Medvídek Brumla", 2, "b98d71"),
        ("Myška Pískalka", 2, "c3c3c9"),
        ("Kočička Micka", 2, "f0c27a"),
        ("Pejsek Alfons", 2, "d9b48a"),
    };

    private static string Coins(int coins) =>
        coins == 1 ? "minci"
        : coins is >= 2 and <= 4 ? "mince"
        : "mincí";
}
