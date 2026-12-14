using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the dance meadow of the centipede dancer (<c>docs/DANCE_PLAN.md</c>): what she says, the notes of
/// the corner panel for a parent who reads along and the flashes of the coins. Left is always said with the heart
/// ("srdíčko") and right with the hand that holds the pencil ("tužka"), so that a child who does not know the words yet
/// has something to hold on to. Texts with values inside are methods.
/// </summary>
internal static class DanceTexts
{
    public const string DancerHint = "Stonožka tanečnice Rozárka";
    public const string Wanted = "Zmáčkni zelenou fajfku a začneme první lekcí.";
    public const string Again = "Vítej zpátky na parketu! Kterou lekci si zatančíme?";
    public const string AllStamps =
        "Taneční průkaz je plný! Lekce můžeš kdykoli zopakovat. A s Cupitkem můžeš tančit volný tanec.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen tancuj.";
    public const string Abandoned = "Lekce skončila, auto odjelo z louky. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string BallAgain = "Bál je u konce, ale bylo moc chyb. Zkus to ještě jednou!";
    public const string CardSpoken =
        "Taneční průkaz je plný! A podívej, kdo k tobě cupitá: stonožčátko Cupitko!";
    public const string FreeEnd = "To byl krásný tanec! Přijeď zase.";
    public const string FreeSpoken = "Volný tanec s Cupitkem.";
    public const string Flags =
        "Na autě máš dvě vlaječky. Srdíčko vlevo, kde máš srdce, a tužku vpravo, v ruce, kterou píšeš.";
    public const string Full = "Už něco vezeš. Nejdřív to dovez, kam patří.";
    public const string NoCargo = "Nejdřív si vezmi věc u pultu botárny.";
    public const string TurnToFace = "Otoč auto čelem k řadě, jako když čteš knížku.";
    public const string StoryWrong = "Tenhle obrázek ještě nepřišel na řadu. Příběh začíná u srdíčka, vlevo.";
    public const string Ribbon = "Host má mašli a moc děkuje!";
    public const string Wing = "Motýlek má obě křídla! Teď může tančit.";
    public const string Pair = "Děkuju, teď mám pár!";
    public const string NotMirroredShoe = "Tohle je stejná, jakou mám já. Projeď s ní kouzelným zrcadlem.";
    public const string NotMirroredWing = "Tohle křídlo je stejné. Projeď s ním kouzelným zrcadlem.";
    public const string NotMirroredNumber = "To číslo je obrácené. Otoč ho v kouzelném zrcadle.";
    public const string StepWrong = "Jejda, tahle karta říká něco jiného. Zkus ten krok znovu.";
    public const string Step = "Hop!";
    public const string StepsDone = "Celý tanec! Krásně.";
    public const string TurnedBack =
        "Otočím se k tobě zády. Teď máme srdíčko i tužku na stejné straně. Zkus to znovu!";
    public const string ProgramOpen = "Poskládej Cupitkovi karty a zmáčkni zelenou.";
    public const string WalkStart = "Cupitko jde!";
    public const string Walked = "Cupitko došel ke kytičce!";
    public const string BumpedPot = "Bum! Cupitko narazil do květináče. Zkus jiné karty.";
    public const string BumpedEdge = "Jejda, tady parket končí. Zkus jiné karty.";
    public const string Missed = "Cupitko kytičku minul. Podívej se, kam se dívá, a zkus jiné karty.";
    public const string Danced = "To byl tanec!";
    public const string StripFull = "Víc karet se nevejde.";
    public const string Cancelled = "Karty počkají. Přijeď za mnou, až budeš chtít pokračovat.";
    public const string FaceRule =
        "Když stojíme proti sobě, moje srdíčko je u tvé tužky. Ale já taky držím tužku v pravé ruce!";
    public const string SidesRule = "Srdíčko je vlevo a tužka vpravo. To platí pro auto i pro tebe.";
    public const string MirrorRule = "Zrcadlo otočí levou na pravou a pravou na levou.";
    public const string RowRule = "Čte se zleva doprava, od srdíčka k tužce.";
    public const string NoteFree = "Volný tanec: karty pro Cupitka";
    public const string NoteProgram = "Promluv s Rozárkou a poskládej karty";
    public const string NoteFace = "Rozárka stojí proti autu: její levá je naše pravá";
    public const string NoteSteps = "Karty: rovně, srdíčko = vlevo, tužka = vpravo";

    /// <summary>The names of the lessons, as the dance card reads them aloud.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Srdíčko a tužka",
            1 => "Levá a pravá bota",
            2 => "V řadě",
            3 => "Kouzelné zrcadlo",
            4 => "Taneční kroky",
            5 => "Tváří v tvář",
            6 => "Cupitko tančí",
            7 => "Velký bál",
            _ => "Volný tanec",
        };

    /// <summary>What the dancer says when a lesson begins.</summary>
    public static string Intro(int lesson) =>
        lesson switch
        {
            0 => Flags + " Projeď kolem balónků, jak ti řeknu.",
            1 => "Moje botárna je celá popletená! U pultu dostaneš věc. Levé patří k srdíčku, pravé k tužce.",
            2 => "Na tabulích je příběh. " + RowRule,
            3 => "Tohle je kouzelné zrcadlo. Když jím projedeš od brány, otočí, co vezeš.",
            4 => "Tancuj podle karet! Každá karta je jeden krok: rovně, k srdíčku, nebo k tužce.",
            5 => "Teď stojím proti tobě. Pozor, moje srdíčko je na druhé straně než tvoje!",
            6 => "Cupitko chce taky tančit. Poskládej mu karty, ať dojde ke kytičce.",
            7 => "Velký bál! Trochu od všeho. Smíš udělat nejvýš dvě chyby.",
            _ => "Volný tanec! Poskládej Cupitkovi karty, jak chceš, a dívej se.",
        };

    public static string SideWord(DanceSide side) => side == DanceSide.Heart ? "srdíčka" : "tužky";

    public static string SideName(DanceSide side) => side == DanceSide.Heart ? "vlevo, u srdíčka" : "vpravo, u tužky";

    public static string AskBalloon(DanceSide side, bool gold) =>
        $"Projeď tak, aby balónek zůstal {SideName(side)}." + (gold ? " Podívej, vlaječka mává." : "");

    public static string AskSlalom(DanceSide first, DanceSide second) =>
        $"Slalom! Další balónek u {SideWord(first)}, pak u {SideWord(second)}, a tak dál.";

    public static string BalloonRight(DanceSide side) => $"Puf! Balónek byl u {SideWord(side)}.";

    public static string BalloonWrong(DanceSide side) =>
        $"Ten balónek zůstal u {SideWord(side)}. Zkusíme to znovu, auto je zpátky.";

    public const string AskCounter = "Zastav u pultu botárny, tam dostaneš věc.";

    public static string ThingName(DanceThing thing) =>
        thing switch
        {
            DanceThing.ShoeLeft or DanceThing.ShoeRight => "botu",
            DanceThing.GloveLeft or DanceThing.GloveRight => "rukavici",
            DanceThing.Sock => "ponožku",
            DanceThing.Cap => "čepici",
            DanceThing.Number => "číslo",
            DanceThing.Wing => "křídlo",
            _ => "mašli",
        };

    public static string Loaded(DanceThing thing, bool gold) =>
        thing switch
        {
            DanceThing.Sock or DanceThing.Cap =>
                $"Máš {ThingName(thing)}. Ta nemá levou ani pravou. Kam s ní?"
                    + (gold ? " Do koše pro obě strany." : ""),
            _ => $"Máš {ThingName(thing)}. Je levá, nebo pravá?"
                + (
                    gold
                        ? DancePlans.SideOf(thing) == DanceSide.Heart
                            ? " Je levá, palec má vpravo, u druhé. Dovez ji k srdíčku."
                            : " Je pravá, palec má vlevo, u druhé. Dovez ji k tužce."
                        : " Podívej se, kde má palec."
                ),
        };

    public static string RackRight(DanceThing thing) =>
        DancePlans.SideOf(thing) switch
        {
            DanceSide.Heart => $"Správně! Levá {Nominative(thing)} patří k srdíčku.",
            DanceSide.Pencil => $"Správně! Pravá {Nominative(thing)} patří k tužce.",
            _ => $"Správně! {Capital(Nominative(thing))} pasuje na obě strany, patří do koše.",
        };

    public static string RackWrong(DanceThing thing) =>
        DancePlans.SideOf(thing) == DanceSide.None
            ? $"{Capital(Nominative(thing))} nemá stranu. Patří do koše."
            : "Tenhle regál to není. Podívej se, kde má palec, a zkus druhý.";

    private static string Nominative(DanceThing thing) =>
        thing switch
        {
            DanceThing.ShoeLeft or DanceThing.ShoeRight => "bota",
            DanceThing.GloveLeft or DanceThing.GloveRight => "rukavice",
            DanceThing.Sock => "ponožka",
            DanceThing.Cap => "čepice",
            _ => "věc",
        };

    private static string Capital(string word) => word.Length == 0 ? word : char.ToUpper(word[0]) + word[1..];

    private static readonly string[] Ordinals = { "první", "druhý", "třetí", "čtvrtý", "pátý", "šestý" };
    private static readonly string[] Datives = { "prvnímu", "druhému", "třetímu", "čtvrtému", "pátému" };

    public static string AskStory(int picture, bool gold) =>
        picture == 0
            ? "Najdi první obrázek příběhu." + (gold ? " Začíná se vlevo, u srdíčka." : "")
            : $"Teď {Ordinals[picture]} obrázek." + (gold ? " Jeď doprava, k tužce." : "");

    public static string StoryRead(int picture) =>
        picture >= DancePlans.StoryPictures - 1
            ? "A příběh je přečtený!"
            : $"Ano, tohle je {Ordinals[picture]} obrázek!";

    public static string AskNumber(int number) =>
        $"Vezeš číslo {number}. Dovez ho na jeho místo. Čísla rostou doprava, k tužce.";

    public static string Placed(int number) => $"Číslo {number} je na svém místě!";

    public const string PlaceWrong = "Tady ne. Podívej se na sousední čísla.";

    public static string AskSeat(int ordinal, bool fromLeft) =>
        $"Dej mašli {Datives[System.Math.Clamp(ordinal - 1, 0, 4)]} hostovi "
        + (fromLeft ? "zleva, od srdíčka." : "zprava, od tužky.");

    public static string SeatWrong(bool fromLeft) =>
        $"Tomuhle hostovi ne. Počítej znovu {(fromLeft ? "od srdíčka" : "od tužky")}.";

    public static string AskMirrorShoe(DanceThing thing) =>
        $"Mám jen jednu {ThingName(thing)}. Projeď s ní zrcadlem a přivez mi tu druhou.";

    public const string AskMirrorWing =
        "Motýlek na pódiu má jen jedno křídlo. Projeď s křídlem zrcadlem a dovez ho k pódiu.";

    public static string AskMirrorNumber(int number, bool mirrored) =>
        mirrored
            ? $"Číslo {number} je obrácené! Otoč ho v zrcadle a dovez na jeho místo."
            : $"Číslo {number} je otočené správně. Dovez ho na jeho místo, zrcadlu se vyhni.";

    public static string MirrorPassed(DanceThing thing) =>
        thing switch
        {
            DanceThing.ShoeLeft or DanceThing.GloveLeft => "Kouzlo! Teď je levá.",
            DanceThing.ShoeRight or DanceThing.GloveRight => "Kouzlo! Teď je pravá.",
            _ => "Kouzlo! Otočilo se to.",
        };

    public static string AskSteps(bool gold) =>
        "Tancuj podle karet nahoře." + (gold ? " Zlatá dlaždice ukáže, kam." : "");

    public static string AskHand(DanceSide side, bool facing) =>
        $"Dej mi botu do ruky {(side == DanceSide.Heart ? "u srdíčka" : "s tužkou")}."
        + (facing ? " Stojím proti tobě!" : " Stojím k tobě zády.");

    public static string HandRight(DanceSide side) =>
        $"Děkuju! Tohle je moje ruka {(side == DanceSide.Heart ? "u srdíčka" : "s tužkou")}.";

    public const string HandWrong = "To je moje druhá ruka. Moje srdíčko je u tvé tužky, když stojíme proti sobě!";

    public static string AskStep(DanceSide side) =>
        $"Udělej krok ke svému {(side == DanceSide.Heart ? "srdíčku" : "tužce")}. Já udělám krok ke svému taky!";

    public static string StepRight(DanceSide side) =>
        $"Výborně! Oba jsme šli k {(side == DanceSide.Heart ? "srdíčku" : "tužce")}, a přitom každý jinam!";

    public const string StepSide = "To byla tvoje druhá strana. Zkus to znovu.";

    public static string AskProgram(bool pots) =>
        "Poskládej Cupitkovi karty, aby došel ke kytičce." + (pots ? " Pozor na květináče!" : "");

    public static string CardName(DanceCard card) =>
        card switch
        {
            DanceCard.Heart => "Srdíčko.",
            DanceCard.Pencil => "Tužka.",
            _ => "Rovně.",
        };

    public static string CardSpokenName(DanceCard card) =>
        card switch
        {
            DanceCard.Heart => "Karta srdíčko: otočit se k srdíčku a krok.",
            DanceCard.Pencil => "Karta tužka: otočit se k tužce a krok.",
            _ => "Karta rovně: krok dopředu.",
        };

    public const string GoSpoken = "Zelená: Cupitko jde.";
    public const string BackSpoken = "Vzít zpátky poslední kartu.";

    public static string Stamp(int lesson, int coins) => $"Razítko do průkazu: {LessonName(lesson)}!  +{coins}";

    public static string StampSpoken(int lesson) => $"Výborně! Lekce {LessonName(lesson)} je hotová a máš razítko.";

    public static string Card(int coins) => $"Taneční průkaz je plný!  +{coins}";

    /// <summary>A green check mark of the card, read aloud.</summary>
    public static string LessonSpoken(int lesson, bool stamped) =>
        stamped ? $"{LessonName(lesson)}. Razítko už máš, můžeš ji zopakovat." : $"{LessonName(lesson)}.";

    /// <summary>A flash of the coins a step paid.</summary>
    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;

    /// <summary>A sound of the yard as the game's voice says it.</summary>
    public static string Sound(DanceSound sound) =>
        sound switch
        {
            DanceSound.Knock => "Ťuk, ťuk.",
            DanceSound.Pop => "Puf!",
            DanceSound.Tap => "Cup!",
            DanceSound.Whoosh => "Šup!",
            _ => "Tlesk, tlesk!",
        };

    /// <summary>The note of the corner panel for a task, for a parent who reads along.</summary>
    public static string Note(DanceTask task) =>
        task.Kind switch
        {
            DanceTaskKind.Balloon => $"Balónek nechat {SideName(task.Side)}",
            DanceTaskKind.Sort => "Levé k srdíčku, pravé k tužce, ostatní do koše",
            DanceTaskKind.Story => "Příběh zleva doprava",
            DanceTaskKind.Number or DanceTaskKind.MirrorNumber => "Čísla rostou zleva doprava",
            DanceTaskKind.Seat => task.FromLeft ? "Počítat zleva, od srdíčka" : "Počítat zprava, od tužky",
            DanceTaskKind.MirrorShoe or DanceTaskKind.MirrorWing => "Zrcadlo otočí levou na pravou",
            DanceTaskKind.Steps => NoteSteps,
            DanceTaskKind.Hand => task.Facing ? NoteFace : "Rozárka stojí zády: strany máme stejné",
            DanceTaskKind.Step => NoteFace,
            _ => NoteProgram,
        };
}
