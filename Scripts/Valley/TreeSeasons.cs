using System.Collections.Generic;

namespace MathRacer.Valley;

/// <summary>
/// What the year does to the parts of the trees (<see cref="Year"/>, the uniform <c>seasonal</c> of
/// <c>Shaders/Foliage.gdshader</c>): the crowns of the broadleaf trees blossom in the spring, turn orange and thin out in
/// the autumn and are bare branches in the winter, their small leaves, fruit and blossom fall, and the bark, the
/// conifers and the bushes keep as they are. Only the materials of the plants change, so no tree moves.
/// </summary>
internal static class TreeSeasons
{
    /// <summary>A part the year leaves alone: the bark, the needles of the conifers, every bush.</summary>
    internal const int Lasting = 0;

    /// <summary>The crown of a broadleaf tree, which thins in the autumn and is bare branches in the winter.</summary>
    internal const int Crown = 1;

    /// <summary>The small leaves, fruit and blossom of a broadleaf tree, which fall in the autumn and are gone in the winter.</summary>
    internal const int Falling = 2;

    /// <summary>The greens of the conifers' needles, which keep green the year round.</summary>
    private static readonly HashSet<string> NeedleGreens = new() { "287c6b", "349579", "50ad83", "7bc695" };

    /// <summary>The bark ridges, the grass at the roots and the hollows and marks of trees.</summary>
    private static readonly HashSet<string> Bark = new() { "b58b64", "7f9f60", "6f5147", "756e68" };

    /// <summary>Whether a part of this colour is the needles of a conifer.</summary>
    internal static bool Needles(string color) => NeedleGreens.Contains(color);

    /// <summary>What the year does to a part of a plant of <paramref name="shape"/> and <paramref name="color"/>.</summary>
    internal static int Part(string shape, string color, bool tree, bool conifer) =>
        !tree || conifer || shape == "wood" || Bark.Contains(color) ? Lasting
        : shape == "canopy" ? Crown
        : Falling;
}
