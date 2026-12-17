using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using MathRacer.Quizzes;

namespace MathRacer.Saves;

/// <summary>What a slot holds: nothing yet, a game that loads, or a file that the game cannot load.</summary>
internal enum SlotState
{
    Empty,
    Ready,
    Broken,
}

/// <summary>One slot for its card on the title screen and its row in the parents' panel.</summary>
internal sealed record SlotSummary(int Slot, SlotState State, SaveData? Data, DateTime Saved);

/// <summary>A save kept aside: an older version of a game, a deleted game or a copy the game set aside itself.</summary>
internal sealed record SavedCopy(string Path, DateTime Saved, SaveData? Data);

/// <summary>
/// The games kept on this computer: <see cref="Count"/> slots, each a folder with its <c>progress.json</c> and a
/// history of the older versions of it, and an archive of deleted games and of the copies the game set aside. A new
/// game only ever goes into an empty slot, so starting one cannot replace a game that is being played; nothing is
/// thrown away except history beyond <see cref="HistoryLimit"/> copies of one slot. The format of a save is the one
/// <see cref="SaveStore"/> reads and writes; this class only decides where the files lie.
/// </summary>
internal sealed class SaveSlots
{
    internal const int Count = 3;
    internal const int HistoryLimit = 10;
    private const string FileName = "progress.json";

    internal SaveSlots(string root) => Root = root;

    internal string Root { get; }

    internal string Folder(int slot) => Path.Combine(Root, $"hra-{slot}");

    internal string SavePath(int slot) => Path.Combine(Folder(slot), FileName);

    private string HistoryFolder(int slot) => Path.Combine(Folder(slot), "historie");

    internal string ArchiveFolder => Path.Combine(Root, "archiv");

    private string LastPlayedPath => Path.Combine(Root, "posledni-hra.txt");

    private string OptionsPath => Path.Combine(Root, "rodice.json");

    internal static bool IsSlot(int slot) => slot is >= 1 and <= Count;

    /// <summary>The choices of the parents' panel, kept for all the games beside them.</summary>
    internal ParentOptions Options
    {
        get => ParentOptions.Read(OptionsPath);
        set => value.Write(OptionsPath);
    }

    /// <summary>The slot that was played last, which the title screen opens with; the first one at the start.</summary>
    internal int LastPlayed
    {
        get
        {
            try
            {
                return
                    File.Exists(LastPlayedPath)
                    && int.TryParse(File.ReadAllText(LastPlayedPath).Trim(), out int slot)
                    && IsSlot(slot)
                    ? slot
                    : 1;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return 1;
            }
        }
        set
        {
            try
            {
                Directory.CreateDirectory(Root);
                File.WriteAllText(LastPlayedPath, value.ToString());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                GD.PushWarning($"Cannot remember the last game: {error.Message}");
            }
        }
    }

    /// <summary>
    /// The game before the slots kept one save, <c>progress.json</c> in <paramref name="folder"/>. It becomes the
    /// first game, with its <c>.bak</c>, and the copies the game set aside beside it go to the archive. A save found
    /// there later (an older version of the game was started again) goes to the archive too, so it never replaces a
    /// slot. Safe to run at every start: what was moved is no longer there.
    /// </summary>
    internal void AdoptSingleSave(string folder)
    {
        try
        {
            string single = Path.Combine(folder, FileName);
            if (File.Exists(single))
            {
                if (!File.Exists(SavePath(1)) && !File.Exists(SavePath(1) + ".bak"))
                {
                    Directory.CreateDirectory(Folder(1));
                    File.Move(single, SavePath(1));
                    if (File.Exists(single + ".bak"))
                        File.Move(single + ".bak", SavePath(1) + ".bak");
                }
                else
                    MoveToArchive(single, $"progress-{Stamp(File.GetLastWriteTime(single))}.json");
            }
            if (File.Exists(single + ".bak"))
                MoveToArchive(single + ".bak", $"progress-{Stamp(File.GetLastWriteTime(single + ".bak"))}-zaloha.json");
            foreach (string kept in SetAsideCopies(folder))
                MoveToArchive(kept, Path.GetFileName(kept));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot move the save of the earlier game into the first slot: {error.Message}");
        }
    }

    /// <summary>The copies <see cref="SaveStore.Preserve"/> sets aside beside a save: older versions and unloadable files.</summary>
    private static IEnumerable<string> SetAsideCopies(string folder) =>
        Directory.Exists(folder)
            ? Directory
                .GetFiles(folder, "progress.v*.bak")
                .Concat(Directory.GetFiles(folder, "progress.nenacteno-*.json"))
            : Enumerable.Empty<string>();

    private void MoveToArchive(string file, string name)
    {
        Directory.CreateDirectory(ArchiveFolder);
        string target = Path.Combine(ArchiveFolder, name);
        if (File.Exists(target))
            target = Path.Combine(ArchiveFolder, $"{Path.GetFileNameWithoutExtension(name)}-{Guid.NewGuid():N}.json");
        File.Move(file, target);
    }

    private static string Stamp(DateTime time) => time.ToString("yyyy-MM-dd_HH-mm-ss");

    /// <summary>What the slot holds. A file that is there and does not load is broken, never empty.</summary>
    internal SlotSummary Describe(int slot)
    {
        string path = SavePath(slot);
        string? file =
            File.Exists(path) ? path
            : File.Exists(path + ".bak") ? path + ".bak"
            : null;
        if (file == null)
            return new(slot, SlotState.Empty, null, default);
        var data = SaveStore.Read(path);
        return new(slot, data == null ? SlotState.Broken : SlotState.Ready, data, File.GetLastWriteTime(file));
    }

    /// <summary>
    /// Gives the game in <paramref name="slot"/> these kinds of questions and this level of the sums, as the parents'
    /// panel does: at least one known kind must stay on, and only a game that loads is changed. A save of an older
    /// version is kept aside first, as when it is played (<see cref="SaveStore.Preserve"/>), and the file keeps the time
    /// it was last played, which its card shows.
    /// </summary>
    internal bool SetQuizzes(int slot, QuizType types, bool threeTermMath)
    {
        if (types == QuizType.None || (types & ~QuizType.All) != 0 || !IsSlot(slot))
            return false;
        var summary = Describe(slot);
        if (summary is not { State: SlotState.Ready, Data: { } data })
            return false;
        string path = SavePath(slot);
        SaveStore.Preserve(path);
        data.Quiz.Types = types;
        data.Quiz.Offered = QuizType.All;
        data.Quiz.ThreeTermMath = threeTermMath;
        if (!SaveStore.Write(data, path))
            return false;
        try
        {
            File.SetLastWriteTime(path, summary.Saved);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot keep the time of game {slot}: {error.Message}");
        }
        return true;
    }

    internal int? FirstEmpty() =>
        Enumerable.Range(1, Count).Select(slot => (int?)slot).FirstOrDefault(slot => IsEmpty(slot!.Value));

    internal bool IsEmpty(int slot) => !File.Exists(SavePath(slot)) && !File.Exists(SavePath(slot) + ".bak");

    /// <summary>
    /// Keeps the save of the slot as it is now in its history, before a game is played on and the save is written
    /// over. A copy of the same moment is not kept twice, and the oldest copies beyond <see cref="HistoryLimit"/> go.
    /// </summary>
    internal void Snapshot(int slot)
    {
        try
        {
            string path = SavePath(slot);
            if (!File.Exists(path))
                return;
            Directory.CreateDirectory(HistoryFolder(slot));
            string target = Path.Combine(HistoryFolder(slot), Stamp(File.GetLastWriteTime(path)) + ".json");
            if (!File.Exists(target))
                File.Copy(path, target);
            foreach (string old in HistoryFiles(slot).Skip(HistoryLimit))
                File.Delete(old);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot keep an older version of game {slot}: {error.Message}");
        }
    }

    /// <summary>The history of a slot, the newest first.</summary>
    private IEnumerable<string> HistoryFiles(int slot) =>
        Directory.Exists(HistoryFolder(slot))
            ? Directory.GetFiles(HistoryFolder(slot), "*.json").OrderByDescending(file => Path.GetFileName(file))
            : Enumerable.Empty<string>();

    internal IReadOnlyList<SavedCopy> History(int slot) => HistoryFiles(slot).Select(Copy).ToArray();

    /// <summary>Deleted games, and the copies set aside beside the slots and before them, the newest first.</summary>
    internal IReadOnlyList<SavedCopy> Archive()
    {
        var files = Enumerable
            .Range(1, Count)
            .SelectMany(slot => SetAsideCopies(Folder(slot)))
            .Concat(
                Directory.Exists(ArchiveFolder)
                    ? Directory.GetFiles(ArchiveFolder, "*", SearchOption.AllDirectories).Where(IsArchivedSave)
                    : Enumerable.Empty<string>()
            );
        return files.Select(Copy).OrderByDescending(copy => copy.Saved).ToArray();
    }

    /// <summary>
    /// A save in the archive: every <c>.json</c> and the older versions set aside, but not the <c>.bak</c> that each
    /// write of a deleted game left behind, which is the same game a moment earlier.
    /// </summary>
    private static bool IsArchivedSave(string file) =>
        file.EndsWith(".json") || Path.GetFileName(file).StartsWith("progress.v") && file.EndsWith(".bak");

    private static SavedCopy Copy(string file) => new(file, File.GetLastWriteTime(file), SaveStore.Read(file));

    /// <summary>
    /// Puts a kept copy into a slot. What the slot held is kept in its history first, so that bringing back an older
    /// version can itself be undone. False when the copy does not load.
    /// </summary>
    internal bool Restore(int slot, string copy)
    {
        var data = SaveStore.Read(copy);
        if (data == null || !IsSlot(slot))
            return false;
        Snapshot(slot);
        return SaveStore.Write(data, SavePath(slot));
    }

    /// <summary>Moves the whole slot, with its history, to the archive, from where it can be brought back.</summary>
    internal bool Delete(int slot)
    {
        try
        {
            if (!Directory.Exists(Folder(slot)))
                return true;
            Directory.CreateDirectory(ArchiveFolder);
            string target = Path.Combine(ArchiveFolder, $"smazana-hra-{slot}-{Stamp(DateTime.Now)}");
            if (Directory.Exists(target))
                target += "-" + Guid.NewGuid().ToString("N")[..6];
            Directory.Move(Folder(slot), target);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot delete game {slot}: {error.Message}");
            return false;
        }
    }
}
