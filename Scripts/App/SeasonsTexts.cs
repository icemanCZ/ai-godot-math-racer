using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>): what she says, the
/// notes of the corner panel for a parent who reads along and the flashes of the coins. A child who does not read hears
/// every task; the quarters are said with their colour and their picture ("u sněženek", "u sněhuláka"). Texts with values
/// inside are methods.
/// </summary>
internal static class SeasonsTexts
{
    public const string DormouseHint = "Plšice Matylda";
    public const string Wanted = "Zmáčkni zelenou fajfku a začneme první lekcí.";
    public const string Again = "Vítej zpátky v kole roku! Kterou lekci pojedeme?";
    public const string AllStamps =
        "Kalendář je plný! Lekce můžeš kdykoli zopakovat. A teď můžeš vybrat roční období pro celé údolí.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen jeď.";
    public const string Abandoned = "Lekce skončila, auto odjelo z kola roku. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string YearAgain = "Velký rok je u konce, ale bylo moc chyb. Zkus to ještě jednou!";
    public const string CalendarSpoken =
        "Kalendář je plný! A podívej, kdo se probudil: můj plšík Hajánek! A teď můžeš vybrat roční období celého údolí.";
    public const string Full = "Už něco vezeš. Nejdřív to dovez, kam patří.";
    public const string NoCargo = "Nejdřív si něco vezmi z košíku roku u mého stromu.";
    public const string NoClothes = "Nejdřív vyber oblečení ve skříni.";
    public const string WrongWay = "Pozor, jedeš proti šipkám! Rok se točí jen jedním směrem. Začni znovu.";
    public const string MoreLeaves = "Ještě nemáš všechny hromádky listí. Posbírej je na podzimní cestě.";
    public const string SpringBack =
        "Přišlo jaro! Ježek a žába se probouzejí a vlaštovka i čáp se vracejí z teplých krajů.";
    public const string Kite = "Drak letí! Vítr fouká, jeď dál podzimní cestou.";
    public const string KiteDone = "Drak vyletěl až do mraků!";
    public const string OrderOpen = "Ťukni na stromy, jak jdou za sebou. Začni jarem, se sněženkou.";
    public const string WardrobeOpen = "Vyber oblečení pro Hajánka a zmáčkni zelenou fajfku.";
    public const string WardrobeFull = "Víc oblečení se na přívěs nevejde.";
    public const string Cancelled = "Počkám. Přijeď za mnou, až budeš chtít pokračovat.";
    public const string SchoolDone = "Aktovka je u všech školních dnů. V sobotu a v neděli se nejde do školy!";
    public const string WeekRule = "Týden má sedm dní. Pět dní do školy a dva dny volna.";
    public const string WheelRule = "Jaro, léto, podzim, zima, a pak zase jaro. Rok se pořád točí dokola.";
    public const string TreeRule = "Na jaře strom kvete, v létě má jablka, na podzim mu padá listí a v zimě spí.";
    public const string AnimalsRule = "Každé zvířátko se na zimu chystá jinak.";
    public const string ValleyChosen = "Hotovo! Podívej se, jak teď vypadá celé údolí.";
    public const string ValleyBack = "Údolí je zase letní, jako vždycky.";
    public const string NoteValley = "Vyber roční období celého údolí";
    public const string LoadSpoken = "Zelená fajfka: oblečení na přívěs.";
    public const string ValleySpoken = "Roční období celého údolí.";

    public static string LessonSpoken(int lesson, bool stamped) =>
        (stamped ? "Zopakovat lekci: " : "Začít lekci: ") + LessonName(lesson);

    public static string ValleyButton(ValleySeason season) => $"Celé údolí: {ValleyName(season).ToLowerInvariant()}";

    /// <summary>The names of the lessons, as the calendar reads them aloud.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Čtyři zahrádky",
            1 => "Kolo roku",
            2 => "Strom celý rok",
            3 => "Zvířátka v zimě",
            4 => "Počasí",
            5 => "Oblékni Hajánka",
            6 => "Týden",
            _ => "Velký rok",
        };

    /// <summary>What the dormouse says when a lesson begins.</summary>
    public static string Intro(int lesson) =>
        lesson switch
        {
            0 =>
                "Kolem mého stromu jsou čtyři zahrádky. Jaro se sněženkou, léto se sluníčkem, podzim s listem a zima s vločkou.",
            1 => "Roční období jdou pořád za sebou, jako když jedeš dokola. Jeď po cestě se šipkami.",
            2 => "Můj strom vypadá v každém ročním období jinak. Pomoz mu celý rok.",
            3 => "Přichází zima. Každé zvířátko ji přečká jinde. Pomůžeš jim?",
            4 => "Podívej se na nebe! Na tabuli napíšeme, jaké je počasí.",
            5 => "Hajánek chce jít ven. Obleč ho podle počasí, ať mu není zima ani horko.",
            6 => "Tady je ulice týdne. Sedm domečků, jeden pro každý den. Pondělí je u srdíčka, vlevo.",
            _ => "Velký rok! Pojedeme celý rok dokola a trochu ze všeho. Můžeš udělat nejvýš dvě chyby.",
        };

    public static string Season(Season season) =>
        season switch
        {
            Buildings.Season.Spring => "jaro",
            Buildings.Season.Summer => "léto",
            Buildings.Season.Autumn => "podzim",
            _ => "zima",
        };

    /// <summary>Where a quarter is, said by its picture: "na jaro, ke sněženkám".</summary>
    public static string ToQuarter(Season season) =>
        season switch
        {
            Buildings.Season.Spring => "na jaro, k zelené zahrádce se sněženkou",
            Buildings.Season.Summer => "do léta, k žluté zahrádce se sluníčkem",
            Buildings.Season.Autumn => "na podzim, k oranžové zahrádce s listem",
            _ => "do zimy, k bílé zahrádce s vločkou",
        };

    public static string Thing(YearThing thing) =>
        thing switch
        {
            YearThing.Snowdrop => "sněženky",
            YearThing.EasterEgg => "velikonoční vajíčko",
            YearThing.Chick => "kuřátko",
            YearThing.Strawberries => "jahody",
            YearThing.IceCream => "zmrzlinu",
            YearThing.Bucket => "kyblík s lopatkou",
            YearThing.Kite => "draka",
            YearThing.Pumpkin => "dýni",
            YearThing.Chestnuts => "kaštany",
            YearThing.Sled => "sáňky",
            YearThing.Snowman => "sněhuláka",
            _ => "vánoční stromeček",
        };

    public static string Animal(WinterAnimal animal) =>
        animal switch
        {
            WinterAnimal.Hedgehog => "ježka",
            WinterAnimal.Frog => "žábu",
            WinterAnimal.Swallow => "vlaštovku",
            WinterAnimal.Stork => "čápa",
            WinterAnimal.Deer => "srnku",
            WinterAnimal.Hare => "zajíce",
            _ => "sýkorku",
        };

    public static string Place(WinterPlace place) =>
        place switch
        {
            WinterPlace.Leaves => "Hromádka listí pod stromem",
            WinterPlace.Pond => "Rybníček",
            WinterPlace.South => "Brána do teplých krajů",
            WinterPlace.Feeder => "Krmelec",
            _ => "Krmítko na stromě",
        };

    public static string Sky(SkyWeather sky) =>
        sky switch
        {
            SkyWeather.Sun => "sluníčko",
            SkyWeather.Rain => "déšť",
            SkyWeather.Wind => "vítr",
            SkyWeather.Storm => "bouřka",
            _ => "sněží",
        };

    public static string DressWeather(DressWeather weather) =>
        weather switch
        {
            Buildings.DressWeather.Frost => "Venku mrzne a padá sníh",
            Buildings.DressWeather.Sun => "Venku svítí sluníčko a je horko",
            Buildings.DressWeather.Rain => "Venku prší",
            _ => "Venku fouká vítr a je chladno",
        };

    public static string Clothes(Clothes clothes) =>
        clothes switch
        {
            Buildings.Clothes.WinterHat => "zimní čepice",
            Buildings.Clothes.Scarf => "šála",
            Buildings.Clothes.Mittens => "palčáky",
            Buildings.Clothes.WinterJacket => "zimní bunda",
            Buildings.Clothes.SnowBoots => "sněhule",
            Buildings.Clothes.Cap => "kšiltovka",
            Buildings.Clothes.TShirt => "tričko",
            Buildings.Clothes.Shorts => "kraťasy",
            Buildings.Clothes.Sandals => "sandály",
            Buildings.Clothes.Raincoat => "pláštěnka",
            Buildings.Clothes.Umbrella => "deštník",
            Buildings.Clothes.Wellies => "holínky",
            Buildings.Clothes.Joggers => "tepláky",
            Buildings.Clothes.Hoodie => "mikina",
            Buildings.Clothes.Trainers => "tenisky",
            _ => "čepička",
        };

    public static string Day(int day) =>
        day switch
        {
            0 => "pondělí",
            1 => "úterý",
            2 => "středa",
            3 => "čtvrtek",
            4 => "pátek",
            5 => "sobota",
            _ => "neděle",
        };

    /// <summary>A day in the fourth case, as "jeď ve …" would need it: "v pondělí", "ve středu".</summary>
    public static string OnDay(int day) =>
        day switch
        {
            0 => "v pondělí",
            1 => "v úterý",
            2 => "ve středu",
            3 => "ve čtvrtek",
            4 => "v pátek",
            5 => "v sobotu",
            _ => "v neděli",
        };

    public static string Count(int days) =>
        days switch
        {
            1 => "Jeden den",
            2 => "Dva dny",
            3 => "Tři dny",
            4 => "Čtyři dny",
            5 => "Pět dní",
            6 => "Šest dní",
            _ => "Sedm dní",
        };

    // ---- Asking ----

    public static string AskVisit(Season season) => $"Zastav {ToQuarter(season)}.";

    public static string AskBasket(YearThing thing, bool gold) =>
        gold
            ? $"V košíku roku u mého stromu čeká {Thing(thing)}. Vezmi to a zavez to do ročního období, kam to patří."
            : $"Vezmi z košíku {Thing(thing)} a zavez to tam, kam to patří.";

    public static string AskNext(Season from) =>
        $"Teď je {Season(from)}. Co přijde potom? Jeď po šipkách a zastav v dalším ročním období.";

    public static string AskBefore(Season from) =>
        $"Teď je {Season(from)}. Co bylo předtím? Otoč se a zastav v ročním období, které bylo před ním.";

    public const string AskRound =
        "Objeď celý rok dokola po šipkách. Projeď všemi čtyřmi branami: jaro, léto, podzim, zima!";

    public static string AskMissing(Season first, int gap)
    {
        var names = new string[4];
        for (int i = 0; i < 4; i++)
            names[i] = i == gap ? "a pak…" : Season((Buildings.Season)(((int)first + i) % 4));
        return $"Poslouchej: {string.Join(", ", names)}. Jedno období chybí. Zastav v něm.";
    }

    public static string AskTree(Season season) =>
        season switch
        {
            Buildings.Season.Spring =>
                "Je jaro, ptáčci hledají domov. Vezmi budku z košíku a zavez ji ke stromu na jarní straně.",
            Buildings.Season.Summer =>
                "Je léto a strom má jablka. Zastav pod stromem na letní straně, nalož jablka a zavez je do košíku.",
            Buildings.Season.Autumn =>
                "Je podzim a padá listí. Posbírej tři hromádky listí na podzimní cestě a zavez je pod strom na podzimní stranu.",
            _ => "Je zima a ptáčci mají hlad. Vezmi zrní z košíku a zavez ho do krmítka na stromě na zimní straně.",
        };

    public const string AskOrder = "Přijeď ke mně. Seřadíme obrázky mého stromu, jak jdou během roku za sebou.";

    public static string AskAnimal(WinterAnimal animal, bool gold) =>
        gold
            ? $"U košíku čeká {Animal(animal)}. Vezmi ho a zavez ho tam, kde přečká zimu."
            : $"Vezmi {Animal(animal)} a zavez ho tam, kde přečká zimu.";

    public const string AskSpring = "Zima už byla dlouhá. Jeď na jaro a zastav tam, ať se všichni probudí!";

    public static string AskSky(SkyWeather sky, bool gold) =>
        sky == SkyWeather.Snow ? "Podívej, sněží! Jeď k tabuli počasí a zastav u obrázku, který to ukazuje."
        : gold ? $"Podívej se na nebe! Jeď k tabuli počasí u bílé budky a zastav u obrázku, který ukazuje {Sky(sky)}."
        : "Podívej se na nebe. Jaké je počasí? Zastav u správného obrázku na tabuli.";

    public static string AskThermometer(bool warm) =>
        warm
            ? "Vezmi teploměr a najdi, kde je největší teplo. Zastav v tom ročním období."
            : "A teď najdi, kde je největší zima. Zastav tam s teploměrem.";

    public const string AskKite =
        "Fouká vítr! To je počasí pro draka. Draka máš na přívěsu. Jeď rychle podzimní cestou, ať vyletí.";

    public static string AskDress(DressWeather weather, bool gold) =>
        gold
            ? $"{DressWeather(weather)}. Zastav u skříně, vyber, co si má Hajánek vzít, a zavez mu to. Čeká v {ToQuarter(SeasonsPlans.QuarterOf(weather))}."
            : $"{DressWeather(weather)}. Co si má Hajánek vzít? Vyber to ve skříni a zavez mu to.";

    public static string AskDay(Buildings.SeasonsTask task) =>
        task.Ask switch
        {
            DayAsk.Walk => task.Gold
                ? $"Jeď po ulici týdne a zastav u domečku: {Day(task.Day)}."
                : $"A teď {Day(task.Day)}. Zastav u něj.",
            DayAsk.Tomorrow => $"Dnes je {Day(task.FromDay)}. Jaký den bude zítra? Zastav u jeho domečku.",
            DayAsk.Yesterday => $"Dnes je {Day(task.FromDay)}. Jaký den byl včera? Zastav u jeho domečku.",
            DayAsk.Count => $"Dnes je {Day(task.FromDay)}. Kolik dní je to do soboty? Jeď a počítej domečky.",
            _ => "Po neděli přijde zase… Který den? Jeď po cestě zpátky a zastav u něj.",
        };

    public const string AskSchool = "Rozvez aktovku do všech dnů, kdy se chodí do školy.";

    // ---- Answers ----

    public static string Visited(Season season) => $"Tohle je {Season(season)}!";

    public static string WrongSeason(Season season) => $"Tady je {Season(season)}. Zkus jiné roční období.";

    public static string Loaded(string what) => $"Máš {what}.";

    public static string ThingRight(YearThing thing, Season season) =>
        $"Ano, {Thing(thing)} patří do roku tam, kde je {Season(season)}!";

    public static string ThingWrong(YearThing thing, Season season) =>
        $"Hm, {Thing(thing)} {When(season)} nepotřebujeme. Zkus jiné roční období.";

    /// <summary>When in the year: "na jaře", "v létě", "na podzim", "v zimě".</summary>
    public static string When(Season season) =>
        season switch
        {
            Buildings.Season.Spring => "na jaře",
            Buildings.Season.Summer => "v létě",
            Buildings.Season.Autumn => "na podzim",
            _ => "v zimě",
        };

    public static string Gate(int gates, Season season) => gates < 4 ? $"Přichází {Season(season)}!" : "Celý rok!";

    public static string TreeDone(Season season) =>
        season switch
        {
            Buildings.Season.Spring => "Budka visí. Ptáčci tu budou mít hnízdo!",
            Buildings.Season.Summer => "Jablka jsou v košíku. Mňam!",
            Buildings.Season.Autumn => "Listí je pod stromem. Ježek tu bude mít peřinu!",
            _ => "Krmítko je plné. Sýkorky mají co jíst!",
        };

    public static string TreeWrong(Season wanted) => $"Tohle patří na stranu, kde je {Season(wanted)}.";

    public static string Heap(int count) => count < SeasonsPlans.Heaps ? $"Hromádka {count}!" : "Všechny tři hromádky!";

    public static string LookRight(int count, Season season) =>
        count < 4 ? $"{Season(season)}!" : "Jaro, léto, podzim, zima. Celý rok!";

    public static string LookWrong(Season season) => $"To je {Season(season)}. Teď přijde jiné.";

    public static string AnimalRight(WinterAnimal animal) =>
        animal switch
        {
            WinterAnimal.Hedgehog => "Ježek se zavrtal do listí a spí. Dobrou noc!",
            WinterAnimal.Frog => "Žába se zahrabala do bahna na dně rybníčku.",
            WinterAnimal.Swallow => "Vlaštovka letí do teplých krajů. Na jaře se vrátí!",
            WinterAnimal.Stork => "Čáp letí do teplých krajů. Na jaře se vrátí!",
            WinterAnimal.Deer => "Srnka má v krmelci seno.",
            WinterAnimal.Hare => "Zajíc má v krmelci mrkev.",
            _ => "Sýkorka má v krmítku zrní.",
        };

    public static string AnimalWrong(WinterAnimal animal, WinterPlace place) =>
        $"{Place(place)}? To není místo pro {Animal(animal)}. Zkus jiné.";

    public static string SkyRight(SkyWeather sky) => $"Ano, {Sky(sky)}!";

    public static string SkyWrong(SkyWeather sky) => $"Tohle je {Sky(sky)}. Podívej se znovu na nebe.";

    public static string DressOn(Clothes[] clothes) =>
        $"Hajánek si oblékl: {string.Join(", ", System.Array.ConvertAll(clothes, Clothes))}.";

    public static string DressWrong(Clothes[] clothes) =>
        $"Tohle se dnes nehodí: {string.Join(", ", System.Array.ConvertAll(clothes, Clothes))}. Vrať se ke skříni.";

    public const string Dressed = "Hajánek je oblečený a může jít ven!";

    public static string DayRight(int day) => $"Ano, {Day(day)}!";

    public static string DayWrong(int day) => $"Tohle je {Day(day)}. Zkus jiný domeček.";

    public static string Counted(int days) => days == 1 ? "Jeden." : $"{Count(days).Split(' ')[0]}.";

    public static string Schoolbag(int day) => $"Aktovka {OnDay(day)}!";

    public static string SchoolWrong(int day) => $"{OnDay(day)} se do školy nechodí! To je víkend.";

    // ---- Coins, stamps and the valley ----

    public static string Coins(string what, int coins) => coins > 0 ? $"{what} +{coins} mincí" : what;

    public static string Stamp(int lesson, int coins) =>
        $"Razítko do kalendáře: {LessonName(lesson)}!" + (coins > 0 ? $" +{coins} mincí" : "");

    public static string StampSpoken(int lesson) => $"Razítko do kalendáře: {LessonName(lesson)}!";

    public static string Calendar(int coins) => $"Kalendář je plný! Plšík Hajánek je tvůj. +{coins} mincí";

    public static string ValleyName(ValleySeason season) =>
        season switch
        {
            ValleySeason.Spring => "Jaro",
            ValleySeason.Autumn => "Podzim",
            ValleySeason.Winter => "Zima",
            _ => "Léto",
        };

    public static string Valley(ValleySeason season) =>
        season switch
        {
            ValleySeason.Spring => "Celé údolí rozkvetlo. Je jaro!",
            ValleySeason.Autumn => "Listí v celém údolí zezlátlo. Je podzim!",
            ValleySeason.Winter => "Celé údolí zasypal sníh. Je zima!",
            _ => ValleyBack,
        };

    public static string Sound(SeasonsSound sound) =>
        sound switch
        {
            SeasonsSound.Knock => "Ťuk, ťuk.",
            SeasonsSound.Bell => "Cink!",
            SeasonsSound.Whoosh => "Šup!",
            SeasonsSound.Chirp => "Píp, píp!",
            SeasonsSound.Clap => "Tlesk, tlesk!",
            SeasonsSound.Shiver => "Brrr!",
            _ => "Chrr, chrr.",
        };

    /// <summary>The note of the corner panel for a task, for a parent who reads along.</summary>
    public static string Note(SeasonsTask task) =>
        task.Kind switch
        {
            SeasonsTaskKind.Visit => $"Zastav v zahrádce: {Season(task.Season)}",
            SeasonsTaskKind.Basket => $"Do kterého období patří {Thing(task.Thing)}?",
            SeasonsTaskKind.Next => $"Co přijde po: {Season(task.From)}?",
            SeasonsTaskKind.Before => $"Co bylo před: {Season(task.From)}?",
            SeasonsTaskKind.Round => "Objeď celý rok po šipkách",
            SeasonsTaskKind.Missing => "Které období chybí?",
            SeasonsTaskKind.TreeJob => $"Strom v ročním období: {Season(task.Season)}",
            SeasonsTaskKind.Order => "Seřaď stromy: jaro, léto, podzim, zima",
            SeasonsTaskKind.Animal => $"Kde přečká zimu {Animal(task.Animal)}?",
            SeasonsTaskKind.Spring => "Jeď na jaro",
            SeasonsTaskKind.Sky => "Jaké je počasí? Tabule u bílé budky",
            SeasonsTaskKind.Thermometer => task.Warm ? "Kde je největší teplo?" : "Kde je největší zima?",
            SeasonsTaskKind.Kite => "Drak: jeď podzimní cestou ve větru",
            SeasonsTaskKind.Dress => $"{DressWeather(task.Dress)}: co si obléct?",
            SeasonsTaskKind.Day => task.Ask switch
            {
                DayAsk.Walk => $"Domeček: {Day(task.Day)}",
                DayAsk.Tomorrow => $"Dnes je {Day(task.FromDay)}, zítra je…",
                DayAsk.Yesterday => $"Dnes je {Day(task.FromDay)}, včera byl…",
                DayAsk.Count => $"Od: {Day(task.FromDay)} do soboty",
                _ => "Po neděli přijde…",
            },
            _ => "Aktovka do školních dnů (pondělí až pátek)",
        };
}
