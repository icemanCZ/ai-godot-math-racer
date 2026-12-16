using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the music glade of the blackbird bandmaster Bedřich (<c>docs/MUSIC_PLAN.md</c>): what he says,
/// the notes of the corner panel for a parent who reads along and the flashes of the coins. A child who does not read
/// hears every task; the places are said with their picture ("k ptáčkovi nahoru", "k želvě"). Texts with values
/// inside are methods.
/// </summary>
internal static class MusicTexts
{
    public const string BandmasterHint = "Kos Bedřich";
    public const string Wanted = "Zmáčkni zelenou fajfku a začneme první lekcí.";
    public const string Again = "Vítej zpátky na hudební pasece! Kterou lekci zahrajeme?";
    public const string AllStamps =
        "Notový průkaz je plný! Lekce můžeš kdykoli zopakovat. A teď můžeš vybrat, co bude hrát zpívající silnice.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen jeď a poslouchej.";
    public const string Abandoned = "Lekce skončila, auto odjelo z paseky. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string ConcertAgain = "Koncert je u konce, ale bylo moc chyb. Zkus to ještě jednou!";
    public const string CardSpoken =
        "Notový průkaz je plný! A podívej, kdo přiletěl: datlík Ťukálek! Teď můžeš vybrat písničku zpívající silnice.";
    public const string NoCargo = "Nejdřív něco nalož na přívěs.";
    public const string NoAnimal = "Nejdřív si vezmi zvířátko z lavičky u brány.";
    public const string NoInstrument = "Nejdřív si vezmi nástroj v nástrojárně.";
    public const string NoBox = "Nejdřív najdi hrací skříňku. Poslouchej, kde hraje nejhlasitěji.";
    public const string BushEmpty = "Tady skříňka není. Poslouchej, odkud hraje hlasitěji.";
    public const string BoxFound = "Našel jsi hrací skříňku! Odvez ji ke kosíčatům do hnízda.";
    public const string BoxHome = "Skříňka je doma. Kosíčata usínají. Pšt!";
    public const string Asleep = "Kosíčata spí. Hrála jim kapela potichu.";
    public const string Steady = "Výborně, jel jsi do taktu se mnou!";
    public const string RoadSame = "Slyšíš? Písnička jde rychleji nebo pomaleji, ale pořád stejně nahlas.";
    public const string Tapped = "Ťuk!";
    public const string RhythmRight = "Přesně tak to datel ťukal!";
    public const string NoteRight = "Ano!";
    public const string TuneRight = "Zahrál jsi to celé! Kosíčata zpívají s tebou.";
    public const string ScaleRight = "Stupnice je celá, kapela je naladěná!";
    public const string ScaleStart = "Začni úplně dole, na nejhlubší liště.";
    public const string NoteValley = "Vyber písničku zpívající silnice";
    public const string RoadSongSpoken = "Písnička zpívající silnice.";
    public const string Steps = "Výborně!";
    public const string HighRule = "Ptáček zpívá vysoko, nahoře. Medvěd bručí hluboko, dole.";
    public const string WayRule = "Tóny můžou jít nahoru, dolů, nebo zůstat stejné.";
    public const string LoudRule = "Nahlas je jako velký buben. Potichu je jako hnízdo, kde spí kosíčata.";
    public const string TempoRule = "Rychle je jako zajíc, pomalu jako želva.";
    public const string RhythmRule = "Velká tečka je ta, dvě malé tečky jsou ti-ti.";
    public const string BandRule = "Každý nástroj zní jinak. Basa hraje nejhlouběji, triangl nejvýš.";
    public const string EchoRule = "Melodie je pár tónů za sebou. Zahraj je, jak šly.";

    public static string LessonSpoken(int lesson, bool stamped) =>
        (stamped ? "Zopakovat lekci: " : "Začít lekci: ") + LessonName(lesson);

    /// <summary>The names of the lessons, as the card reads them aloud.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Vysoko a hluboko",
            1 => "Nahoru a dolů",
            2 => "Nahlas a potichu",
            3 => "Rychle a pomalu",
            4 => "Ťuky ťuk",
            5 => "Kdo to hraje?",
            6 => "Ozvěna melodie",
            _ => "Velký koncert",
        };

    public static string Intro(int lesson) =>
        lesson switch
        {
            0 => "Tohle jsou tónové schody. Dole jsou hluboké tóny jako medvěd, nahoře vysoké jako ptáček. "
                + "Na každé liště zastav a poslouchej.",
            1 => "Tóny můžou jít nahoru jako po schodech, dolů, nebo zůstat stejné. Poslouchej, kam jdou.",
            2 => "Hudba může hrát nahlas, nebo potichu. Kosíčata nemůžou usnout. Pomůžeš mi?",
            3 => "Tohle je zpívající silnice. Čím rychleji jedeš, tím rychleji hraje.",
            4 => "Datel ťuká rytmus na strom. Postav se na pařez a ťukej po něm klávesou mluvení.",
            5 => "Muzikanti poztráceli nástroje! Všechny jsou v nástrojárně. Poznáš je podle zvuku?",
            6 => "Zapískám ti melodii a ty ji zahraješ na tónových schodech. Zastav na každé liště, jak jdou za sebou.",
            _ => "Velký koncert! Trochu ze všeho, bez nápovědy. Můžeš udělat nejvýš dvě chyby.",
        };

    public static string Animal(SingingAnimal animal) =>
        animal switch
        {
            SingingAnimal.Mouse => "myšku",
            SingingAnimal.Chick => "kuřátko",
            SingingAnimal.Bird => "ptáčka",
            SingingAnimal.Cow => "kravičku",
            SingingAnimal.Bear => "medvěda",
            _ => "žabáka",
        };

    /// <summary>The voice of a singing animal, said high or low by the game's voice.</summary>
    public static string Voice(SingingAnimal animal) =>
        animal switch
        {
            SingingAnimal.Mouse => "pí pí pí",
            SingingAnimal.Chick => "píp píp",
            SingingAnimal.Bird => "tí tí lí",
            SingingAnimal.Cow => "bůůů",
            SingingAnimal.Bear => "brum brum",
            _ => "kvák kvák",
        };

    public static string Instrument(Instrument instrument) =>
        instrument switch
        {
            Buildings.Instrument.Drum => "buben",
            Buildings.Instrument.Triangle => "triangl",
            Buildings.Instrument.Flute => "flétnu",
            Buildings.Instrument.Trumpet => "trumpetu",
            _ => "basu",
        };

    public static string Song(MusicSong song) =>
        song switch
        {
            MusicSong.Lullaby => "ukolébavku",
            MusicSong.Polka => "polku",
            MusicSong.Kubo => "Bratře Kubo",
            MusicSong.Star => "Hvězdičku",
            MusicSong.Joy => "Ódu na radost",
            _ => "Kukačku",
        };

    public static string SongButton(MusicSong song) => "Zpívající silnice hraje: " + Song(song);

    // ---- What Bedřich asks ----

    public const string AskLow = "Najdi nejhlubší tón. Zastav na liště, kde to bručí jako medvěd.";
    public const string AskHigh = "Najdi nejvyšší tón. Zastav na liště, kde to píská jako ptáček.";
    public const string AskHighOrLow =
        "Poslouchej tón. Je vysoký? Jeď nahoru k ptáčkovi. Je hluboký? Couvej dolů k medvědovi.";

    public static string AskAnimal(SingingAnimal animal, bool gold) =>
        $"Vezmi {Animal(animal)} z lavičky u brány a poslouchej, jak zpívá. Vysoko? Odvez ho nahoru. Hluboko? Dolů."
        + (gold ? " Lavička svítí." : "");

    public static string AskWay(bool gold) =>
        "Poslouchej tři tóny. Jdou nahoru? Jeď nahoru. Jdou dolů? Couvej dolů. Jsou stejné? Zůstaň stát."
        + (gold ? " Vydrž chvilku, ať je slyšíš celé." : "");

    public const string AskSameTone =
        "Poslouchej tón. Jeď po schodech nahoru a zastav na liště, která zní stejně.";
    public const string AskLoudOrQuiet =
        "Poslouchej buben. Hraje nahlas? Jeď k velkému bubnu. Hraje potichu? Jeď k hnízdu, kde spí kosíčata.";
    public const string AskBox =
        "Kosíčata nemůžou usnout bez hrací skříňky. Schoval jsem ji do keře. Poslouchej, kde hraje nejhlasitěji, "
        + "a tam zastav.";
    public const string AskListen = "Jeď po zpívající silnici a poslouchej. Zkus jet rychle a pak pomalu.";
    public const string AskSlow = "Kosíčata spí. Zahraj jim ukolébavku pomalu jako želva. Jeď celé kolo pomalinku.";
    public const string AskFast = "Zajíci tančí! Zahraj jim polku rychle jako zajíc. Jeď celé kolo rychle.";
    public const string AskSteady = "Hraj se mnou! Tleskám do taktu. Jeď tak, aby písnička šla s mým tleskáním.";
    public const string AskFastOrSlow =
        "Poslouchej kapelu. Hraje rychle? Zastav u zajíce. Hraje pomalu? Zastav u želvy.";

    public static string AskEcho(bool first) =>
        first
            ? "Postav se na pařez u datlova stromu. Datel zaťuká rytmus a ty ho ťukej po něm klávesou mluvení."
            : "Poslouchej datla a zaťukej to po něm.";

    public const string AskCard = "Datel zaťuká jednu kartičku. Zastav u té, kterou slyšíš.";

    public static string AskFetch(bool first) =>
        first
            ? "Poslouchej, který nástroj zahrál. Jeď do nástrojárny, každý nástroj tam zahraje. "
                + "Na tom, co zní stejně, zastav a odvez ho na pódium."
            : "Poslouchej další nástroj. Najdi ho v nástrojárně a odvez ho na pódium.";

    public const string AskLowest = "Kapela hraje celá. Kdo hraje nejhlouběji? Zastav před ním.";
    public const string AskHighest = "Kdo hraje nejvýš? Zastav před ním.";

    public static string AskMelody(int tones, MusicSong? song, bool gold) =>
        song is { } known
            ? $"Poznáš to? Začátek písničky {Song(known)}. Zahraj ho na schodech."
            : $"Poslouchej {Count(tones)} a zahraj je na schodech." + (gold ? " Lišty ti bliknou, kudy jet." : "");

    public const string AskScale = "Naladíme kapelu! Jeď po schodech od nejhlubší lišty až nahoru, jednu po druhé.";

    private static string Count(int tones) =>
        tones switch
        {
            2 => "dva tóny",
            3 => "tři tóny",
            4 => "čtyři tóny",
            _ => $"{tones} tónů",
        };

    // ---- What a stop did ----

    public const string LowRight = "Ano! Tohle je nejhlubší tón, bručí jako medvěd.";
    public const string HighRight = "Ano! Tohle je nejvyšší tón, píská jako ptáček.";

    public static string ToneWrong(bool higher) =>
        higher ? "Tahle lišta zní ještě výš. Jeď dolů." : "Tahle lišta zní ještě hlouběji. Jeď nahoru.";

    public static string EndRight(bool high) =>
        high ? "Ano, ten tón byl vysoko, jako ptáček!" : "Ano, ten tón byl hluboko, jako medvěd!";

    public static string EndWrong(bool high) =>
        high ? "Poslechni ještě jednou. Tohle zní hluboko, jako medvěd." : "Poslechni ještě jednou. Tohle zní vysoko.";

    public static string AnimalRight(SingingAnimal animal, bool high) =>
        high ? $"Ano, {Animal(animal)} zpívá vysoko!" : $"Ano, {Animal(animal)} zpívá hluboko!";

    public static string AnimalWrong(SingingAnimal animal, bool high) =>
        high
            ? $"Poslechni, {Animal(animal)} zpívá hluboko jako medvěd. Odvez ho dolů."
            : $"Poslechni, {Animal(animal)} zpívá vysoko jako ptáček. Odvez ho nahoru.";

    public static string Loaded(string what) => $"Na přívěsu je {what}.";

    public static string WayRight(ToneWay way) =>
        way switch
        {
            ToneWay.Up => "Ano, tóny šly nahoru!",
            ToneWay.Down => "Ano, tóny šly dolů!",
            _ => "Ano, tóny byly stejné, a tak jsi zůstal stát!",
        };

    public static string WayWrong(ToneWay went) =>
        went switch
        {
            ToneWay.Up => "Jel jsi nahoru, ale tóny šly jinak. Poslouchej znovu.",
            ToneWay.Down => "Jel jsi dolů, ale tóny šly jinak. Poslouchej znovu.",
            _ => "Poslouchej znovu.",
        };

    public const string SameRight = "Ano, tahle lišta zní stejně!";

    public static string SameWrong(bool higher) =>
        higher ? "Tvůj tón je vyšší. Jeď dolů." : "Tvůj tón je hlubší. Jeď nahoru.";

    public static string LoudRight(bool loud) => loud ? "Ano, bylo to nahlas, bum bum!" : "Ano, bylo to potichu. Pšt!";

    public static string LoudWrong(bool drum) =>
        drum ? "Poslouchej znovu. Hrálo to potichu, jako pro spící kosíčata." : "Poslouchej znovu. Hrálo to nahlas!";

    public static string TempoWrong(bool tooFast) =>
        tooFast ? "To bylo moc rychle. Zkus to ještě jednou, pomaleji." : "To bylo moc pomalu. Zkus to ještě jednou.";

    public static string TempoRight(bool slow) => slow ? "Krásně pomalu, jako želva!" : "Krásně rychle, jako zajíc!";

    public static string QuickRight(bool quick) =>
        quick ? "Ano, kapela hrála rychle jako zajíc!" : "Ano, kapela hrála pomalu jako želva!";

    public static string QuickWrong(bool hare) =>
        hare ? "Poslouchej znovu. Hrálo to pomalu." : "Poslouchej znovu. Hrálo to rychle.";

    public static string RhythmWrong(int taps, int wanted) =>
        taps < wanted ? "Ťuknutí bylo málo. Poslouchej znovu."
        : taps > wanted ? "Ťuknutí bylo moc. Poslouchej znovu."
        : "Skoro! Ti-ti musí být rychlejší než ta. Poslouchej znovu.";

    public const string CardRight = "Ano, přesně tuhle kartičku datel ťukal!";
    public const string CardWrong = "Tahle kartička zní jinak. Poslouchej znovu.";

    public static string InstrumentRight(Instrument instrument) =>
        $"Ano, to byl {InstrumentName(instrument)}! Muzikant hraje.";

    public static string InstrumentWrong(Instrument instrument) =>
        $"Poslouchej. {Capital(InstrumentName(instrument))} zní jinak. Vrať ho do nástrojárny a zkus jiný.";

    public static string InstrumentName(Instrument instrument) =>
        instrument switch
        {
            Buildings.Instrument.Drum => "buben",
            Buildings.Instrument.Triangle => "triangl",
            Buildings.Instrument.Flute => "flétna",
            Buildings.Instrument.Trumpet => "trumpeta",
            _ => "basa",
        };

    private static string Capital(string word) => char.ToUpperInvariant(word[0]) + word[1..];

    public static string MusicianRight(bool lowest) =>
        lowest ? "Ano, basa hraje nejhlouběji!" : "Ano, triangl hraje nejvýš!";

    public static string MusicianWrong(Instrument instrument) =>
        $"{Capital(InstrumentName(instrument))} to není. Poslouchej, jak hraje, a zkus jiného.";

    public static string NoteWrong(bool higher) =>
        higher
            ? "Tahle lišta je moc vysoko. Poslouchej znovu a začni od první."
            : "Tahle lišta je moc hluboko. Poslouchej znovu a začni od první.";

    // ---- The corner panel and the stamps ----

    public static string Note(MusicTaskKind kind) =>
        kind switch
        {
            MusicTaskKind.FindLow => "Najdi nejhlubší tón",
            MusicTaskKind.FindHigh => "Najdi nejvyšší tón",
            MusicTaskKind.HighOrLow => "Vysoko, nebo hluboko?",
            MusicTaskKind.Animal => "Zpívá zvířátko vysoko, nebo hluboko?",
            MusicTaskKind.Way => "Nahoru, dolů, nebo stejně?",
            MusicTaskKind.SameTone => "Najdi stejný tón",
            MusicTaskKind.LoudOrQuiet => "Nahlas, nebo potichu?",
            MusicTaskKind.MusicBox => "Najdi hrací skříňku podle sluchu",
            MusicTaskKind.Listen => "Jeď a poslouchej",
            MusicTaskKind.Slow => "Celé kolo pomalu",
            MusicTaskKind.Fast => "Celé kolo rychle",
            MusicTaskKind.Steady => "Celé kolo do taktu",
            MusicTaskKind.FastOrSlow => "Rychle, nebo pomalu?",
            MusicTaskKind.Echo => "Zaťukej rytmus po datlovi",
            MusicTaskKind.Card => "Která kartička to byla?",
            MusicTaskKind.Fetch => "Najdi nástroj podle zvuku",
            MusicTaskKind.Lowest => "Kdo hraje nejhlouběji?",
            MusicTaskKind.Highest => "Kdo hraje nejvýš?",
            MusicTaskKind.Melody => "Zahraj melodii na schodech",
            _ => "Stupnice nahoru",
        };

    public static string Coins(string what, int coins) => coins > 0 ? $"{what} +{coins} mincí" : what;

    public static string Stamp(int lesson, int coins) =>
        $"Nota do průkazu: {LessonName(lesson)}!" + (coins > 0 ? $" +{coins} mincí" : "");

    public static string StampSpoken(int lesson) => $"Nota do průkazu: {LessonName(lesson)}!";

    public static string Card(int coins) => Coins("Notový průkaz je plný! Datlík Ťukálek je tvůj.", coins);

    public static string RoadSong(MusicSong song) => $"Zpívající silnice teď hraje {Song(song)}.";

    // ---- At the ball of the dance meadow ----

    public const string BandAtBall = "Kos Bedřich a lesní kapela hrají k tanci!";
}
