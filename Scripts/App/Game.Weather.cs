using System;
using Godot;
using MathRacer.Foundation;
using MathRacer.Valley;

namespace MathRacer.App;

public partial class Game
{
    internal Weather Weather { get; } = new();

    /// <summary>The butterflies and wind-blown leaves round the car (<see cref="Valley.Flutters"/>).</summary>
    private readonly Flutters flutters = new() { Name = "Flutters" };

    private bool fluttersReady;

    /// <summary>The butterflies and leaves round the second car while the game is for two.</summary>
    private Flutters? secondFlutters;

    private void SetupFlutters()
    {
        world.AddChild(flutters);
        flutters.Setup(world.Ground);
        fluttersReady = true;
    }

    /// <summary>Butterflies fly on a fine day, not in the rain or after dusk; leaves fly with the wind.</summary>
    private void TickFlutters(float dt)
    {
        if (!fluttersReady)
            return;
        float calm = Weather.Current is WeatherKind.Rain or WeatherKind.Storm
            ? 0
            : 1 - Mathf.Clamp(Weather.Darkness / .35f, 0, 1);
        flutters.Tick(dt, firstCar.Position, calm, Weather.Wind);
        // The second car of the game for two has butterflies and leaves of its own.
        if (secondCar != null)
        {
            if (secondFlutters == null)
            {
                secondFlutters = new Flutters { Name = "SecondFlutters" };
                world.AddChild(secondFlutters);
                secondFlutters.Setup(world.Ground);
            }
            secondFlutters.Tick(dt, secondCar.Position, calm, Weather.Wind);
        }
        else if (secondFlutters != null)
        {
            world.RemoveChild(secondFlutters);
            secondFlutters.QueueFree();
            secondFlutters = null;
        }
    }

    internal void OfferWeatherChoice()
    {
        ClearChallenge();
        State = GameState.WeatherChoice;
        ShowWeatherChoice();
        Speak(Texts.TedProsimVyberPocasi, nearby);
    }

    private void ShowWeatherChoice() => ui.WeatherChoice(world.Witch, SelectWeather);

    internal void SelectWeather(WeatherKind kind)
    {
        if (State != GameState.WeatherChoice)
            return;
        Weather.Begin(kind);
        world.Witch.Celebrate();
        CloseInteraction();
    }
}
