using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the shape yard of the giraffe crane driver (<c>docs/SHAPES_PLAN.md</c>): what she says, the notes
/// of the corner panel for a parent who reads along and the flashes of the coins. They belong to what lies beyond the
/// old valley, but are a class of their own so that <see cref="OutlandTexts"/> stays under the length of a file; texts
/// with values inside are methods. The names of the solids are given in each case a sentence needs.
/// </summary>
internal static class ShapeTexts
{
    public const string CraneHint = "Žirafa jeřábnice Žofie";
    public const string Wanted = "Zmáčkni zelenou fajfku a pojedeme na první lekci.";
    public const string Again = "Vítej zpátky na staveništi! Kterou lekci pojedeme?";
    public const string AllStamps =
        "Průkaz malého stavitele je plný! Lekce můžeš kdykoli zopakovat. A deska je tvoje, můžeš na ní stavět, co chceš.";
    public const string Busy = "Teď vezeš něco jiného. Až to dovezeš, přijeď za mnou.";
    public const string UnderWay = "Lekce běží! Jen jeď.";
    public const string Abandoned = "Lekce skončila, auto odjelo ze staveniště. Přijeď zase!";
    public const string Stopped = "Lekce skončila, přívěs je potřeba jinde. Přijeď zase!";
    public const string Repeated = "Lekce je zopakovaná!";
    public const string RepeatedSpoken = "Výborně, zase o kousek líp!";
    public const string HouseAgain = "Domeček stojí, ale bylo moc chyb. Zkus ho postavit ještě jednou!";
    public const string CardSpoken =
        "Průkaz malého stavitele je plný! Ježci mají domeček a podívej, kdo k tobě běží: žirafátko Kostička! A deska je teď tvoje.";
    public const string NoCargo = "Přívěs je prázdný. Nejdřív si něco nalož u police.";
    public const string TrailerFull = "Přívěs je plný, víc se nevejde.";
    public const string CellFull = "Tahle věž je už moc vysoká.";
    public const string HoleElsewhere = "Ježeček čeká u jiné díry. Ta svítí.";
    public const string Removed = "Hups, o jednu víc! Tu vezmu zpátky na přívěs.";
    public const string NotHere = "Tady žádná věž nemá být. Podívej se na plánek.";
    public const string TowersOfCubes = "Věže stavíme z malých kostiček. Jsou v bednách u plotu.";
    public const string PlanDone = "Věže sedí! Přesně podle plánku.";
    public const string ModelDone = "Věže jsou stejné jako na obrázku!";
    public const string NextPlan = "Uklidím desku a postavíme další.";
    public const string PatternRight = "Ano! Řada pokračuje.";
    public const string PatternPost = "Polož to na sloupek, který svítí.";
    public const string BuildRight = "Ano, to tam patří.";
    public const string BuildWrong = "Tohle tam nepatří. Podívej se na obrázek domečku.";
    public const string Built = "Domeček stojí! Teď ho jeď ukázat ježkům. Bydlí u silnice kousek vedle brány.";
    public const string Visited = "Ježci se stěhují do nového domečku! Děkují ti a mávají.";
    public const string Rule = "Co je kulaté, to se kutálí. Co má rovné stěny, to zůstane stát.";
    public const string KnockMore = "Tohle kuželky nesrazí. Zkus něco kulatého.";
    public const string FreeStart =
        "Deska je tvoje! Vozi si z polic, co chceš, a stav. Když zastavíš na desce s prázdným přívěsem, vezmu horní kus zpátky.";
    public const string FreeEnd = "Hezká stavba! Nechám ji tu stát.";
    public const string FreeSpoken = "Volné stavění.";
    public const string Under = "Já to nahoře zvednu a ty to podsuneš.";

    // The notes of the corner panel, for a parent who reads along.
    public const string NoteShelf = "Zastav u police s tímhle tělesem.";
    public const string NoteLoad = "Nalož těleso u police.";
    public const string NoteRamp = "Zastav nahoře u rampy.";
    public const string NotePrint = "Zastav na bílém místě.";
    public const string NoteHole = "Přivez těleso, které projde dírou, a zastav před ní.";
    public const string NotePlace = "Polož těleso na desku, kam patří.";
    public const string NoteTurn = "Projeď zlatým kruhem a zahni.";
    public const string NotePattern = "Doplň řadu na sloupcích.";
    public const string NotePlan = "Nalož kostičky u beden a stůj na poli, dokud věž nemá dost.";
    public const string NoteBuild = "Postav domeček podle obrázku.";
    public const string NoteVisit = "Jeď k ježkům za bránou.";
    public const string NoteFree = "Stav, co chceš.";

    /// <summary>The names of the lessons, in the order of the stamps.</summary>
    public static string LessonName(int lesson) =>
        lesson switch
        {
            0 => "Sklad tvarů",
            1 => "Co se kutálí",
            2 => "Otisky a díry",
            3 => "Na, pod, vedle",
            4 => "Doleva, doprava",
            5 => "Vzory",
            6 => "Věže podle plánku",
            7 => "Domeček pro ježky",
            _ => "Volné stavění",
        };

    public static string Intro(int lesson) =>
        lesson switch
        {
            0 => "Ve skladu má každé těleso svou polici. Ukážu ti je.",
            1 => "Na rampě zkusíme, co se kutálí a co ne. Dole stojí kuželky.",
            2 => "Každé těleso nechá v barvě jiný otisk. A ježečci u zdi chtějí něco prostrčit dírou.",
            3 => "Budeme stavět na desce. Poslouchej, kam co patří.",
            4 => "Doleva a doprava, jak sedíš v autě. Šipka v rohu ti ukáže, kam zahnout.",
            5 => "Na sloupcích stojí řada, která se opakuje. Poznáš, co bude dál?",
            6 => "Postavíme věže z malých kostiček. Kolik teček, tolik kostiček.",
            7 => "Ježci potřebují domeček. Postav ho podle obrázku, tentokrát beze zlatých polí.",
            _ => FreeStart,
        };

    // ---- The solids in their cases ----

    private static readonly string[] Nominative = { "krychle", "kvádr", "koule", "válec", "kužel", "střecha" };
    private static readonly string[] Accusative = { "krychli", "kvádr", "kouli", "válec", "kužel", "střechu" };
    private static readonly string[] Genitive = { "krychle", "kvádru", "koule", "válce", "kužele", "střechy" };
    private static readonly string[] Locative = { "krychli", "kvádru", "kouli", "válci", "kuželi", "střeše" };
    private static readonly string[] Instrumental = { "krychlí", "kvádrem", "koulí", "válcem", "kuželem", "střechou" };

    /// <summary>What each solid is like at home.</summary>
    private static readonly string[] Things =
    {
        "hrací kostka",
        "krabice od bot",
        "míč",
        "plechovka",
        "kornout zmrzliny",
        "stan",
    };

    private static readonly string[] Facts =
    {
        "Krychle má všechny stěny stejné, samé čtverce.",
        "Kvádr je jako natažená krychle. Jeho stěny jsou obdélníky.",
        "Koule nemá žádný roh ani hranu. Je kulatá ze všech stran.",
        "Válec je nahoře i dole kulatý a rovný.",
        "Kužel je dole kulatý a nahoře má špičku.",
        "Střecha má dvě šikmé stěny a vpředu trojúhelník.",
    };

    public static string Name(ShapeSolid solid) => Nominative[(int)solid];

    private static string Cap(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];

    private static readonly string[] ColorsFeminine = { "červená", "modrá", "žlutá", "zelená", "oranžová", "fialová" };
    private static readonly string[] ColorsAccusative =
    {
        "červenou",
        "modrou",
        "žlutou",
        "zelenou",
        "oranžovou",
        "fialovou",
    };

    /// <summary>A piece in the accusative: a little cube by its colour, a solid by its name.</summary>
    public static string PieceAccusative(ShapePiece piece, bool byColor) =>
        byColor ? $"{ColorsAccusative[(int)piece.Color]} kostičku" : Accusative[(int)piece.Solid];

    private static string PieceSpoken(ShapePiece piece, bool byColor) =>
        byColor ? ColorsFeminine[(int)piece.Color] : Nominative[(int)piece.Solid];

    // ---- The faces and the holes ----

    private static readonly string[] Faces = { "kruh", "čtverec", "trojúhelník", "obdélník" };
    private static readonly string[] HoleGenitive = { "kulaté", "čtvercové", "trojúhelníkové", "obdélníkové" };
    private static readonly string[] HoleInstrumental = { "Kulatou", "Čtvercovou", "Trojúhelníkovou", "Obdélníkovou" };

    public static string Face(ShapeHole face) => Faces[(int)face];

    // ---- What a task asks ----

    /// <summary>What the giraffe asks for a task, with the solid in the middle of the board where it counts.</summary>
    public static string Ask(ShapeTask task, ShapePiece anchor, ShapePiece[] row)
    {
        int s = (int)task.Solid;
        switch (task.Kind)
        {
            case ShapeTaskKind.Shelf:
                return $"Najdi {Accusative[s]} a zastav u police. {Cap(Nominative[s])} je jako {Things[s]}.";
            case ShapeTaskKind.Try:
                return $"Nalož {Accusative[s]} a zastav nahoře u rampy. Uvidíme, co udělá.";
            case ShapeTaskKind.Knock:
                return "Teď sraz kuželky! Přivez něco, co se kutálí, a zastav u rampy.";
            case ShapeTaskKind.Print:
                return $"Přivez {Accusative[s]} a zastav na bílém místě. Uvidíme, jaký otisk nechá.";
            case ShapeTaskKind.Hole:
                return $"Ježeček čeká u {HoleGenitive[(int)task.Hole]} díry. Přivez něco, co jí projde, a zastav před ní.";
            case ShapeTaskKind.Place:
                return $"Přivez {Accusative[s]}. Patří {Where(task.Relation, anchor)}."
                    + (task.Relation == ShapeRelation.Under ? " " + Under : "");
            case ShapeTaskKind.Turn:
                return task.Left
                    ? "Projeď zlatým kruhem a zahni doleva, kam ukazuje šipka!"
                    : "Projeď zlatým kruhem a zahni doprava, kam ukazuje šipka!";
            case ShapeTaskKind.Pattern:
            {
                var shown = row.Take(task.Post).Select(piece => PieceSpoken(piece, task.ByColor));
                return $"Poslouchej řadu: {string.Join(", ", shown)}… Co bude dál? Přivez to a polož to na sloupek, který svítí.";
            }
            case ShapeTaskKind.Plan:
                return task.Model
                    ? "Postav stejné věže, jako jsou na obrázku. Spočítej, kolik mají kostiček."
                    : "Postav věže podle plánku. Kolik teček, tolik kostiček. Kostičky ti naložím u beden.";
            case ShapeTaskKind.Build:
                return "Postav domeček podle obrázku: krychli se střechou, kvádr se střechou a věž z válce a kužele.";
            default:
                return "";
        }
    }

    /// <summary>Where a piece belongs against the solid in the middle: "na válec", "vedle válce".</summary>
    public static string Where(ShapeRelation relation, ShapePiece anchor)
    {
        int a = (int)anchor.Solid;
        return relation switch
        {
            ShapeRelation.On => $"na {Accusative[a]}",
            ShapeRelation.Under => $"pod {Accusative[a]}",
            ShapeRelation.Beside => $"vedle {Genitive[a]}",
            ShapeRelation.Front => $"před {Accusative[a]}, blíž k bráně",
            ShapeRelation.Behind => $"za {Accusative[a]}, blíž ke mně",
            ShapeRelation.Left => $"vlevo od {Genitive[a]}, jak to vidíš od brány",
            _ => $"vpravo od {Genitive[a]}, jak to vidíš od brány",
        };
    }

    /// <summary>Where a piece now stands: "na válci", "pod válcem".</summary>
    private static string Stands(ShapeRelation relation, ShapePiece anchor)
    {
        int a = (int)anchor.Solid;
        return relation switch
        {
            ShapeRelation.On => $"na {Locative[a]}",
            ShapeRelation.Under => $"pod {Instrumental[a]}",
            ShapeRelation.Beside => $"vedle {Genitive[a]}",
            ShapeRelation.Front => $"před {Instrumental[a]}",
            ShapeRelation.Behind => $"za {Instrumental[a]}",
            ShapeRelation.Left => $"vlevo od {Genitive[a]}",
            _ => $"vpravo od {Genitive[a]}",
        };
    }

    // ---- What happened ----

    public static string ShelfRight(ShapeSolid solid) => $"Ano, to je {Nominative[(int)solid]}! {Facts[(int)solid]}";

    public static string ShelfWrong(ShapeSolid at, bool bin, ShapeSolid wanted) =>
        bin
            ? $"To jsou malé kostičky. Hledáme {Accusative[(int)wanted]}."
            : $"To je {Nominative[(int)at]}. Hledáme {Accusative[(int)wanted]}.";

    public static string Loaded(ShapePiece piece) => $"Nakládám {Accusative[(int)piece.Solid]}.";

    /// <summary>A number said aloud while cubes are counted: "jedna", "dvě"…</summary>
    public static string Count(int n) =>
        n switch
        {
            1 => "Jedna.",
            2 => "Dvě.",
            3 => "Tři.",
            4 => "Čtyři.",
            5 => "Pět.",
            _ => $"{n}.",
        };

    public static string Rolled(ShapeSolid solid, int knocked)
    {
        string name = Cap(Nominative[(int)solid]);
        if (solid == ShapeSolid.Cone)
            return "Kužel se kutálí do kolečka, kolem své špičky. Kuželky nesrazí.";
        if (!ShapePlans.RollsStraight(solid))
            return $"{name} se nekutálí. Má rovné stěny, a tak zůstane stát.";
        string fell = knocked switch
        {
            1 => "Spadla jedna kuželka.",
            2 => "Spadly dvě kuželky.",
            3 => "Spadly tři kuželky.",
            4 => "Spadly čtyři kuželky.",
            _ => $"Spadlo {knocked} kuželek.",
        };
        return $"{name} se kutálí! Bum! {fell}";
    }

    public static string TryWrong(ShapeSolid wanted) => $"Teď jsem ale chtěla {Accusative[(int)wanted]}.";

    public static string Printed(ShapeSolid solid) =>
        $"{Cap(Nominative[(int)solid])} nechá otisk: {Faces[(int)ShapePlans.Print(solid)]}!";

    public static string HoleRight(ShapeSolid solid, ShapeHole hole) =>
        $"Prošlo to! {HoleInstrumental[(int)hole]} dírou projde {Nominative[(int)solid]}.";

    public static string HoleWrong(ShapeSolid solid, ShapeHole hole) =>
        $"Ťuk! {Cap(Nominative[(int)solid])} se do {HoleGenitive[(int)hole]} díry nevejde.";

    public static string Placed(ShapeTask task, ShapePiece anchor) =>
        $"Ano! {Cap(Nominative[(int)task.Solid])} je {Stands(task.Relation, anchor)}.";

    public static string WrongPiece(ShapeSolid wanted) => $"Tohle sem nepatří. Přivez {Accusative[(int)wanted]}.";

    public static string WrongPlace(ShapeTask task, ShapePiece anchor) =>
        $"Tady ne. {Cap(Nominative[(int)task.Solid])} patří {Where(task.Relation, anchor)}.";

    public static string PatternWrong(ShapePiece[] row, ShapeTask task)
    {
        var shown = row.Take(task.Post).Select(piece => PieceSpoken(piece, task.ByColor));
        return $"To sem nepatří. Poslouchej: {string.Join(", ", shown)}…";
    }

    public static string Turned(bool left) => left ? "Ano, doleva! Výborně." : "Ano, doprava! Výborně.";

    public static string TurnWrong(bool drivenLeft) =>
        drivenLeft ? "To bylo doleva. Zkus to znovu, teď doprava!" : "To bylo doprava. Zkus to znovu, teď doleva!";

    public static string Straight(bool wantedLeft) =>
        wantedLeft ? "Auto jelo rovně. Zkus v kruhu zahnout doleva." : "Auto jelo rovně. Zkus v kruhu zahnout doprava.";

    public static string Stamp(int lesson, int coins) => Coins($"Razítko do průkazu: {LessonName(lesson)}!", coins);

    public static string StampSpoken(int lesson) => $"Výborně! Lekce {LessonName(lesson)} je hotová a máš razítko.";

    public static string Card(int coins) => Coins("Průkaz malého stavitele je plný!", coins);

    /// <summary>A green check mark of the card, read aloud.</summary>
    public static string LessonSpoken(int lesson, bool stamped) =>
        stamped ? $"{LessonName(lesson)}. Razítko už máš, můžeš ji zopakovat." : $"{LessonName(lesson)}.";

    /// <summary>A flash of the coins a step paid.</summary>
    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;

    /// <summary>A sound of the yard as the game's voice says it.</summary>
    public static string Sound(ShapeSound sound) =>
        sound switch
        {
            ShapeSound.Knock => "Ťuk, ťuk.",
            ShapeSound.Roll => "Kutálí, kutálí.",
            ShapeSound.Crash => "Bum!",
            ShapeSound.Drop => "Cvak.",
            _ => "Šup.",
        };

    // ---- The free building ----

    private static readonly bool[] Feminine = { true, false, true, false, false, true };
    private static readonly string[] Few = { "krychle", "kvádry", "koule", "válce", "kužele", "střechy" };
    private static readonly string[] Many = { "krychlí", "kvádrů", "koulí", "válců", "kuželů", "střech" };

    /// <summary>What stands on the board, said by the giraffe after the free building: "Máš tam dvě koule a jeden válec."</summary>
    public static string Describe(IEnumerable<ShapePiece> pieces)
    {
        var counts = pieces.GroupBy(piece => piece.Solid).OrderBy(group => group.Key).ToList();
        if (counts.Count == 0)
            return "Deska je prázdná. Přijeď si zase něco postavit!";
        var parts = counts.Select(group =>
        {
            int s = (int)group.Key,
                n = group.Count();
            string number = n switch
            {
                1 => Feminine[s] ? "jedna" : "jeden",
                2 => Feminine[s] ? "dvě" : "dva",
                3 => "tři",
                4 => "čtyři",
                _ => n.ToString(),
            };
            string noun =
                n == 1 ? Nominative[s]
                : n < 5 ? Few[s]
                : Many[s];
            return $"{number} {noun}";
        });
        var list = parts.ToList();
        string joined = list.Count == 1 ? list[0] : string.Join(", ", list.Take(list.Count - 1)) + " a " + list[^1];
        return $"{FreeEnd} Máš tam {joined}.";
    }
}
