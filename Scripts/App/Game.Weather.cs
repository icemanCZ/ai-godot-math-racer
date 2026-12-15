using System;
using Godot;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Valley;
using MathRacer.Vehicles;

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

    private void ShowWeatherChoice() => ui.WeatherChoice(world.Witch, SelectWeather, Weather.Year.Season);

    internal void SelectWeather(WeatherKind kind)
    {
        if (State != GameState.WeatherChoice)
            return;
        Weather.Begin(kind);
        world.Witch.Celebrate();
        CloseInteraction();
    }

    /// <summary>
    /// A season of the witch's panel: the whole valley turns to the middle of it over a few seconds, with the season's
    /// own weather; the snow lies down or melts as the weather lets it, and the seasons go on turning from there, one each
    /// morning.
    /// </summary>
    internal void SelectSeason(int season)
    {
        if (State != GameState.WeatherChoice || !Year.IsKnown(season))
            return;
        Weather.SetSeason((ValleySeason)season);
        ValleyLook?.Call(Weather.Year.Season);
        world.Witch.Celebrate();
        CloseInteraction();
        Speak(Texts.SeasonCalled((ValleySeason)season), world.Witch);
    }

    /// <summary>A morning brought the next season.</summary>
    private void SayNewSeason(ValleySeason season)
    {
        if (State is GameState.Title)
            return;
        Speak(Texts.SeasonCame(season), null, false);
    }

    /// <summary>The banks of snow beside the roads, made the first time snow lies in the valley.</summary>
    private SnowDrifts? drifts;

    internal SnowDrifts? Drifts => drifts;

    /// <summary>The flowers of the spring, the heaps of leaves of the autumn and the snowmen of the winter.</summary>
    private YearScenery? scenery;

    internal YearScenery? Scenery => scenery;

    /// <summary>Where the cars are and how fast they go, gathered every frame for the scenery of the year.</summary>
    private readonly System.Collections.Generic.List<(Vector3 Position, float Speed)> carsOnGround = new();

    /// <summary>
    /// What the season does to the ground under the cars: ruts in the snow, dark tracks and mud on the coachwork after
    /// rain, and the banks of snow beside the roads in the winter.
    /// </summary>
    private void TickYear(float dt)
    {
        if (State is GameState.Title)
            return;
        if (State == GameState.Paused)
            dt = 0;
        float rain = Weather.Snowing ? 0 : Weather.Precipitation;
        carsOnGround.Clear();
        foreach (var car in secondCar == null ? new[] { firstCar } : new[] { firstCar, secondCar })
        {
            // The car feels the snow and the mud of the very place it is on (GroundDepth): drifts and holes hold it.
            car.Ground ??= p => GroundDepth.At(world, p, Weather.Snow, Weather.Mud);
            car.Mud.Tick(dt, car, car.Underfoot.Mud, rain);
            carsOnGround.Add((car.Position, car.Speed));
        }
        if (scenery == null)
        {
            scenery = new YearScenery { Name = "YearScenery" };
            world.AddChild(scenery);
            scenery.Setup(world);
        }
        if (scenery.Tick(dt, ValleyLook?.Look ?? default, Weather.Snow, firstCar.Position, carsOnGround))
            Speak(Texts.SnehulakRozbity, null, false);
        if (drifts == null && Weather.Snow > .01f)
        {
            drifts = new SnowDrifts { Name = "SnowDrifts" };
            world.AddChild(drifts);
            drifts.Generate(world);
        }
        drifts?.Show(Weather.Snow);
        world.Plants.Blooms.Snowed(Weather.Snow > .5f);
        ui.ValleyTime(
            Weather.Year.Season,
            Weather.Clock / Weather.DayLength,
            ClockPlans.HourOfValley(Weather.Clock),
            Weather.Darkness > .5f
        );
    }
}
