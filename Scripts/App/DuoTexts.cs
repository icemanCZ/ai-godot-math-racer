using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>): what Tik and Tak say, the notes of the corner
/// panel for a parent who reads along and the flashes of the coins. Numbers are written as digits, which the game's
/// voice reads as a child counts them. Texts with values inside are methods.
/// </summary>
internal static class DuoTexts
{
    public const string AntsHint = "Mravenci nosiči Tik a Tak";
    public const string ComeInTwo =
        "Nás je dva a hrajeme si ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře vpravo rozdělí obrazovku.";
    public const string Wanted =
        "První autíčko je Tik a staví se na modré lístky vlevo. Druhé autíčko je Tak a staví se na oranžové vpravo. Zmáčkněte zelenou fajfku!";
    public const string Again = "Jé, zase vy dva! Kterou hru si zahrajeme?";
    public const string AllStamps =
        "Průkaz dvojice je plný! Hry můžete kdykoli zopakovat, nebo si jen tak počítat na lístcích.";
    public const string Busy = "Teď vezete něco jiného. Až to dovezete, přijeďte za námi.";
    public const string UnderWay = "Hra běží! Jen jeďte.";
    public const string Abandoned = "Hra skončila, obě autíčka odjela z louky. Přijeďte zase!";
    public const string Stopped = "Hra skončila, je potřeba jinde. Přijeďte zase!";
    public const string Parted = "Hra skončila, druhé autíčko odjelo. Hrajeme jen ve dvou!";
    public const string Repeated = "Hra je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, spolu vám to jde čím dál líp!";
    public const string CardSpoken =
        "Průkaz dvojice je plný! Jste ta nejlepší dvojka v údolí. A podívejte, kdo za vámi běží: mravenečci Drobek a Zrnko!";
    public const string Together = "Teď! Stojíte spolu. Výborně!";
    public const string TogetherWait = "Jedno autíčko už stojí. Počkej na kamaráda!";
    public const string Wrong = "Bzzz! Zkuste to znovu.";
    public const string LogLoaded = "Hop! Kláda leží na obou autíčkách. Jeďte pomalu a spolu za šipkami!";
    public const string LogNear = "Pozor, jste moc blízko! Kláda sklouzla. Pomalu, spolu!";
    public const string LogFar = "Pozor, jste moc daleko od sebe! Kláda sklouzla. Pomalu, spolu!";
    public const string LogAgain = "Zastavte obě u klády a naložíme ji znovu.";
    public const string LogWide = "Kláda vám padá často, tak ji dám delší. Teď můžete jet trochu dál od sebe.";
    public const string SpacingNear = "Jste moc blízko u sebe. Odjeďte kousek od sebe, ať se kláda vejde.";
    public const string SpacingFar = "Jste moc daleko od sebe. Přijeďte blíž ke kládě.";
    public const string LogStored = "Kláda je v zásobárně! Děkujeme. Jeďte pro další.";
    public const string FreeStart = "Louka je vaše! Postavte se na lístky a my vám řekneme, kolik to je dohromady.";
    public const string FreeSpoken = "Volná hra: kolik je nás dohromady.";
    public const string CardName = "Průkaz dvojice";

    public const string NoteTogether = "Obě autíčka zastaví na červených lístcích. Tik vlevo, Tak vpravo.";
    public const string NoteSame = "Obě autíčka zastaví na stejném čísle, každé na svých lístcích.";
    public const string NoteSum = "Dohromady to má být číslo na tabuli. Kdo zastaví první, vybírá.";
    public const string NoteMore = "Kolik má mít Tak víc nebo míň než Tik, ukazuje tabule.";
    public const string NoteLog = "Kláda leží na obou autíčkách. Jeďte za šipkami, ne moc blízko a ne moc daleko.";
    public const string NoteLoad = "Zastavte obě vedle klády, každé z jedné strany.";
    public const string NoteFree = "Postavte se na lístky a mravenci to sečtou.";

    private static readonly string[] Names =
    {
        "Spolu na start",
        "Stejné číslo",
        "Dohromady pět",
        "Dohromady deset",
        "Kdo má víc",
        "Velké stěhování",
    };

    private static readonly string[] Intros =
    {
        "Spolu na start! Zastavte obě na červených lístcích. Tik na modrých vlevo, Tak na oranžových vpravo. Počkejte na sebe!",
        "Stejné číslo! Zastavte obě na čísle, které je na tabuli, každé na svých lístcích.",
        "Dohromady pět! Kdo zastaví první, vybere číslo. Ten druhý dopočítá, kolik chybí.",
        "Dohromady deset! Kamarádi desítky. Kdo zastaví první, vybere, a ten druhý dopočítá.",
        "Kdo má víc! Tabule řekne, kolik má mít Tak víc než Tik. Domluvte se!",
        "Velké stěhování! Máme dlouhou kládu a uneseme ji jen spolu. Zastavte obě vedle klády, každé z jedné strany.",
    };

    public static string LessonName(int lesson) => lesson < Names.Length ? Names[lesson] : FreeSpoken;

    public static string Intro(int lesson) => lesson < Intros.Length ? Intros[lesson] : FreeStart;

    public static string LessonSpoken(int lesson, bool stamped) =>
        stamped ? $"{LessonName(lesson)}. Zahrát znovu." : $"{LessonName(lesson)}. Začít.";

    /// <summary>What a round asks for, said by the ants and written on the board.</summary>
    public static string Ask(DuoLessonKind kind, DuoTask task) =>
        kind switch
        {
            DuoLessonKind.Together => $"Červené lístky! Číslo {task.Target}. Tři, dva, jedna… jedeme!",
            DuoLessonKind.Same => $"Obě na číslo {task.Target}!",
            DuoLessonKind.Five or DuoLessonKind.Ten => $"Přineste nám spolu {task.Target}!",
            DuoLessonKind.More => More(task.Target),
            _ => "",
        };

    private static string More(int difference) =>
        difference switch
        {
            0 => "Oba stejně!",
            > 0 => $"Tak má mít o {difference} víc než Tik!",
            _ => $"Tik má mít o {-difference} víc než Tak!",
        };

    /// <summary>What the board between the grids shows.</summary>
    public static string Board(DuoLessonKind kind, DuoTask? task, int tik, int tak)
    {
        string Number(int n) => n < 0 ? "?" : n.ToString();
        return kind switch
        {
            DuoLessonKind.Together or DuoLessonKind.Same when task is { } t => $"{t.Target}  =  {t.Target}",
            DuoLessonKind.Five or DuoLessonKind.Ten when task is { } t => $"{Number(tik)} + {Number(tak)} = {t.Target}",
            DuoLessonKind.More when task is { } t => t.Target switch
            {
                0 => $"{Number(tik)}  =  {Number(tak)}",
                > 0 => $"{Number(tik)} + {t.Target} = {Number(tak)}",
                _ => $"{Number(tik)} = {Number(tak)} + {-t.Target}",
            },
            DuoLessonKind.Free when tik >= 0 && tak >= 0 => $"{tik} + {tak} = {tik + tak}",
            DuoLessonKind.Free => "? + ?",
            _ => "",
        };
    }

    /// <summary>One car stopped first: what it chose and what the other one needs.</summary>
    public static string Chose(bool tik, int number, int? needed) =>
        needed is { } n
            ? $"{(tik ? "Tik" : "Tak")} má {number}. Kolik přinese {(tik ? "Tak" : "Tik")}?"
            : $"{(tik ? "Tik" : "Tak")} má {number}. S tím to nepůjde, vyber jiné číslo.";

    public static string Sum(int tik, int tak) => $"{tik} a {tak} je {tik + tak}.";

    /// <summary>A wrong pair: what it makes, and what was wanted.</summary>
    public static string WrongPair(DuoLessonKind kind, DuoTask task, int tik, int tak) =>
        kind switch
        {
            DuoLessonKind.Five or DuoLessonKind.Ten => $"Bzzz! {tik} a {tak} je {tik + tak}. Chceme {task.Target}.",
            DuoLessonKind.More when tak == tik => $"Bzzz! Máte oba {tik}. {More(task.Target)}",
            DuoLessonKind.More when tak > tik => $"Bzzz! Tak má o {tak - tik} víc. {More(task.Target)}",
            DuoLessonKind.More => $"Bzzz! Tik má o {tik - tak} víc. {More(task.Target)}",
            DuoLessonKind.Together => "Bzzz! Červené lístky svítí jinde.",
            _ => $"Bzzz! Obě na číslo {task.Target}.",
        };

    public static string RightPair(DuoLessonKind kind, int tik, int tak) =>
        kind switch
        {
            DuoLessonKind.Together => Together,
            DuoLessonKind.Same => $"Ano! Obě máte {tik}.",
            DuoLessonKind.Five or DuoLessonKind.Ten => $"Ano! {tik} a {tak} je {tik + tak}.",
            _ when tik == tak => $"Ano! Oba máte {tik}.",
            _ when tak > tik => $"Ano! Tak má {tak}, to je o {tak - tik} víc.",
            _ => $"Ano! Tik má {tik}, to je o {tik - tak} víc.",
        };

    public static string Stamp(int lesson, int coins) =>
        Coins($"Razítko do průkazu dvojice: {LessonName(lesson)}!", coins);

    public static string StampSpoken(int lesson) => $"Hurá, máte razítko! {LessonName(lesson)}. Jste skvělá dvojka!";

    public static string Card(int coins) => Coins("Průkaz dvojice je plný!", coins);

    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;

    public static string Logs(int done) => $"V zásobárně: {done} z {DuoPlans.Logs}";
}
