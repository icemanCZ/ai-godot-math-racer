using System;
using System.IO;
using Godot;
using MathRacer.App;
using MathRacer.Saves;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the games kept in slots, in a folder of the capture and never the player's: "slots" the title
/// screen with a game that has gone far, a game whose file does not load and an empty card, "slots-parents" the
/// parents' panel, "slots-history" the older versions of the first game and "slots-quizzes" its questions.
/// </summary>
internal static class SlotCaptures
{
    internal static void Stage(Game game, string view)
    {
        string root = DiagnosticArtifacts.PathFor("slot-captures");
        if (Directory.Exists(root))
            Directory.Delete(root, true);
        var slots = new SaveSlots(root);
        string fixtures = ProjectSettings.GlobalizePath("res://Tests/Saves/v5");
        Directory.CreateDirectory(slots.Folder(1));
        File.Copy(Path.Combine(fixtures, "progress-rich.json"), slots.SavePath(1));
        for (int hours = 1; hours <= 4; hours++)
        {
            File.SetLastWriteTime(slots.SavePath(1), DateTime.Now.AddHours(-hours * 20));
            slots.Snapshot(1);
        }
        File.SetLastWriteTime(slots.SavePath(1), DateTime.Now.AddMinutes(-12));
        Directory.CreateDirectory(slots.Folder(2));
        File.WriteAllText(slots.SavePath(2), "{ broken");
        slots.LastPlayed = 1;
        SaveStore.UseSlots(slots);
        switch (view)
        {
            case "slots-parents":
                game.ShowParents();
                break;
            case "slots-history":
                game.ShowSlotHistory(1);
                break;
            case "slots-quizzes":
                game.ShowSlotQuizzes(1);
                break;
            default:
                game.ShowTitle();
                break;
        }
    }
}
