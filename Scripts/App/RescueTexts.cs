using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the rescue station of the St. Bernard rescuer (<c>docs/RESCUE_PLAN.md</c>): what he says, what the
/// callers say, the notes of the corner panel for a parent who reads along and the flashes of the coins. They belong to
/// what lies beyond the old valley, but are a class of their own so that <see cref="OutlandTexts"/> stays under the
/// length of a file; texts with values inside are methods.
/// </summary>
internal static class RescueTexts
{
    public const string RescuerHint = "Bernardýn záchranář Barry";
    public const string Wanted = "Zmáčkni zelenou fajfku a pojedeme na první lekci.";
    public const string Again = "Vítej zpátky na stanici! Kterou lekci pojedeme?";
    public const string AllStamps =
        "Průkaz malého záchranáře je plný! Lekce můžeš kdykoli zopakovat. A modrý maják si můžeš dát na auto.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen jeď.";
    public const string Abandoned = "Lekce skončila, auto odjelo ze stanice. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string HungUp = "Telefon je položený a lekce skončila. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string BigAlarmAgain = "Velký poplach je za námi, ale bylo moc chyb. Zkus ho ještě jednou!";
    public const string CardSpoken =
        "Průkaz malého záchranáře je plný! Tady je tvůj odznak. A podívej, kdo vyběhl z garáže: štěně Flíček!";
    public const string Everyone =
        "A když nevíš, komu volat, zavolej jedna jedna dva. To pomůže vždycky. A všechna záchranná auta mají modrý maják.";
    public const string RealCalls =
        "Na tísňová čísla voláme jen tehdy, když se opravdu něco děje. Tady na stanici si to zkoušíme.";
    public const string DialAsk = "Vytoč číslo a zmáčkni zelené sluchátko.";
    public const string Only112 = "A když nevíš, komu volat? Vytoč číslo, které pomůže vždycky!";
    public const string SayWhat = "Řekni, co se stalo, kde to je a jak se jmenuješ.";
    public const string WaterAsk = "Nejdřív natankuj vodu u červeného hydrantu.";
    public const string Filled = "Cisterna je plná! Teď jeď k ohni a zastav u něj.";
    public const string FilledFind = "Cisterna je plná! Kde stoupá kouř? Jeď tam a zastav u ohně.";
    public const string WaterOut =
        "Voda došla a ještě to hoří! U cesty kousek odtud stojí hydrant. Natankuj a vrať se.";
    public const string FireOut =
        "Oheň je uhašený! Sirky a zapalovač patří dospělým. A když hoří, utíkej ven a neschovávej se.";
    public const string Ouch = "Au! Opatrně, prosím.";
    public const string Careful = "Opatrně, prosím, bolí ho to.";
    public const string Treated = "Hotovo, je obvázaný. Díky za opatrnou jízdu!";
    public const string TreatedRough = "Hotovo, je obvázaný. Příště jeď ještě opatrněji, ať ho nic nebolí.";
    public const string Search = "Poslouchej, odkud je slyšet pláč. Čím blíž, tím je hlasitější.";
    public const string Home =
        "Maminka je šťastná! Když se ztratíš, zůstaň stát. Řekni policistovi, jak se jmenuješ a kde bydlíš.";
    public const string Back = "Vrať se na stanici, telefon tam zvoní!";
    public const string NextCall = "Výborně! A telefon zvoní znovu.";
    public const string FindPlace = "Zkus to místo najít podle obrázku. Šipky přijdou za chvilku.";
    public const string BeaconOn = "Maják na autě svítí!";
    public const string BeaconOff = "Maják je dole.";
    public const string BeaconOnSpoken = "Dát maják na auto.";
    public const string BeaconOffSpoken = "Sundat maják z auta.";

    // The notes of the corner panel, for a parent who reads along.
    public const string NoteGarages = "Zastav před každými vraty.";
    public const string NoteDial = "Vytoč číslo na telefonu.";
    public const string NoteGarage = "Zastav před vraty, která svítí.";
    public const string NoteGarageAlone = "Zastav před vraty té služby.";
    public const string NoteWater = "Natankuj vodu u hydrantu.";
    public const string NoteFire = "Zastav u ohně, hadice stříká sama.";
    public const string NoteFind = "Najdi místo z obrázku.";
    public const string NotePatient = "Jeď pro zraněné zvířátko.";
    public const string NoteCarry = "Jeď opatrně na ošetřovnu.";
    public const string NoteSearch = "Hledej mládě podle pláče.";
    public const string NoteHome = "Odvez mládě domů.";
    public const string NoteBack = "Vrať se na stanici.";

    // The handsets of the phone, read aloud when highlighted.
    public const string DialSpoken = "Zelené sluchátko: zavolat.";
    public const string ClearSpoken = "Červené sluchátko: smazat číslo, nebo zavěsit.";

    /// <summary>The names of the seven lessons, in the order of <see cref="RescueLessonKind"/>.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Tři garáže",
            1 => "Volám o pomoc",
            2 => "Hoří!",
            3 => "Někdo se zranil",
            4 => "Ztracené mládě",
            5 => "Kde jsi?",
            _ => "Velký poplach",
        };

    /// <summary>What the St. Bernard says when a lesson begins.</summary>
    public static string Intro(int lesson) =>
        lesson switch
        {
            0 => "Tady jsou tři garáže. Zastav před každými vraty a uvidíš, kdo v nich bydlí.",
            1 => RealCalls + " Telefon zvoní! Poslouchej, co se stalo, a vytoč číslo.",
            2 => "Hasiči jezdí s cisternou plnou vody. Až zazvoní telefon, zavolej je.",
            3 => "Sanitka jezdí opatrně, aby zraněného nic nebolelo. Až zazvoní telefon, zavolej ji.",
            4 => "Policie pomáhá, když se někdo ztratí. Až zazvoní telefon, zavolej ji.",
            5 => "Kdo volá, neví, jak se to místo jmenuje. Řekne jen, co vidí kolem sebe. Dívej se dobře!",
            _ => "Velký poplach! Teď už bez nápovědy. " + RealCalls,
        };

    /// <summary>The services as the St. Bernard names them.</summary>
    public static string Service(RescueService service) =>
        service switch
        {
            RescueService.Fire => "hasiči",
            RescueService.Ambulance => "záchranka",
            _ => "policie",
        };

    /// <summary>The numbers said digit by digit, as a child dials them.</summary>
    /// <summary>
    /// A sound of the station as the game's voice says it, as a child would say it: the sirens, the phone, the busy
    /// tone, a door that stays shut, the water, the crying of a lost young one and a cry of pain.
    /// </summary>
    public static string Sound(RescueSound sound) =>
        sound switch
        {
            RescueSound.FireSiren => "Húúú, húúú, húúú, húúú!",
            RescueSound.AmbulanceSiren => "Tú tá, tú tá, tú tá, tú tá!",
            RescueSound.PoliceSiren => "Ijú, ijú, ijú, ijú!",
            RescueSound.Ring => "Crrr, crrr!",
            RescueSound.Busy => "Tú, tú, tú.",
            RescueSound.Knock => "Ťuk, ťuk.",
            RescueSound.Water => "Šplouch, šplouch!",
            RescueSound.Cry => "Bú hú hú, bú hú hú!",
            _ => "Au, au!",
        };

    public static string Spoken(string number) =>
        string.Join(" ", System.Linq.Enumerable.Select(number, digit => digit switch
                {
                    '0' => "nula",
                    '1' => "jedna",
                    '2' => "dva",
                    '3' => "tři",
                    '4' => "čtyři",
                    '5' => "pět",
                    '6' => "šest",
                    '7' => "sedm",
                    '8' => "osm",
                    _ => "devět",
                }));

    /// <summary>The colour of a service's door: "červená vrata".</summary>
    private static string Door(RescueService service) =>
        service switch
        {
            RescueService.Fire => "červená vrata",
            RescueService.Ambulance => "žlutá vrata",
            _ => "modrá vrata",
        };

    /// <summary>The garages lesson: who lives behind a door, what they do and their number.</summary>
    public static string Shown(RescueService service) =>
        service switch
        {
            RescueService.Fire =>
                "Tady bydlí hasiči. Hasí oheň a pomáhají, když je nebezpečí. Jejich číslo je jedna pět nula.",
            RescueService.Ambulance =>
                "Tady bydlí záchranka. Přijede, když se někdo zraní nebo je mu moc zle. Její číslo je jedna pět pět.",
            _ =>
                "Tady bydlí policie. Pomáhá, když se někdo ztratí nebo když se děje něco zlého. Její číslo je jedna pět osm.",
        };

    /// <summary>The wonders of the valley as a caller sees them: "Vidím obří muchomůrku."</summary>
    private static readonly string[] Seen =
    {
        "starý dub s dvířky",
        "skalní bránu",
        "zříceninu hradu",
        "obří muchomůrku",
        "kamenný kruh",
        "kostru dinosaura",
        "studánku pod stříškou",
        "strašáka v poli",
    };

    /// <summary>The wonders of the valley as a home: "Bydlím u obří muchomůrky."</summary>
    private static readonly string[] At =
    {
        "u starého dubu",
        "u skalní brány",
        "u zříceniny hradu",
        "u obří muchomůrky",
        "u kamenného kruhu",
        "u kostry dinosaura",
        "u studánky",
        "u strašáka v poli",
    };

    private static string Wonder(string[] names, int landmark) =>
        names[System.Math.Clamp(landmark, 0, names.Length - 1)];

    /// <summary>What a caller says when the phone is answered: who it is and what happened, and where by a wonder.</summary>
    public static string Situation(RescueCall call)
    {
        string what = call.Service switch
        {
            RescueService.Fire => "Haló, tady zajíc. Na poli hoří kupka sena!",
            RescueService.Ambulance => call.Animal == RescueAnimal.Duck
                ? "Haló, tady kachna. Uklouzla jsem a bolí mě noha!"
                : "Haló, tady ježek. Spadl jsem z kola a bolí mě tlapka!",
            _ => call.Animal switch
            {
                RescueAnimal.Fox => "Haló, tady paní lišková. Ztratilo se mi liščátko!",
                RescueAnimal.Duck => "Haló, tady paní kachna. Ztratilo se mi kachňátko!",
                _ => "Haló, tady paní zajícová. Ztratil se mi zajíček!",
            },
        };
        if (call.AtLandmark)
            what += $" Nevím, jak se to tady jmenuje. Vidím {Wonder(Seen, call.Place)}.";
        return what;
    }

    /// <summary>The operator answers the right number, and the St. Bernard says which door lights up.</summary>
    public static string DialRight(RescueService service, bool glow) =>
        (
            service switch
            {
                RescueService.Fire => "Hasiči, prosím!",
                RescueService.Ambulance => "Záchranka, prosím!",
                _ => "Policie, prosím!",
            }
        )
        + " "
        + SayWhat
        + " "
        + (glow ? $"Rozsvítila se {Door(service)}, jeď k nim!" : "Teď jeď k vratům té služby!");

    /// <summary>A number that was not the one wanted: the busy tone, who it reached, and what to ask.</summary>
    public static string DialWrong(string dialled, RescueService wanted, bool only112)
    {
        string reached = RescuePlans.ServiceOf(dialled) is { } service
            ? $"Tu tu tu. To je číslo {(service == RescueService.Fire ? "hasičů" : service == RescueService.Ambulance ? "záchranky" : "policie")}."
            : "Tu tu tu. Tohle číslo nikam nevede.";
        if (only112)
            return reached + " Zkus číslo, které pomůže vždycky: jedna jedna dva.";
        return reached
            + " "
            + wanted switch
            {
                RescueService.Fire => "Kdo hasí oheň? Hasiči mají jedna pět nula.",
                RescueService.Ambulance => "Kdo pomáhá, když někoho něco bolí? Záchranka má jedna pět pět.",
                _ => "Kdo hledá, co se ztratilo? Policie má jedna pět osm.",
            };
    }

    /// <summary>The car stopped in front of the door wanted.</summary>
    public static string GarageRight(RescueService service) =>
        "Vrata se otvírají! "
        + service switch
        {
            RescueService.Fire => "Teď jedeš s hasiči.",
            RescueService.Ambulance => "Teď jedeš se záchrankou.",
            _ => "Teď jedeš s policií.",
        };

    /// <summary>The car stopped in front of another door.</summary>
    public static string GarageWrong(RescueService wanted) =>
        $"Tahle vrata zůstanou zavřená. Potřebujeme {Service(wanted)}, to jsou {Door(wanted)}.";

    /// <summary>What the St. Bernard says once the car is a rescue car: where to go next.</summary>
    public static string Out(RescueCall call, bool arrows) =>
        call.Service switch
        {
            RescueService.Fire => WaterAsk,
            RescueService.Ambulance => arrows
                ? "Zlaté šipky tě dovedou k zraněnému zvířátku."
                : "Kde je to místo z obrázku? Jeď tam.",
            _ => Search,
        };

    /// <summary>The little animal is on the stretcher.</summary>
    public static string Loaded(RescueAnimal animal) =>
        (animal == RescueAnimal.Duck ? "Kachnu" : "Ježka")
        + " máme na nosítkách. Teď jeď opatrně na ošetřovnu, ať nic nebolí.";

    /// <summary>The young one is found and says where it lives.</summary>
    public static string Found(int home) =>
        $"Tady jsi! Neboj, odvezeme tě. Kde bydlíš? Bydlím {Wonder(At, home)}. Šipky tě tam dovedou.";

    public static string Stamp(int lesson, int coins) => Coins($"Razítko do průkazu: {LessonName(lesson)}!", coins);

    public static string StampSpoken(int lesson) => $"Výborně! Lekce {LessonName(lesson)} je hotová a máš razítko.";

    public static string Card(int coins) => Coins("Průkaz malého záchranáře je plný!", coins);

    /// <summary>A green check mark of the card, read aloud.</summary>
    public static string LessonSpoken(int lesson, bool stamped) =>
        stamped ? $"{LessonName(lesson)}. Razítko už máš, můžeš ji zopakovat." : $"{LessonName(lesson)}.";

    /// <summary>A flash of the coins a step paid.</summary>
    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;
}
