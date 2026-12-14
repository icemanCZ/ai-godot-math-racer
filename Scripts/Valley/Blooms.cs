using System.Collections.Generic;
using Godot;

namespace MathRacer.Valley;

/// <summary>
/// The small plants of <see cref="Vegetation"/> (flowers of the meadows, berries, toadstools, ferns, pebbles, moss and
/// the small leaves of bushes), which a deep snow of the winter covers (<see cref="Weather.Snow"/>) and the thaw shows
/// again. Only their drawing is hidden, so nothing moves.
/// </summary>
internal sealed class Blooms
{
    private readonly List<GeometryInstance3D> drawn = new();
    private bool covered;

    /// <summary>A batch of small plants, hidden at once when the snow already lies.</summary>
    internal void Add(GeometryInstance3D bloom)
    {
        drawn.Add(bloom);
        bloom.Visible = !covered;
    }

    /// <summary>Hides the flowers under a deep snow, and shows them again when it melts.</summary>
    internal void Snowed(bool deep)
    {
        if (deep == covered)
            return;
        covered = deep;
        drawn.RemoveAll(bloom => !GodotObject.IsInstanceValid(bloom));
        foreach (var bloom in drawn)
            bloom.Visible = !deep;
    }

    /// <summary>Whether the flowers are hidden under the snow now.</summary>
    internal bool Covered => covered;
}
