using MathRacer.Buildings;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): what the rooster referee Kryštof says,
/// the notes of the score panel for a parent who reads along and the flashes of the coins. The first car plays on the
/// orange goal and keeps the blue one, the second the other way round. Texts with values inside are methods.
/// </summary>
internal static class FootballTexts
{
    public const string RefereeHint = "Kohout rozhodčí Kryštof";
    public const string ComeInTwo =
        "Fotbal se hraje ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře vpravo rozdělí obrazovku.";
    public const string Wanted =
        "První autíčko brání modrou branku a střílí do oranžové. Druhé autíčko brání oranžovou a střílí do modré. Kdo dá pět gólů, vyhrál. Zmáčkněte zelenou fajfku!";
    public const string Again = "Jé, fotbalisti! Dáme další zápas?";
    public const string Busy = "Teď vezete něco jiného. Až to dovezete, přijeďte si zahrát.";
    public const string UnderWay = "Zápas běží! Hrajte.";
    public const string Kickoff = "Na svá místa! Tři, dva, jedna…";
    public const string Whistle = "Píííp! Hrajte!";
    public const string ThrownIn = "Míč se zasekl. Vhazuju ho zpátky doprostřed!";
    public const string Miss = "Tyčka! Gól neplatí.";
    public const string Abandoned = "Zápas skončil, obě autíčka odjela z hřiště. Přijeďte zase!";
    public const string Stopped = "Zápas skončil, je potřeba jinde. Přijeďte zase!";
    public const string Parted = "Zápas skončil, druhé autíčko odjelo. Fotbal hrajeme jen ve dvou!";
    public const string Chick = "A podívejte, kdo za vámi běží: kuřátko Míček!";
    public const string StartSpoken = "Hrajeme! Zápas do pěti gólů.";
    public const string PanelTitle = "Fotbal do pěti gólů";
    public const string NotePlay = "Do oranžové branky střílí první autíčko, do modré druhé.";
    public const string NoteGoal = "Gól platí, až střelec vyřeší úkol.";
    public const string NoteKickoff = "Výkop! Míč je na středu.";

    /// <summary>A car named as the children know it: the first car or the second.</summary>
    public static string Car(bool first) => first ? "první autíčko" : "druhé autíčko";

    private static string CarCapital(bool first) => first ? "První autíčko" : "Druhé autíčko";

    /// <summary>The goal is in, and its scorer must answer for it to count.</summary>
    public static string Goal(bool first) => $"Píííp! Gól pro {Car(first)}! Ale platí, jen když vyřešíš úkol.";

    /// <summary>The answer was right: the goal counts.</summary>
    public static string Counted(bool first, int firstGoals, int secondGoals) =>
        $"Správně! Gól platí. {Score(firstGoals, secondGoals)}";

    /// <summary>The answer was wrong: the goal does not count, and the right answer if it can be said.</summary>
    public static string Missed(string? right) =>
        right == null ? $"{Miss} Zkusíte to znovu." : $"{Miss} Správně bylo {right}.";

    /// <summary>The score as the referee says it.</summary>
    public static string Score(int first, int second) =>
        first == second ? $"Stav je {first} : {second}, nerozhodně."
        : first > second ? $"Stav je {first} : {second} pro první autíčko."
        : $"Stav je {first} : {second} pro druhé autíčko.";

    /// <summary>The match is won.</summary>
    public static string Won(bool first, int firstGoals, int secondGoals) =>
        $"Konec zápasu! {CarCapital(first)} vyhrálo {firstGoals} : {secondGoals}. Oba jste hráli skvěle!";

    /// <summary>The flash of a won match with its coins.</summary>
    public static string WonFlash(bool first, int coins) => Coins($"Vyhrálo {Car(first)}!", coins);

    /// <summary>The flash of a counted goal with its coins.</summary>
    public static string GoalFlash(bool first, int coins) => Coins($"Gól pro {Car(first)}!", coins);

    public static string Coins(string what, int coins) => coins > 0 ? $"{what}  +{coins}" : what;

    /// <summary>The panel's line of matches played and the last result.</summary>
    public static string Played(int matches, int first, int second) =>
        matches == 0
            ? "Ještě jste spolu nehráli."
            : $"Odehrané zápasy: {matches}. Poslední zápas skončil {first} : {second}.";

    /// <summary>How the panel's green check mark is read aloud.</summary>
    public const string StartButton = "Začít zápas do pěti gólů";

    /// <summary>The note of the wider goal, when one car leads by two or more.</summary>
    public static string Wide(bool firstLeads) =>
        $"{CarCapital(firstLeads)} vede, a tak má jeho branka víc místa. Dohánějte!";
}
