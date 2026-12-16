using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the garden maze for two (<c>docs/MAZE_PLAN.md</c>): what the goat gardener Bertík says, the notes
/// of the panel at the top for a parent who reads along and the flashes of the coins. The first car takes the blue path
/// on the left, the second the orange path on the right. Texts with values inside are methods.
/// </summary>
internal static class MazeTexts
{
    public const string GardenerHint = "Kozel zahradník Bertík";
    public const string ComeInTwo =
        "Bludiště se jezdí ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře vpravo rozdělí obrazovku.";
    public const string Wanted =
        "První autíčko jede modrou cestou, druhé oranžovou. Branku na své cestě si neotevřete sami: otevře vám ji kamarád, když najede na správnou dlaždici. Zmáčkněte zelenou fajfku!";
    public const string Again = "Mééé, zase vy! Projedeme další zahradu?";
    public const string AllStamps = "Máte všechna razítka! Ve volné zahradě jsou pokaždé nová čísla.";
    public const string Busy = "Teď vezete něco jiného. Až to dovezete, přijeďte do bludiště.";
    public const string UnderWay = "Bludiště běží! Jeďte ke svým brankám.";
    public const string Abandoned = "Bludiště skončilo, obě autíčka odjela ze zahrady. Přijeďte zase!";
    public const string Stopped = "Bludiště skončilo, je potřeba jinde. Přijeďte zase!";
    public const string Parted = "Bludiště skončilo, druhé autíčko odjelo. Bludiště jezdíme jen ve dvou!";
    public const string Wrong = "Mé! Tahle dlaždice dá jiné číslo. Zkus jinou.";
    public const string Courtyard = "Jedno autíčko je u truhly! Počkáme na kamaráda.";
    public const string Kid = "A podívejte, kdo za vámi běží: kůzlátko Mekulka!";
    public const string FreeSpoken = "Volná zahrada, pokaždé nová čísla";
    public const string NoteCourtyard = "Obě autíčka do dvorku k truhle!";
    public const string Repeated = "Zahrada je znovu projetá!";
    public const string RepeatedSpoken = "Výborně, zase jste to projeli!";

    private static readonly string[] Names = { "Stejné číslo", "Plus", "Plus a mínus", "Volná zahrada" };

    private static readonly string[] Intros =
    {
        "Zahrada Stejné číslo. Na brance je číslo a tečky. Kamarád najde dlaždici se stejným číslem.",
        "Zahrada Plus. Na brance je číslo. Kamarád najde dlaždici s příkladem, který dá tohle číslo.",
        "Zahrada Plus a mínus. Příklady sčítají i odčítají. Najděte ten, který dá číslo na brance.",
        "Volná zahrada! Tři branky na každé cestě a pokaždé nová čísla.",
    };

    /// <summary>A car named as the children know it: the first car or the second.</summary>
    public static string Car(bool first) => first ? "první autíčko" : "druhé autíčko";

    private static string CarCapital(bool first) => first ? "První autíčko" : "Druhé autíčko";

    /// <summary>A path by its colour.</summary>
    public static string Path(bool first) => first ? "modrá cesta" : "oranžová cesta";

    public static string Name(MazeGardenKind kind) => Names[(int)kind];

    public static string Intro(MazeGardenKind kind) => Intros[(int)kind];

    /// <summary>Who begins: the first car waits at its gate, and the second opens it.</summary>
    public static string Begin => "Na start! První autíčko jede k modré brance, druhé hledá dlaždici.";

    /// <summary>The green check mark of a garden, read aloud.</summary>
    public static string GardenSpoken(MazeGardenKind kind, bool stamped) =>
        stamped ? $"Zahrada {Name(kind)}, znovu" : $"Zahrada {Name(kind)}";

    /// <summary>A car came to its closed gate: the other car looks for the plate.</summary>
    public static string Waiting(bool first, int target) =>
        $"{CarCapital(first)} čeká u branky s číslem {target}. {CarCapital(!first)}, najdi dlaždici, která dá {target}!";

    /// <summary>The note of the panel at the top while a gate waits for its plate.</summary>
    public static string Note(bool first, int target) =>
        $"Branka {Car(first)} je zavřená: {target}. {CarCapital(!first)} hledá dlaždici.";

    /// <summary>A gate opened: the plate that opened it and the coins.</summary>
    public static string Opened(bool first, string face, int target) =>
        $"Ano! {face} je {target}. Branka {Car(first)} se otvírá!";

    public static string OpenedFlash(int coins) => $"Branka se otevřela! +{coins} mincí";

    /// <summary>The next gate is the other car's, or all are open.</summary>
    public static string Next(bool first) => $"Teď čeká {Car(first)} u své další branky.";

    public const string AllOpen = "Všechny branky jsou otevřené! Jeďte obě do dvorku k truhle.";

    /// <summary>The chest opens: a garden of the card or the free play.</summary>
    public static string Chest(int coins) => $"Truhla je otevřená! +{coins} mincí";

    public static string Stamp(MazeGardenKind kind, int coins) =>
        coins > 0 ? $"Razítko za zahradu {Name(kind)}! +{coins} mincí" : $"Razítko za zahradu {Name(kind)}!";

    public static string StampSpoken(MazeGardenKind kind) =>
        $"Truhla se otvírá! Zahrada {Name(kind)} má razítko. Výborně, dvojko!";

    public static string Card(int coins) => coins > 0 ? $"Celá karta zahrad! +{coins} mincí" : "Celá karta zahrad!";

    public const string CardSpoken =
        "Truhla se otvírá a vaše karta je plná! Teď můžete jezdit volnou zahradu s novými čísly.";

    public const string FreeSpokenDone = "Truhla se otvírá! Volná zahrada je projetá.";

    /// <summary>The number on a gate's board: the number and its dots under it.</summary>
    public static string Board(int target) => target > 0 ? $"{target}\n{new string('●', target)}" : $"{target}";

    /// <summary>The panel of the card: the gardens with a stamp.</summary>
    public static string Stamps(int done) => $"Razítka: {done} z {MazePlans.Gardens}";
}
