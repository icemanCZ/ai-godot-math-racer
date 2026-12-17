using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using MathRacer.Foundation;

namespace MathRacer.Saves;

public static class SaveStore
{
    private static SaveSlots? slots;
    private static bool slotsOpened;
    private static int? activeSlot;
    private static SaveData? initial;
    private static bool initialRead;
    private static ParentOptions? options;

    /// <summary>
    /// The player's games (<c>user://saves</c>), or none when a check, a capture or <c>--no-save</c> runs; a check of
    /// the slots gives a folder of its own with <see cref="UseSlots"/>. The single save of the game before the slots
    /// is moved into the first slot the first time.
    /// </summary>
    internal static SaveSlots? Slots
    {
        get
        {
            if (!slotsOpened)
            {
                slotsOpened = true;
                if (LaunchOptions.UsesPlayerSave)
                {
                    slots = new SaveSlots(ProjectSettings.GlobalizePath("user://saves"));
                    slots.AdoptSingleSave(ProjectSettings.GlobalizePath("user://"));
                }
            }
            return slots;
        }
    }

    public static bool Enabled => Slots != null;

    /// <summary>The slot being played, or shown on the title screen; it outlives a reload of the scene.</summary>
    internal static int ActiveSlot => activeSlot ??= Slots?.LastPlayed ?? 1;

    public static string SavePath => Slots?.SavePath(ActiveSlot) ?? throw new InvalidOperationException("No saves.");

    /// <summary>The save of the active slot as it was when the slot was chosen, before the game wrote anything.</summary>
    public static SaveData? Initial
    {
        get
        {
            if (!initialRead)
            {
                initialRead = true;
                initial = Enabled ? ReadInitial(SavePath) : null;
            }
            return initial;
        }
    }

    /// <summary>Plays and shows this slot from now on, and remembers it for the next start.</summary>
    internal static void SelectSlot(int slot)
    {
        activeSlot = slot;
        if (Slots != null)
            Slots.LastPlayed = slot;
        Forget();
    }

    /// <summary>Reads the save of the active slot again the next time it is asked for.</summary>
    internal static void Forget()
    {
        initialRead = false;
        initial = null;
    }

    /// <summary>
    /// The choices of the parents' panel, read once from beside the games; with no slots (a check, a capture,
    /// <c>--no-save</c>) everything is on, as the valley always was.
    /// </summary>
    internal static ParentOptions Options
    {
        get => options ??= Slots?.Options ?? new();
        set
        {
            options = value;
            if (Slots != null)
                Slots.Options = value;
        }
    }

    /// <summary>For a check of the slots: the games in a folder of its own instead of the player's.</summary>
    internal static void UseSlots(SaveSlots? value)
    {
        slots = value;
        slotsOpened = true;
        activeSlot = null;
        options = null;
        Forget();
    }

    /// <summary>Reads the player's save at startup and sets aside whatever the game could overwrite for good.</summary>
    private static SaveData? ReadInitial(string path)
    {
        var data = Read(path);
        Preserve(path);
        return data;
    }

    internal static SaveData? Read(string path)
    {
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            try
            {
                if (!File.Exists(candidate))
                    continue;
                return Load(candidate);
            }
            catch (Exception error) when (IsLoadFailure(error))
            {
                GD.PushWarning($"Cannot load {candidate}: {error.Message}");
            }
        }
        return null;
    }

    private static bool IsLoadFailure(Exception error) =>
        error is IOException or UnauthorizedAccessException or JsonException or NotSupportedException;

    /// <summary>
    /// Reads, migrates and validates one file; throws when it cannot be used. A file of version 5 or later has the
    /// sections of <see cref="SaveData"/>; an older one is the flat save of versions 1 to 4, which is migrated step by
    /// step and then moved into the sections. What the game of any version left behind is repaired before the save is
    /// validated, and the album and the roadside friends are brought up to date after it, as they always were.
    /// </summary>
    private static SaveData Load(string candidate)
    {
        string json = File.ReadAllText(candidate);
        var data = RawVersion(System.Text.Encoding.UTF8.GetBytes(json)) is >= SaveData.CurrentVersion
            ? JsonSerializer.Deserialize<SaveData>(json) ?? throw new JsonException("Empty save data.")
            : SaveMigrations.ToCurrent(SaveMigrations.ReadLegacy(json));
        if (SaveRules.MissesSection(data))
            throw new JsonException("A section of the save is missing.");
        SaveMigrations.Repair(data);
        SaveRules.Validate(data);
        SaveMigrations.AfterValidation(data);
        return data;
    }

    /// <summary>
    /// The first autosave moves the file into <c>.bak</c> and the next one replaces that, so an older save would be
    /// gone within seconds. Before that can happen, a save of an older version is copied to
    /// <c>progress.vN.bak</c> and a file that cannot be loaded at all to <c>progress.nenacteno-HASH.json</c>.
    /// Both copies are made once and never overwritten.
    /// </summary>
    internal static void Preserve(string path)
    {
        try
        {
            if (!File.Exists(path))
                return;
            byte[] bytes = File.ReadAllBytes(path);
            string directory = Path.GetDirectoryName(path)!;
            string name = Path.GetFileNameWithoutExtension(path);
            try
            {
                Load(path);
                if (RawVersion(bytes) is int version && version < SaveData.CurrentVersion)
                    CopyOnce(path, Path.Combine(directory, $"{name}.v{version}.bak"));
            }
            catch (Exception error) when (IsLoadFailure(error))
            {
                string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))[..8];
                CopyOnce(path, Path.Combine(directory, $"{name}.nenacteno-{hash}.json"));
            }
        }
        catch (Exception error) when (IsLoadFailure(error))
        {
            GD.PushWarning($"Cannot keep a copy of {path}: {error.Message}");
        }
    }

    private static int? RawVersion(byte[] bytes)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes);
            return document.RootElement.TryGetProperty("Version", out var version) && version.TryGetInt32(out int value)
                ? value
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void CopyOnce(string source, string target)
    {
        if (!File.Exists(target))
            File.Copy(source, target);
    }

    internal static bool Write(SaveData data, string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (
                var stream = new FileStream(path + ".tmp", FileMode.Create, System.IO.FileAccess.Write, FileShare.None)
            )
            {
                JsonSerializer.Serialize(stream, data);
                stream.Flush(true);
            }
            // Another program (a virus scanner, a backup) can hold the old file for a moment: try a few times.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (File.Exists(path))
                        File.Replace(path + ".tmp", path, path + ".bak");
                    else
                        File.Move(path + ".tmp", path);
                    break;
                }
                catch (IOException) when (attempt < 5)
                {
                    System.Threading.Thread.Sleep(60 * attempt);
                }
            }
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot save progress: {error.Message}");
            return false;
        }
    }
}
