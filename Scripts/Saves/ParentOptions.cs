using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace MathRacer.Saves;

/// <summary>A choice of the parents' panel that is switched on and off.</summary>
internal enum ParentChoice
{
    /// <summary>The day turns to the evening and the night by itself.</summary>
    DayCycle,

    /// <summary>Each morning brings the next season.</summary>
    SeasonCycle,

    /// <summary>Storms with lightning come by themselves among the other weather.</summary>
    Storms,
}

/// <summary>
/// The choices of the parents' panel. They hold for every game on this computer, so they are kept beside the games
/// (<c>rodice.json</c> in the folder of the slots, <see cref="SaveSlots.Options"/>) and never in a save: an old game
/// needs nothing of them and a new one loads in an old game. Everything is on, as the valley always was, until a
/// parent switches it off; a file that is missing or does not read gives these defaults, and a choice the file does not
/// name keeps its own. A check, a capture or <c>--no-save</c> has no slots and plays with the defaults.
/// </summary>
internal sealed record ParentOptions
{
    /// <summary>
    /// The clock of the day goes round by itself. When it does not, the day stands still at its hour; an evening or a
    /// night that comes anyway (the witch's, the clock tower's) goes on to the morning, which stands still again.
    /// </summary>
    public bool DayCycle { get; init; } = true;

    /// <summary>Each morning brings the next season; when not, a season stays until the child chooses another one.</summary>
    public bool SeasonCycle { get; init; } = true;

    /// <summary>
    /// The weather brings storms by itself; when not, a storm it would bring is rain. A storm the child asks for (the
    /// witch's, a lesson's) still comes.
    /// </summary>
    public bool Storms { get; init; } = true;

    internal bool Get(ParentChoice choice) =>
        choice switch
        {
            ParentChoice.DayCycle => DayCycle,
            ParentChoice.SeasonCycle => SeasonCycle,
            _ => Storms,
        };

    /// <summary>The same choices with <paramref name="choice"/> switched the other way.</summary>
    internal ParentOptions Toggled(ParentChoice choice) =>
        choice switch
        {
            ParentChoice.DayCycle => this with { DayCycle = !DayCycle },
            ParentChoice.SeasonCycle => this with { SeasonCycle = !SeasonCycle },
            _ => this with { Storms = !Storms },
        };

    internal static ParentOptions Read(string path)
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<ParentOptions>(File.ReadAllText(path)) ?? new();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            GD.PushWarning($"Cannot read the parents' choices, the defaults hold: {error.Message}");
        }
        return new();
    }

    internal bool Write(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
            File.Move(path + ".tmp", path, true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Cannot keep the parents' choices: {error.Message}");
            return false;
        }
    }
}
