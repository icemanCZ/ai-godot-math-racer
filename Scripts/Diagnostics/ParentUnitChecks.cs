using System;
using System.IO;
using System.Linq;
using Godot;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The choices of the parents' panel (<see cref="ParentOptions"/>) without a scene, run by <see cref="UnitChecks"/>:
/// everything is on until a parent switches it off, a missing, broken or partial file gives the defaults of what it
/// does not name, a choice comes back as it was written; the day that stands still, the night that goes on to the
/// morning, and no storm the weather brings by itself.
/// </summary>
internal static class ParentUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var defaults = new ParentOptions();
        check(
            defaults.DayCycle && defaults.SeasonCycle && defaults.Storms,
            "ParentOptions: the day, the seasons and the storms come as they always did until a parent says otherwise"
        );
        var choices = Enum.GetValues<ParentChoice>();
        check(
            choices.All(choice =>
                !defaults.Toggled(choice).Get(choice)
                && defaults.Toggled(choice).Toggled(choice) == defaults
                && choices.Where(other => other != choice).All(other => defaults.Toggled(choice).Get(other))
            ),
            "ParentOptions: a button switches its own choice and leaves the others"
        );

        string folder = DiagnosticArtifacts.PathFor("unit-checks/parents");
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        string path = Path.Combine(folder, "rodice.json");
        check(ParentOptions.Read(path) == defaults, "ParentOptions: with no file everything is on");
        var written = defaults.Toggled(ParentChoice.DayCycle).Toggled(ParentChoice.Storms);
        check(
            written.Write(path) && ParentOptions.Read(path) == written && !File.Exists(path + ".tmp"),
            "ParentOptions: the choices come back as they were kept"
        );
        check(
            defaults.Write(path) && ParentOptions.Read(path) == defaults,
            "ParentOptions: a choice switched back on is kept on"
        );
        File.WriteAllText(path, "{ not json");
        check(ParentOptions.Read(path) == defaults, "ParentOptions: a file that does not read gives the defaults");
        File.WriteAllText(path, "{\"SeasonCycle\":false}");
        check(
            ParentOptions.Read(path) == defaults with { SeasonCycle = false },
            "ParentOptions: a file that names one choice keeps the defaults of the others"
        );
        var slots = new SaveSlots(folder);
        slots.Options = written;
        check(slots.Options == written, "SaveSlots: the parents' choices are kept beside the games");

        CheckSlotQuizzes(check, Path.Combine(folder, "slots"));

        float noon = Weather.StartOf(DayTime.Evening) / 2;
        check(
            Weather.Advance(noon, 100, true) == (noon + 100, false)
                && Weather.Advance(Weather.DayLength - 1, 2, true) == (1, true),
            "Weather: the clock goes round by itself and the morning comes after the night"
        );
        check(
            Weather.Advance(noon, 5000, false) == (noon, false) && Weather.Advance(0, 1, false) == (0, false),
            "Weather: with the day held the clock stands still in the day"
        );
        float night = Weather.StartOf(DayTime.Night);
        var later = Weather.Advance(night, 100, false);
        var morning = Weather.Advance(Weather.DayLength - 10, 500, false);
        check(
            later == (night + 100, false) && morning == (0, true) && Weather.TimeAt(morning.Clock) == DayTime.Day,
            "Weather: a night that came while the day is held goes on to the morning and stops there"
        );

        bool noStorms = true,
            same = true;
        foreach (var season in Year.Order)
            for (float roll = 0; roll < 1; roll += .01f)
            {
                noStorms &= Year.Roll(season, roll, false) != WeatherKind.Storm;
                same &= Year.Roll(season, roll, true) == Year.Roll(season, roll);
                if (Year.Roll(season, roll) == WeatherKind.Storm)
                    noStorms &= Year.Roll(season, roll, false) == WeatherKind.Rain;
            }
        check(
            noStorms && same,
            "Year: with no storms the weather rains where it would storm, and is otherwise the same"
        );
    }

    /// <summary>
    /// The questions of a saved game as the parents' panel changes them (<see cref="SaveSlots.SetQuizzes"/>): a save of
    /// an older version is kept aside first and loads changed, the card keeps its time, the last kind cannot go, and an
    /// empty slot or a file that does not load is never written.
    /// </summary>
    private static void CheckSlotQuizzes(Action<bool, string> check, string root)
    {
        var slots = new SaveSlots(root);
        string fixture = Path.Combine(ProjectSettings.GlobalizePath("res://Tests/Saves"), "v3", "exploring.json");
        Directory.CreateDirectory(slots.Folder(1));
        File.Copy(fixture, slots.SavePath(1));
        var played = new DateTime(2026, 12, 1, 17, 30, 0);
        File.SetLastWriteTime(slots.SavePath(1), played);
        var types = QuizType.Letters | QuizType.Claps;
        check(
            slots.SetQuizzes(1, types, true)
                && slots.Describe(1) is { State: SlotState.Ready, Data.Quiz: var quiz }
                && quiz.EnabledTypes() == types
                && quiz.ThreeTermMath,
            "SaveSlots: the parents' panel gives a game of an older version other questions, and it still loads"
        );
        string kept = Path.Combine(slots.Folder(1), "progress.v3.bak");
        check(
            File.Exists(kept) && File.ReadAllBytes(kept).SequenceEqual(File.ReadAllBytes(fixture)),
            "SaveSlots: the save of the older version is kept aside before it is changed"
        );
        check(slots.Describe(1).Saved == played, "SaveSlots: the card of the game keeps when it was last played");
        byte[] before = File.ReadAllBytes(slots.SavePath(1));
        check(
            !slots.SetQuizzes(1, QuizType.None, false)
                && !slots.SetQuizzes(1, (QuizType)1024, false)
                && File.ReadAllBytes(slots.SavePath(1)).SequenceEqual(before),
            "SaveSlots: no kind of question at all, or a kind the game does not know, is refused"
        );
        Directory.CreateDirectory(slots.Folder(2));
        File.WriteAllText(slots.SavePath(2), "{ broken");
        check(
            !slots.SetQuizzes(2, types, false)
                && File.ReadAllText(slots.SavePath(2)) == "{ broken"
                && !slots.SetQuizzes(3, types, false)
                && slots.IsEmpty(3),
            "SaveSlots: a game that does not load and an empty slot are never written"
        );
    }
}
