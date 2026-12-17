using System;
using Godot;
using MathRacer.Buildings;
using MathRacer.Graphics;
using MathRacer.Settlement;
using MathRacer.Vehicles;

namespace MathRacer.Valley;

internal enum WeatherKind
{
    Clear,
    Rain,
    Wind,
    Storm,

    /// <summary>The witch's evening: she moves the clock of the day on to the evening, under a clear sky.</summary>
    Evening,

    /// <summary>The witch's night: she moves the clock of the day on to a starry night, under a clear sky.</summary>
    Night,
}

/// <summary>The parts of the day, in the order they come round (<see cref="Weather.TimeOfDay"/>).</summary>
internal enum DayTime
{
    Day,
    Evening,
    Night,
    Dawn,
}

public partial class Weather : Node3D
{
    private readonly RandomNumberGenerator random = new();
    private readonly Puddles puddles = new();
    private readonly ShaderMaterial rainMaterial = new() { Shader = GD.Load<Shader>("res://Shaders/Rain.gdshader") };
    private readonly ImmediateMesh boltMesh = new();
    private readonly MeshInstance3D bolt = new() { Visible = false };
    private readonly ShaderMaterial fireflyMaterial = new()
    {
        Shader = GD.Load<Shader>("res://Shaders/Firefly.gdshader"),
    };
    private MultiMeshInstance3D rain = null!;
    private Node3D night = null!;
    private SpotLight3D headlights = null!;
    private Village village = null!;
    private Atmosphere atmosphere = null!;
    private Terrain ground = null!;
    private FollowCamera camera = null!;
    private Vehicle car = null!;
    private Vector2 windDirection;
    private float remaining,
        cover,
        wind,
        rainfall,
        wetness,
        evening,
        nightfall,
        fireflyTime,
        rainTime,
        nextBolt,
        flash;
    private float clock;

    /// <summary>How deep the snow lies (0 to 1), how muddy the ground is (0 to 1) and whether what falls is snow (0 or 1).</summary>
    private float snow,
        mud,
        snowMode;

    /// <summary>The weather was asked for as rain, which falls as rain even in the winter (a lesson of the dormouse).</summary>
    private bool liquid;

    /// <summary>The season of the valley and how the seasons turn; a new season comes with each morning.</summary>
    internal Year Year { get; } = new();

    /// <summary>Raised when a morning brings the next season.</summary>
    internal event Action<ValleySeason>? SeasonTurned;

    /// <summary>How deep the snow lies over the valley, 0 to 1: it lies down in the winter and melts in the spring.</summary>
    internal float Snow => snow;

    /// <summary>How muddy the ground is, 0 to 1: wet ground after rain, most of all in the autumn and in the thaw.</summary>
    internal float Mud => mud;

    /// <summary>How hard it rains or snows now, 0 to 1.</summary>
    internal float Precipitation => rainfall;

    /// <summary>What falls from the sky is snow: rain and storms of the winter are snowfall and blizzards.</summary>
    internal bool Snowing => snowMode > .5f;

    /// <summary>How wet the ground is, 0 to 1; the puddles and the wet roads follow it.</summary>
    internal float Wetness => wetness;

    /// <summary>The sky's weather: clear, rain, wind or a storm. The time of day goes on beside it.</summary>
    internal WeatherKind Current { get; private set; }

    /// <summary>One whole day of the valley in seconds: a long day, an orange evening, a starry night and a short dawn.</summary>
    internal const float DayLength = 1200;

    private static readonly float[] DayTimeStarts = { 0, 720, 840, 1140 };

    /// <summary>The second of the day <see cref="TimeOfDay"/> begins at; the day itself begins in the morning, at 0.</summary>
    internal static float StartOf(DayTime time) => DayTimeStarts[(int)time];

    /// <summary>The seconds since the morning, 0 to <see cref="DayLength"/>. Saved, so a game goes on at the same hour.</summary>
    internal float Clock => clock;

    internal DayTime TimeOfDay => TimeAt(clock);

    /// <summary>The part of the day at <paramref name="seconds"/> after the morning.</summary>
    internal static DayTime TimeAt(float seconds) =>
        seconds >= StartOf(DayTime.Dawn) ? DayTime.Dawn
        : seconds >= StartOf(DayTime.Night) ? DayTime.Night
        : seconds >= StartOf(DayTime.Evening) ? DayTime.Evening
        : DayTime.Day;

    /// <summary>
    /// The clock of the day goes round by itself (a choice of the parents' panel, <c>ParentOptions</c>). When it does
    /// not, the day stands still at its hour, and an evening or a night that comes anyway goes on to the morning.
    /// </summary>
    internal bool DayCycle { get; set; } = true;

    /// <summary>Each morning brings the next season (a choice of the parents' panel); when not, the season stays.</summary>
    internal bool SeasonCycle { get; set; } = true;

    /// <summary>The weather brings storms by itself (a choice of the parents' panel); when not, it rains instead.</summary>
    internal bool Storms { get; set; } = true;

    /// <summary>
    /// The clock <paramref name="seconds"/> after <paramref name="dt"/> more seconds, and whether a morning came. With
    /// no <paramref name="dayCycle"/> the day stands still, and the night goes on only to the morning.
    /// </summary>
    internal static (float Clock, bool Morning) Advance(float seconds, float dt, bool dayCycle)
    {
        if (!dayCycle)
        {
            if (TimeAt(seconds) == DayTime.Day)
                return (seconds, false);
            dt = Mathf.Min(dt, DayLength - seconds);
        }
        return (Mathf.PosMod(seconds + dt, DayLength), seconds + dt >= DayLength);
    }

    /// <summary>
    /// A game that begins at night while the day stands still (the parents' panel) begins in the morning: the night
    /// would otherwise go on for minutes before the day the parents chose.
    /// </summary>
    internal void MorningIfDayHeld()
    {
        if (!DayCycle && TimeOfDay != DayTime.Day)
            SetTime(DayTime.Day, instant: true);
    }

    /// <summary>
    /// Sets the clock of the day to <paramref name="seconds"/> after the morning. The sky follows over a few seconds, or
    /// at once with <paramref name="instant"/> (a loaded game, a screenshot).
    /// </summary>
    internal void SetClock(float seconds, bool instant = false)
    {
        clock = float.IsFinite(seconds) ? Mathf.PosMod(seconds, DayLength) : 0;
        if (instant)
        {
            cover = CoverTarget;
            evening = EveningTarget;
            nightfall = NightTarget;
        }
        atmosphere.ApplyWeather(cover, flash, evening, nightfall);
        TickNight(0);
    }

    /// <summary>Moves the clock to the beginning of <paramref name="time"/>.</summary>
    internal void SetTime(DayTime time, bool instant = false) => SetClock(StartOf(time), instant);

    private float EveningTarget => TimeOfDay is DayTime.Evening or DayTime.Dawn ? 1 : 0;
    private float NightTarget => TimeOfDay == DayTime.Night ? 1 : 0;

    internal void Setup(World world, Vehicle vehicle, FollowCamera view)
    {
        atmosphere = world.Atmosphere;
        ground = world.Ground;
        camera = view;
        car = vehicle;
        village = world.Village;
        random.Randomize();
        AddChild(puddles);
        puddles.Generate(world);
        CreateRain();
        CreateNight();
        bolt.Mesh = boltMesh;
        bolt.MaterialOverride = new StandardMaterial3D
        {
            AlbedoColor = new Color("e6efff"),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            DisableFog = true,
        };
        bolt.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(bolt);
        Begin(WeatherKind.Clear);
        RenderingServer.GlobalShaderParameterSet("weather_wind", Vector2.Zero);
        RenderingServer.GlobalShaderParameterSet("road_wetness", 0f);
        RenderingServer.GlobalShaderParameterSet(SnowUniform, 0f);
        RenderingServer.GlobalShaderParameterSet(MudUniform, 0f);
    }

    private const string SnowUniform = "valley_snow";
    private const string MudUniform = "valley_mud";

    /// <summary>
    /// Turns the valley to <paramref name="season"/> (the witch's or the dormouse's choice, a loaded game): the season's
    /// own weather begins, and the snow lies down or melts over the next minutes; with <paramref name="instant"/> the
    /// ground is at once as the season leaves it, and the sky stays as it is.
    /// </summary>
    internal void SetSeason(ValleySeason season, bool instant = false)
    {
        Year.Set(season);
        if (!instant)
        {
            Begin(Year.Welcome(Year.Season));
            return;
        }
        FallsAsSnow();
        // A spring morning still has the snow of the winter, which melts as the day goes on.
        snow =
            Year.Snows(Year.Season) ? 1
            : Year.Season == ValleySeason.Spring ? Mathf.Clamp(1 - clock * Year.SnowRate(ValleySeason.Spring, 0), 0, 1)
            : 0;
        wetness = Year.Damp(Year.Season);
        mud = wetness * Year.Mud(Year.Season);
        RenderingServer.GlobalShaderParameterSet("road_wetness", wetness);
        RenderingServer.GlobalShaderParameterSet(SnowUniform, snow);
        RenderingServer.GlobalShaderParameterSet(MudUniform, mud);
    }

    public override void _ExitTree()
    {
        // The valley of the next game, or of the title, starts with no snow and no mud.
        RenderingServer.GlobalShaderParameterSet(SnowUniform, 0f);
        RenderingServer.GlobalShaderParameterSet(MudUniform, 0f);
    }

    /// <summary>Whether what falls is snow now, 1 or 0, told to the drops at once when it changes.</summary>
    private float FallsAsSnow()
    {
        float snowing = Year.Snows(Year.Season) && !liquid ? 1 : 0;
        if (snowing != snowMode)
            rainMaterial.SetShaderParameter("snow", snowMode = snowing);
        return snowing;
    }

    /// <summary>The morning brings the next season and its own weather.</summary>
    private void TurnSeason()
    {
        Begin(Year.Welcome(Year.Turn()));
        SeasonTurned?.Invoke(Year.Season);
    }

    /// <summary>
    /// Keeps the snow and the mud as a test wants them, for the checks and the screenshots: the weather moves them on
    /// from there.
    /// </summary>
    internal void SetGround(float snowCover, float mudCover, float wet)
    {
        snow = Mathf.Clamp(snowCover, 0, 1);
        mud = Mathf.Clamp(mudCover, 0, 1);
        wetness = Mathf.Clamp(wet, 0, 1);
        RenderingServer.GlobalShaderParameterSet("road_wetness", wetness);
        RenderingServer.GlobalShaderParameterSet(SnowUniform, snow);
        RenderingServer.GlobalShaderParameterSet(MudUniform, mud);
    }

    /// <summary>
    /// Starts <paramref name="kind"/> of weather. The witch's evening and night move the clock of the day on to them and
    /// clear the sky. The sky changes over several seconds, or at once with <paramref name="instant"/> (a screenshot
    /// should not wait for it).
    /// </summary>
    internal void Begin(WeatherKind kind, bool instant = false, bool rain = false)
    {
        liquid = rain;
        FallsAsSnow();
        if (kind is WeatherKind.Evening or WeatherKind.Night)
        {
            clock = StartOf(kind == WeatherKind.Evening ? DayTime.Evening : DayTime.Night);
            kind = WeatherKind.Clear;
        }
        Current = kind;
        var (shortest, longest) = Year.Spell(Year.Season, kind == WeatherKind.Clear);
        remaining = random.RandfRange(shortest, longest);
        nextBolt = random.RandfRange(4, 7);
        flash = 0;
        bolt.Hide();
        if (instant)
        {
            cover = CoverTarget;
            evening = EveningTarget;
            nightfall = NightTarget;
        }
        atmosphere.ApplyWeather(cover, 0, evening, nightfall);
        TickNight(0);
        if (kind == WeatherKind.Clear)
            return;
        windDirection = Vector2.Right.Rotated(random.RandfRange(0, Mathf.Tau));
        var drift = windDirection * (kind == WeatherKind.Storm ? 5f : 1.5f);
        rainMaterial.SetShaderParameter("drift", drift);
    }

    /// <summary>How hard the wind blows now, from 0 in calm weather to 1.5 in a storm.</summary>
    internal float WindStrength => wind;

    /// <summary>The wind now, its direction scaled by <see cref="WindStrength"/>.</summary>
    internal Vector2 Wind => windDirection * wind;

    internal void Tick(float dt)
    {
        (clock, bool morning) = Advance(clock, dt, DayCycle);
        remaining -= dt;
        if (morning && SeasonCycle)
            TurnSeason();
        else if (remaining <= 0)
            Begin(Current != WeatherKind.Clear ? WeatherKind.Clear : Year.Roll(Year.Season, random.Randf(), Storms));

        float windTarget = Current switch
        {
            WeatherKind.Rain => .14f,
            WeatherKind.Storm => 1.5f,
            WeatherKind.Wind => 1.1f,
            _ => 0,
        };
        float rainTarget = Current switch
        {
            WeatherKind.Rain => .69f,
            WeatherKind.Storm => 1,
            _ => 0,
        };
        float previousCover = cover,
            previousFlash = flash;
        float previousEvening = evening,
            previousNight = nightfall;
        float previousWind = wind,
            previousWetness = wetness;
        cover = Mathf.MoveToward(cover, CoverTarget, dt * .23f);
        evening = Mathf.MoveToward(evening, EveningTarget, dt * .12f);
        nightfall = Mathf.MoveToward(nightfall, NightTarget, dt * .12f);
        wind = Mathf.MoveToward(wind, windTarget, dt * .45f);
        rainfall = Mathf.MoveToward(rainfall, rainTarget, dt * .35f);
        // In the winter what falls is snow, which lies down and leaves the ground dry and frozen; otherwise the snow
        // melts away, the rain wets the ground and the autumn stays damp between its rains.
        var season = Year.Season;
        float snowing = FallsAsSnow();
        bool raining = rainTarget > 0 && snowing == 0;
        float previousSnow = snow,
            previousMud = mud;
        snow = Mathf.MoveToward(snow, Year.Snows(season) ? 1 : 0, dt * Year.SnowRate(season, rainfall));
        float dryTarget =
            snowing > 0 ? 0
            : snow > .05f ? Mathf.Max(Year.Damp(season), .6f)
            : Year.Damp(season);
        wetness = Mathf.MoveToward(wetness, raining ? 1 : dryTarget, dt * (raining ? .075f : Year.Drying(season)));
        // Wet earth is mud, and so is the ground where the snow melts.
        float mudTarget = Mathf.Max(wetness * Year.Mud(season), snowing > 0 ? 0 : Mathf.Min(snow, 1) * .6f);
        mud = Mathf.MoveToward(mud, mudTarget, dt * .1f);
        if (snow != previousSnow)
            RenderingServer.GlobalShaderParameterSet(SnowUniform, snow);
        if (mud != previousMud)
            RenderingServer.GlobalShaderParameterSet(MudUniform, mud);

        rain.Visible = rainfall > .001f;
        if (rain.Visible)
        {
            rainTime += dt;
            rain.GlobalPosition = camera.GlobalPosition;
            rainMaterial.SetShaderParameter("rain_time", rainTime);
            rainMaterial.SetShaderParameter("intensity", rainfall);
        }
        else
            rainTime = 0;
        if (wind != previousWind || wind > 0)
            RenderingServer.GlobalShaderParameterSet("weather_wind", windDirection * wind);
        if (wetness != previousWetness)
            RenderingServer.GlobalShaderParameterSet("road_wetness", wetness);
        puddles.Tick(dt, car, secondCar, wetness, raining ? rainfall : 0);

        flash = Mathf.MoveToward(flash, 0, dt * 4);
        // A storm of the winter is a blizzard, with no lightning.
        if (Current == WeatherKind.Storm && snowing == 0 && (nextBolt -= dt) <= 0)
        {
            Strike();
            nextBolt = random.RandfRange(9, 16);
            flash = 1;
        }
        bolt.Visible = flash > .45f;
        if (
            cover != previousCover
            || flash != previousFlash
            || evening != previousEvening
            || nightfall != previousNight
        )
            atmosphere.ApplyWeather(cover, flash, evening, nightfall);
        TickNight(dt);
        TickSecond();
    }

    private float CoverTarget =>
        Current switch
        {
            WeatherKind.Rain => .62f,
            WeatherKind.Storm => 1,
            WeatherKind.Wind => .18f,
            // The autumn sky is grey even between its rains, and the winter one pale.
            _ => EveningTarget * .22f
                + Year.Season switch
                {
                    ValleySeason.Autumn => .16f,
                    ValleySeason.Winter => .1f,
                    _ => 0,
                },
        };

    /// <summary>How dark it is, from 0 by day to 1 at night: the car's lights and the fireflies follow it.</summary>
    internal float Darkness => Mathf.Max(evening * .6f, nightfall);

    /// <summary>The night is deep enough for the stars: the stargazer can show a constellation.</summary>
    internal bool StarsOut => nightfall > .6f;

    /// <summary>The fireflies, the headlights of the car and the lamps in the windows.</summary>
    private void TickNight(float dt)
    {
        float glow = Mathf.Clamp(nightfall + evening * .35f, 0, 1);
        night.Visible = glow > .01f;
        if (night.Visible)
        {
            fireflyTime += dt;
            night.GlobalPosition = car.GlobalPosition;
            fireflyMaterial.SetShaderParameter("glow_time", fireflyTime);
            fireflyMaterial.SetShaderParameter("intensity", glow);
        }
        headlights.Visible = Darkness > .02f;
        headlights.LightEnergy = Darkness * 4.5f;
        village.SetNightLights(Darkness > .35f);
        village.SetLampGlow(Darkness, car.GlobalPosition);
        Art.SetWindowLight((Darkness - .2f) / .4f);
    }

    private void CreateNight()
    {
        var specks = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh(),
            CustomAabb = new Aabb(new(-40, -3, -40), new(80, 10, 80)),
            InstanceCount = 120,
        };
        var seeds = new RandomNumberGenerator { Seed = 8321 };
        for (int i = 0; i < specks.InstanceCount; i++)
        {
            specks.SetInstanceTransform(i, Transform3D.Identity);
            specks.SetInstanceCustomData(i, new Color(seeds.Randf(), seeds.Randf(), seeds.Randf(), seeds.Randf()));
        }
        night = new Node3D { Name = "Night", Visible = false };
        night.AddChild(
            new MultiMeshInstance3D
            {
                Name = "Fireflies",
                Multimesh = specks,
                MaterialOverride = fireflyMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
        AddChild(night);
        headlights = Headlights();
        car.AddChild(headlights);
    }

    /// <summary>The headlights of a car; its front is -Z, as for the camera that looks over its roof from +Z.</summary>
    private static SpotLight3D Headlights() =>
        new()
        {
            Name = "Headlights",
            Position = new(0, .95f, -1.55f),
            RotationDegrees = new(-7, 0, 0),
            SpotRange = 48,
            SpotAngle = 34,
            SpotAngleAttenuation = .7f,
            LightColor = new Color("fff0c2"),
            LightEnergy = 0,
            Visible = false,
        };

    private Vehicle? secondCar;
    private Camera3D? secondView;
    private SpotLight3D? secondHeadlights;
    private MultiMeshInstance3D? secondRain;
    private Node3D? secondNight;

    /// <summary>The car that carries the second headlights and whether they shine as the first car's, for the checks.</summary>
    internal (Node? Car, bool LikeFirst) SecondLights =>
        secondHeadlights is { } lights && IsInstanceValid(lights)
            ? (lights.GetParent(), lights.Visible == headlights.Visible)
            : (null, false);

    /// <summary>
    /// The second car of the game for two and the camera of its half, or nulls when it goes: it has headlights of its
    /// own, the rain falls and the fireflies glow round it as round the first car, and its wheels splash the puddles.
    /// </summary>
    internal void FollowSecond(Vehicle? second, Camera3D? view)
    {
        secondView = view;
        if (second == secondCar)
            return;
        if (secondHeadlights != null && IsInstanceValid(secondHeadlights))
            secondHeadlights.QueueFree();
        secondRain?.QueueFree();
        secondNight?.QueueFree();
        (secondHeadlights, secondRain, secondNight) = (null, null, null);
        secondCar = second;
        if (second == null)
            return;
        secondHeadlights = Headlights();
        second.AddChild(secondHeadlights);
        // The copies share the drops, the specks and their materials with the first car's.
        secondRain = (MultiMeshInstance3D)rain.Duplicate();
        AddChild(secondRain);
        secondNight = (Node3D)night.Duplicate();
        AddChild(secondNight);
    }

    /// <summary>What the first car has of the rain and the night, the second car gets the same.</summary>
    private void TickSecond()
    {
        if (secondRain != null)
        {
            secondRain.Visible = rain.Visible;
            if (rain.Visible && secondView != null)
                secondRain.GlobalPosition = secondView.GlobalPosition;
        }
        if (secondNight != null)
        {
            secondNight.Visible = night.Visible;
            if (night.Visible && secondCar != null)
                secondNight.GlobalPosition = secondCar.GlobalPosition;
        }
        if (secondHeadlights != null)
        {
            secondHeadlights.Visible = headlights.Visible;
            secondHeadlights.LightEnergy = headlights.LightEnergy;
        }
    }

    private void CreateRain()
    {
        var drops = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh(),
            CustomAabb = new Aabb(new(-25, -10, -25), new(50, 24, 50)),
            InstanceCount = 1600,
        };
        for (int i = 0; i < drops.InstanceCount; i++)
        {
            drops.SetInstanceTransform(i, Transform3D.Identity);
            drops.SetInstanceCustomData(i, new Color(random.Randf(), random.Randf(), random.Randf(), random.Randf()));
        }
        rain = new MultiMeshInstance3D
        {
            Multimesh = drops,
            MaterialOverride = rainMaterial,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(rain);
    }

    private void Strike()
    {
        var forward = -camera.GlobalBasis.Z;
        forward.Y = 0;
        var direction = forward.Normalized().Rotated(Vector3.Up, random.RandfRange(-.35f, .35f));
        var center = camera.GlobalPosition + direction * random.RandfRange(120, 175);
        float strikeHeight = Mathf.Max(center.Y - 2, ground.Height(center.X, center.Z) + 1);
        var right = camera.GlobalBasis.X;
        var tip = new Vector3(center.X, strikeHeight + 42, center.Z);
        boltMesh.ClearSurfaces();
        boltMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 10; i++)
        {
            var end = tip + right * random.RandfRange(-3.2f, 3.2f);
            end.Y = strikeHeight + (9 - i) * 4.2f + (i == 9 ? 0 : random.RandfRange(-.8f, .8f));
            Segment(tip, end, .27f - i * .022f);
            if (i is 2 or 5)
            {
                var fork = end - Vector3.Up * 3.7f + right * (i == 2 ? 3.3f : -3.7f);
                Segment(tip, fork, .11f);
                Segment(fork, fork - Vector3.Up * 4.7f + right * (i == 2 ? 3.9f : -4.2f), .065f);
            }
            tip = end;
        }
        boltMesh.SurfaceEnd();

        void Segment(Vector3 from, Vector3 to, float width)
        {
            var side = right * width;
            boltMesh.SurfaceAddVertex(from - side);
            boltMesh.SurfaceAddVertex(to - side);
            boltMesh.SurfaceAddVertex(from + side);
            boltMesh.SurfaceAddVertex(from + side);
            boltMesh.SurfaceAddVertex(to - side);
            boltMesh.SurfaceAddVertex(to + side);
        }
    }
}
