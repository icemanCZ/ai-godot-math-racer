using System.Linq;
using MathRacer.Quizzes;

namespace MathRacer.App;

/// <summary>
/// The Czech texts of the questions of left and right (<see cref="SideChallenge"/>): what the voice asks, what it says
/// after a wrong answer and how the buttons are read aloud. As on the dance meadow, left is the heart ("srdíčko") and
/// right the hand that holds the pencil ("tužka"). A button never says the side it lies on, or the answer would be
/// heard by pointing at the buttons one after another.
/// </summary>
internal static class SideTexts
{
    /// <summary>The name of the kind of question in the garage.</summary>
    public const string Title = "Vlevo a vpravo";

    public const string Instruction = "nejprve poznala, kde je vlevo a kde vpravo";
    public const string Reminder = "Vlevo máš srdíčko, vpravo ruku s tužkou.";
    public const string InLeftHand = "v levé ruce";
    public const string InRightHand = "v pravé ruce";
    public const string Arrow = "šipka";

    /// <summary>What the voice asks.</summary>
    public static string Question(SideChallenge question) =>
        question.Task switch
        {
            SideTask.Row => $"Ťukni na {(question.Ordinal == 1 ? "první" : "druhý")} obrázek "
                + (question.Left ? "zleva." : "zprava."),
            SideTask.Pair => $"Ťukni na {(question.Left ? "levou" : "pravou")} {Accusative(question.Thing)}.",
            SideTask.Turn => $"Ťukni na šipku, která zatáčí {(question.Left ? "doleva" : "doprava")}.",
            _ => "Ve které ruce drží holčička balónek?",
        };

    /// <summary>What a character says when it asks: who wants it, and the question itself.</summary>
    public static string Asked(string name, SideChallenge question) =>
        $"{name} chce, abys {Instruction}. {Question(question)}";

    /// <summary>After a wrong answer: the heart and the pencil once more, and the new question.</summary>
    public static string Missed(SideChallenge question) =>
        $"Ajaj, to není správně. {Reminder} {Question(question)}";

    /// <summary>How the button of a choice is read aloud: what it shows, never on which side it lies.</summary>
    public static string Choice(SideChallenge question, int choice) =>
        question.Task switch
        {
            SideTask.Row => PictureName(question.Items[choice]),
            SideTask.Pair => question.Thing == "shoe" ? "bota" : "rukavice",
            SideTask.Turn => Arrow,
            _ => choice == 0 ? InLeftHand : InRightHand,
        };

    private static string Accusative(string thing) => thing == "shoe" ? "botu" : "rukavici";

    private static string PictureName(string id) =>
        SyllableChallengeGenerator.Words.FirstOrDefault(word => word.Id == id)?.Segmented.Replace("-", "") ?? "";
}
