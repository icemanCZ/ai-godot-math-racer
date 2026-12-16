using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the garden and market of the hamster stallholder (<c>docs/MARKET_PLAN.md</c>): what she says, the
/// notes of the corner panel for a parent who reads along and the flashes of the coins. They belong to what lies beyond
/// the old valley, but are a class of their own so that <see cref="OutlandTexts"/> stays under the length of a file;
/// texts with values inside are methods. Numbers are written as words, so that the voice says them in the right gender
/// and case ("dvě mrkve", "pět korun").
/// </summary>
internal static class MarketTexts
{
    public const string GrocerHint = "Křečice trhovkyně Madla";
    public const string Wanted = "Zmáčkni zelenou fajfku a začneme první lekcí.";
    public const string Again = "Vítej zpátky na zahrádce! Kterou lekci pojedeme?";
    public const string AllStamps =
        "Trhová knížka je plná! Lekce můžeš kdykoli zopakovat. A zahrádka i stánek jsou tvoje.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen jeď.";
    public const string Abandoned = "Lekce skončila, auto odjelo z trhu. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string StallAgain = "Prodal jsi všechno, ale bylo moc chyb. Zkus to ještě jednou!";
    public const string CardSpoken =
        "Trhová knížka je plná! Stánek je teď tvůj a podívej, kdo k tobě běží: křečátko Grošík!";
    public const string NoCargo = "Nejdřív musíš něco přivézt.";
    public const string TrailerFull = "Přívěs je plný, víc se nevejde.";
    public const string NeedWater = "Semínko má žízeň. Dojeď pro vodu ke studni.";
    public const string Water = "Máš sud s vodou! Zalij semínko.";
    public const string Sun = "Zalité! Svítí sluníčko a semínko roste. Dívej se!";
    public const string SeedRule = "Semínko potřebuje hlínu, vodu a slunce.";
    public const string BeeRule = "Čmelák nosí pyl z květu na květ. A z květu je plod.";
    public const string HarvestRule = "Mrkev roste pod zemí, rajče nad zemí a jablko na stromě.";
    public const string CoinsRule = "Malé mince se dají vyměnit za jednu velkou. Pět korunek je jedna pětikoruna.";
    public const string Enough = "To stačí. Jeď ke mně k pultu.";
    public const string TooFew = "To je málo. Jeď pro další.";
    public const string Exactly = "Přesně!";
    public const string TooMuch = "To je moc. Ťukni na minci na misce a vrať si ji.";
    public const string TooMuchChange = "To je moc. Ťukni na minci na misce a vezmi ji zpátky.";
    public const string Delivered = "Děkuju! Schovám si to do tváří. Mňam!";
    public const string Deliver = "Máš všechno ze seznamu! Přivez nákup ke mně.";
    public const string GoOwn = "Teď zastav u svého stánku.";
    public const string Cancelled = "Zaplatíš, až zase zastavíš.";
    public const string FreeStart =
        "Zahrádka i stánek jsou tvoje! Zasaď semínko, zalij ho a až dozraje, skliď a prodej u svého stánku.";
    public const string FreeEnd = "Hezky jsi hospodařil! Záhony porostou, i když budeš jinde.";
    public const string FreeSpoken = "Volná zahrádka.";
    public const string Planted = "Zasazeno! Teď ho zalij. Voda je ve studni.";
    public const string GrowsAway = "Zalito! Poroste, i když budeš jinde.";
    public const string Wilts = "Záhon je zasazený, ale má žízeň. Přivez vodu ze studny.";
    public const string Pay = "Ťukni na mince a dej je na misku.";
    public const string DecorBought = "Hurá, nová ozdoba stánku!";
    public const string DecorShort = "Na tohle ještě nemáš dost korun. Prodávej a šetři!";

    // The notes of the corner panel, for a parent who reads along.
    public const string NotePlant = "Zastav na záhonu, který svítí.";
    public const string NoteWell = "Dojeď pro vodu ke studni.";
    public const string NoteWater = "Zalij semínko: zastav na záhonu.";
    public const string NoteGrow = "Dívej se, jak roste.";
    public const string NoteFlower = "Leť na květ této barvy a zastav.";
    public const string NoteHarvest = "Skliď to a odvez do správné bedny.";
    public const string NoteCrate = "Zastav u správné bedny.";
    public const string NoteCounter = "Přijeď k Madlinu pultu.";
    public const string NoteBox = "Odvez minci do její pokladničky.";
    public const string NoteExchange = "Nalož mince v pokladničce a přivez je k pultu.";
    public const string NoteBuy = "Zastav u stánku a zaplať přesně.";
    public const string NoteList = "Nakup všechno ze seznamu.";
    public const string NoteSell = "Přivez zboží Madle a vrať peníze.";
    public const string NoteCustomer = "Naber úrodu v bedně a prodej ji u svého stánku.";
    public const string NoteFree = "Zasaď, zalij, skliď a prodávej.";

    /// <summary>The names of the lessons, in the order of the stamps.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Semínko",
            1 => "Čmelák",
            2 => "Pod zemí a nad zemí",
            3 => "Poznej koruny",
            4 => "Zaplať přesně",
            5 => "Nákupní seznam",
            6 => "Kolik vrátit",
            7 => "Můj stánek",
            _ => "Volná zahrádka",
        };

    /// <summary>What the hamster says as a lesson begins.</summary>
    public static string Intro(int lesson) =>
        lesson switch
        {
            0 => "Zasadíme semínka! " + SeedRule,
            1 => "Teď jsi čmelák! Bzzz. Leť na květy, na které ukážu. Z květu, na kterém čmelák byl, vyroste plod.",
            2 =>
                "Úroda dozrála! Sklidíme ji a dáme do beden. Co roste pod zemí, patří do bedny s kořínky. Co roste nad zemí, do bedny s listy. A co roste na stromě, do bedny se stromem.",
            3 => "Naučíme se koruny! Přijeď k mému pultu, dám ti minci a ty ji odvezeš do její pokladničky.",
            4 => "Půjdeme nakupovat! Zastav u stánku a zaplať přesně. Mince ťukáním dáš na misku.",
            5 => "Tady je můj nákupní seznam. Nakup všechno, co na něm je, a přivez mi to.",
            6 => "Teď prodáváš ty! Přivezeš mi zboží ze stánku, já zaplatím desetikorunou a ty mi vrátíš, co zbývá.",
            7 =>
                "Tvůj vlastní stánek je otevřený! Přijdou zákazníci. Nabereš úrodu v bedně, prodáš ji a vrátíš peníze.",
            _ => FreeStart,
        };

    // ---- Words ----

    /// <summary>The grammatical gender of an item's name: 0 masculine, 1 feminine, 2 neuter.</summary>
    private static int Gender(MarketItem item) =>
        item switch
        {
            MarketItem.Pea or MarketItem.Roll => 0,
            MarketItem.Tomato or MarketItem.Apple => 2,
            _ => 1,
        };

    /// <summary>An item's name: one of it, as the subject.</summary>
    public static string Name(MarketItem item) =>
        item switch
        {
            MarketItem.Carrot => "mrkev",
            MarketItem.Potato => "brambora",
            MarketItem.Radish => "ředkvička",
            MarketItem.Tomato => "rajče",
            MarketItem.Cucumber => "okurka",
            MarketItem.Pea => "lusk hrášku",
            MarketItem.Apple => "jablko",
            MarketItem.Pear => "hruška",
            MarketItem.Strawberry => "jahoda",
            MarketItem.Roll => "rohlík",
            _ => "krabice mléka",
        };

    /// <summary>One of an item as the object of a sentence ("skliď mrkev", "kup rohlík").</summary>
    public static string Accusative(MarketItem item) =>
        item switch
        {
            MarketItem.Potato => "bramboru",
            MarketItem.Radish => "ředkvičku",
            MarketItem.Cucumber => "okurku",
            MarketItem.Pear => "hrušku",
            MarketItem.Strawberry => "jahodu",
            MarketItem.Milk => "krabici mléka",
            _ => Name(item),
        };

    /// <summary>Two to four of an item.</summary>
    private static string Few(MarketItem item) =>
        item switch
        {
            MarketItem.Carrot => "mrkve",
            MarketItem.Potato => "brambory",
            MarketItem.Radish => "ředkvičky",
            MarketItem.Tomato => "rajčata",
            MarketItem.Cucumber => "okurky",
            MarketItem.Pea => "lusky hrášku",
            MarketItem.Apple => "jablka",
            MarketItem.Pear => "hrušky",
            MarketItem.Strawberry => "jahody",
            MarketItem.Roll => "rohlíky",
            _ => "krabice mléka",
        };

    /// <summary>Five and more of an item.</summary>
    private static string Many(MarketItem item) =>
        item switch
        {
            MarketItem.Carrot => "mrkví",
            MarketItem.Potato => "brambor",
            MarketItem.Radish => "ředkviček",
            MarketItem.Tomato => "rajčat",
            MarketItem.Cucumber => "okurek",
            MarketItem.Pea => "lusků hrášku",
            MarketItem.Apple => "jablek",
            MarketItem.Pear => "hrušek",
            MarketItem.Strawberry => "jahod",
            MarketItem.Roll => "rohlíků",
            _ => "krabic mléka",
        };

    /// <summary>A number from 1 to 20 as a word, in the gender of what it counts.</summary>
    public static string Number(int n, int gender = 1) =>
        n switch
        {
            1 => gender switch
            {
                0 => "jeden",
                2 => "jedno",
                _ => "jedna",
            },
            2 => gender == 0 ? "dva" : "dvě",
            3 => "tři",
            4 => "čtyři",
            5 => "pět",
            6 => "šest",
            7 => "sedm",
            8 => "osm",
            9 => "devět",
            10 => "deset",
            11 => "jedenáct",
            12 => "dvanáct",
            13 => "třináct",
            14 => "čtrnáct",
            15 => "patnáct",
            16 => "šestnáct",
            17 => "sedmnáct",
            18 => "osmnáct",
            19 => "devatenáct",
            20 => "dvacet",
            _ => n.ToString(),
        };

    /// <summary>A count of an item: "jedno jablko", "dvě mrkve", "pět rohlíků".</summary>
    public static string Count(int n, MarketItem item) =>
        $"{Number(n, Gender(item))} {(n == 1 ? Name(item) : n <= 4 ? Few(item) : Many(item))}";

    /// <summary>A count of an item as the object of a sentence: "jednu mrkev", "dvě mrkve".</summary>
    public static string CountAccusative(int n, MarketItem item) =>
        n == 1 ? $"{(Gender(item) == 1 ? "jednu" : Number(1, Gender(item)))} {Accusative(item)}" : Count(n, item);

    /// <summary>An amount of koruny: "jedna koruna", "dvě koruny", "pět korun".</summary>
    public static string Korun(int n) =>
        n switch
        {
            1 => "jedna koruna",
            >= 2 and <= 4 => $"{Number(n)} koruny",
            _ => $"{Number(n)} korun",
        };

    /// <summary>An amount of koruny as the object of a sentence: "jednu korunu", "dvě koruny".</summary>
    public static string KorunAccusative(int n) => n == 1 ? "jednu korunu" : Korun(n);

    /// <summary>A coin's name: koruna, dvoukoruna, pětikoruna, desetikoruna, dvacetikoruna.</summary>
    public static string CoinName(int value) =>
        value switch
        {
            1 => "koruna",
            2 => "dvoukoruna",
            5 => "pětikoruna",
            10 => "desetikoruna",
            _ => "dvacetikoruna",
        };

    public static string CoinAccusative(int value) => CoinName(value)[..^1] + "u";

    /// <summary>A coin paid with: "korunou", "desetikorunou".</summary>
    public static string CoinInstrumental(int value) => CoinName(value)[..^1] + "ou";

    /// <summary>What a coin is worth, said as the child holds it.</summary>
    private static string CoinStory(int value) =>
        value switch
        {
            1 => "Je to jedna koruna.",
            2 => "Jsou v ní dvě korunky.",
            5 => "Je v ní pět korunek.",
            10 => "Je v ní deset korunek.",
            _ => "Je v ní dvacet korunek. To je nejvíc!",
        };

    /// <summary>A colour of the flowers, as an adjective of "květ".</summary>
    public static string FlowerColor(int flower) =>
        flower switch
        {
            0 => "růžový",
            1 => "žlutý",
            2 => "fialový",
            _ => "bílý",
        };

    /// <summary>Who sells at a stall, after "u": "u ježka".</summary>
    public static string AtSeller(int stall) =>
        stall switch
        {
            0 => "u ježka",
            1 => "u kachny",
            2 => "u králíčka",
            _ => "u lišky",
        };

    /// <summary>Where a crop grows.</summary>
    public static string Grows(MarketItem item) =>
        MarketPlans.Growth(item) switch
        {
            MarketGrowth.Under => "roste pod zemí",
            MarketGrowth.Above => "roste nad zemí",
            _ => "roste na stromě",
        };

    /// <summary>The crate of the harvest, as the end of "patří do …".</summary>
    public static string CrateName(int crate, bool two) =>
        (two, crate) switch
        {
            (true, 0) => "bedny se zeleninou",
            (true, _) => "bedny s ovocem",
            (_, 0) => "bedny s kořínky",
            (_, 1) => "bedny s listy",
            _ => "bedny se stromem",
        };

    // ---- What the hamster says in a lesson ----

    public static string AskPlant => "Zasaď semínko do záhonu, který svítí.";

    public static string Grew(int part) =>
        part switch
        {
            1 => "Semínko pustilo kořen. Kořen pije vodu z hlíny.",
            2 => "Vyrostl stonek.",
            3 => "Má listy. Listy chytají sluníčko.",
            _ => "A kvete! Z květu bude plod.",
        };

    public static string AskFlower(int flower) => $"Leť na {FlowerColor(flower)} květ.";

    public static string Pollinated(MarketItem fruit) =>
        $"Bzzz! Z květu vyrostl{(Gender(fruit) == 2 ? "o" : Gender(fruit) == 1 ? "a" : "")} {Name(fruit)}!";

    public static string FlowerWrong(int flower, int wanted) =>
        $"To je {FlowerColor(flower)} květ. Hledej {FlowerColor(wanted)}.";

    public static string AskHarvest(MarketItem item, bool gold) =>
        $"Skliď {Accusative(item)}." + (gold ? " Svítí, kde roste." : "");

    public static string Harvested(MarketItem item, bool two) =>
        two
            ? $"{Capital(Name(item))}. Je to ovoce, nebo zelenina? Odvez to do správné bedny."
            : $"{Capital(Name(item))} {Grows(item)}. Odvez to do správné bedny.";

    public static string Stored(MarketItem item, bool two) =>
        two
            ? $"Ano! {Capital(Name(item))} je {(MarketPlans.IsFruit(item) ? "ovoce" : "zelenina")}."
            : $"Ano! {Capital(Name(item))} {Grows(item)}.";

    public static string CrateWrong(MarketItem item, bool two) =>
        two
            ? $"{Capital(Name(item))} je {(MarketPlans.IsFruit(item) ? "ovoce" : "zelenina")}. Patří do {CrateName(MarketPlans.CrateFor(item, true), true)}."
            : $"{Capital(Name(item))} {Grows(item)}. Patří do {CrateName(MarketPlans.CrateFor(item, false), false)}.";

    public static string WrongPlace(MarketItem item) => $"Tady {Accusative(item)} nesklidíš. Hledej, kde roste.";

    public const string AskCounter = "Přijeď k mému pultu pro minci.";

    public static string CoinLoaded(int value) =>
        $"Tohle je {CoinName(value)}. {CoinStory(value)} Odvez ji do její pokladničky.";

    public static string BoxRight(int value) => $"Cink! {Capital(CoinName(value))} patří sem.";

    public static string BoxWrong(int box, int coin) =>
        $"To je pokladnička na {CoinAccusative(MarketPlans.Coins[box])}. Ty vezeš {CoinAccusative(coin)}.";

    public static string AskExchange(int coin, int count, int to) =>
        coin == 1
            ? $"Nalož {Number(count)} korunek z první pokladničky a přivez mi je. Vyměním ti je za {CoinAccusative(to)}."
            : $"Nalož {Number(count)} {CoinName(coin)[..^1]}y a přivez mi je. Vyměním ti je za {CoinAccusative(to)}.";

    public static string Exchanged(int coin, int count, int to) =>
        coin == 1
            ? $"{Capital(Number(count))} korunek je stejně jako jedna {CoinName(to)}! Odvez ji do její pokladničky."
            : $"{Capital(Number(count))} {CoinName(coin)[..^1]}y jsou stejně jako jedna {CoinName(to)}! Odvez ji do její pokladničky.";

    public static string AskBuy(int stall, int price) =>
        $"Kup {Accusative(MarketPlans.StallItems[stall])} {AtSeller(stall)}. Stojí {Korun(price)}.";

    public static string PayOpen(int price) => $"Zaplať {KorunAccusative(price)}. " + Pay;

    public static string Paid(MarketItem item) => $"{Exactly} Tady máš {Accusative(item)}.";

    public static string WrongStall(int stall, int wanted) =>
        $"Tady prodávají {Few(MarketPlans.StallItems[stall])}. {Capital(Few(MarketPlans.StallItems[wanted]))} mají {AtSeller(wanted)}.";

    public static string AskFetch(int stall, int count) =>
        $"Na seznamu {(count is >= 2 and <= 4 ? "jsou" : "je")} {Count(count, MarketPlans.StallItems[stall])}. Zastav {AtSeller(stall)} a stůj, dokud nenaloží všechno.";

    public static string FetchPay(int count, MarketItem item, int unit, int price) =>
        unit == 1
            ? $"{Capital(Count(count, item))}, každý kus za korunu. Dohromady {Korun(price)}. Zaplať."
            : $"{Capital(Count(count, item))}, každý kus za dvě koruny. Dohromady {Korun(price)}. Zaplať.";

    public static string AskSell(int stall) =>
        $"Prodej mi {Accusative(MarketPlans.StallItems[stall])}. Vezmi {(Gender(MarketPlans.StallItems[stall]) == 1 ? "ji" : "ho")} {AtSeller(stall)}.";

    public static string SellBring(MarketItem item) => $"Máš {Accusative(item)}. Přivez to ke mně k pultu.";

    public static string ChangeOpen(MarketItem item, int price, int paid) =>
        $"{Capital(Name(item))} stojí {Korun(price)}. Platím {CoinInstrumental(paid)}. Kolik mi vrátíš? Doplň tečky do {(paid == 10 ? "deseti" : paid == 5 ? "pěti" : "dvaceti")}.";

    public static string ChangeGiven(int price, int change, int paid) =>
        $"{Capital(Counted(price))} a {Counted(change)} je {Counted(paid)}. {Exactly}";

    /// <summary>A number as it is counted aloud: "jedna, dva, tři".</summary>
    public static string Counted(int n) =>
        n switch
        {
            1 => "jedna",
            2 => "dva",
            _ => Number(n),
        };

    public static string AskCustomer(MarketItem item, int count) =>
        $"Přišel zákazník! Chce {CountAccusative(count, item)}. Naber to v bedně a přivez to ke svému stánku.";

    public static string CustomerPays(int price, int paid) =>
        $"Stojí to {Korun(price)}. Zákazník platí {CoinInstrumental(paid)}. Vrať mu, co zbývá.";

    public static string Sold(int price) => $"Prodáno! Máš {KorunAccusative(price)}.";

    public static string FreeHarvest(MarketItem item, int count) =>
        $"Sklizeno: {Count(count, item)}. Prodej to u svého stánku.";

    public static string FreeCustomer(MarketItem item, int count, int price, int paid) =>
        $"Zákazník kupuje {CountAccusative(count, item)}. Stojí to {Korun(price)} a platí {CoinInstrumental(paid)}. Vrať mu, co zbývá.";

    public static string WalletSpoken(int total) => $"V peněžence máš {KorunAccusative(total)}.";

    public static string AllStampsWallet(int total) => AllStamps + " " + WalletSpoken(total);

    public static string DecorName(int decor) =>
        decor switch
        {
            0 => "Praporky",
            1 => "Balónky",
            _ => "Korunka",
        };

    public static string DecorSpoken(int decor, bool bought) =>
        bought
            ? $"{DecorName(decor)}. Už {(decor == 2 ? "ji" : "je")} máš."
            : $"{DecorName(decor)}. Stojí {Korun(MarketPlans.DecorPrices[decor])}.";

    // ---- The book ----

    public static string Stamp(int lesson, int coins) => Coins($"Razítko do knížky: {LessonName(lesson)}!", coins);

    public static string StampSpoken(int lesson) => $"Výborně! Lekce {LessonName(lesson)} je hotová a máš razítko.";

    public static string Card(int coins) => Coins("Trhová knížka je plná!", coins);

    /// <summary>A green check mark of the book, read aloud.</summary>
    public static string LessonSpoken(int lesson, bool stamped) =>
        stamped ? $"{LessonName(lesson)}. Razítko už máš, můžeš ji zopakovat." : $"{LessonName(lesson)}.";

    /// <summary>A flash of the coins a step paid.</summary>
    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;

    /// <summary>A sound of the yard as the game's voice says it.</summary>
    public static string Sound(MarketSound sound) =>
        sound switch
        {
            MarketSound.Knock => "Ťuk, ťuk.",
            MarketSound.Coin => "Cink!",
            MarketSound.Splash => "Šplouch!",
            MarketSound.Buzz => "Bzzzzz.",
            _ => "Cvak.",
        };

    private static string Capital(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
}
