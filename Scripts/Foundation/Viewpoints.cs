using Godot;

namespace MathRacer.Foundation;

/// <summary>
/// Where the valley is seen from. The window's camera is one eye; in the game for two the other half of the screen is
/// a second one (<see cref="Other"/>), and what lives or hides by its distance from the camera (a character that stands
/// still far away, a coin's glint, a task marker) takes the nearer of the two, so that the second car's half shows the
/// valley as the first car's does.
/// </summary>
public static class Viewpoints
{
    /// <summary>The eye of the half the window's camera does not draw while the screen is divided, or null.</summary>
    public static Vector3? Other { get; set; }

    /// <summary>The eye nearest to <paramref name="point"/>: <paramref name="camera"/> or the other half's.</summary>
    public static Vector3 Nearest(Vector3 camera, Vector3 point) =>
        Other is { } other && other.DistanceSquaredTo(point) < camera.DistanceSquaredTo(point) ? other : camera;

    /// <summary>The square of the distance from <paramref name="point"/> to the nearest eye.</summary>
    public static float DistanceSquared(Vector3 camera, Vector3 point) =>
        Nearest(camera, point).DistanceSquaredTo(point);
}
