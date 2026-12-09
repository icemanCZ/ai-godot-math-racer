namespace MathRacer.Foundation;

/// <summary>
/// The seed of the world being played and the tuning of the car and of the ground: what every part of the game reads
/// and nothing of the game is needed for.
/// </summary>
public static class Settings
{
    private static int? seed;

    /// <summary>
    /// The world seed: an explicit <c>--seed</c>, the saved world's seed (<see cref="SavedSeed"/>), or a random one.
    /// Starting a new game reloads the scene, so this outlives one game.
    /// </summary>
    public static int Seed => seed ??= LaunchOptions.Seed ?? SavedSeed?.Invoke() ?? NewSeed();

    /// <summary>
    /// The seed of the saved game, if there is one. This namespace knows no saves, so the game gives it before any
    /// seed is read (the static constructor of <c>Game</c>, the script of the main scene).
    /// </summary>
    internal static System.Func<int?>? SavedSeed { get; set; }

    internal static void SetSeed(int value) => seed = value;

    /// <summary>A random seed that leaves room for generator stream offsets.</summary>
    internal static int NewSeed() => System.Random.Shared.Next(1, int.MaxValue - 4096);

    // --- Tuning constants.

    public const float TerrainStep = 2.5f;
    public const float MaxSpeed = 15f;
    public const float ReverseSpeed = 6f;
    public const float Acceleration = 7f;

    /// <summary>How many times faster the car goes while Shift is held in god mode (<c>--god-mode</c>).</summary>
    public const float GodModeBoost = 5f;
    public const float Steering = 1.65f;
    public const float InteractionRange = 8f;

    /// <summary>Top speed and acceleration factor while towing a full trailer.</summary>
    public const float LoadedTrailerFactor = .85f;
}
