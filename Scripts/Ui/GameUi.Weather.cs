using System;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Valley;

namespace MathRacer.Ui;

public partial class GameUi
{
    private Godot.Control valleyTimeHud = null!;
    private YearBar valleyYearBar = null!;
    private ClockPicture valleyClockPicture = null!;

    /// <summary>
    /// The badge left of the coins: the year as a bar of its four seasons with a marker of now, and the clock of the
    /// valley as a dial with its hour hand and a sun or a moon, for a child who cannot read the time yet.
    /// </summary>
    private void SetupValleyTime()
    {
        var panel = new Godot.PanelContainer
        {
            Name = "ValleyTimeHud",
            MouseFilter = Godot.Control.MouseFilterEnum.Ignore,
        };
        panel.AddThemeStyleboxOverride("panel", CoinPanelStyle());
        root.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Godot.Control.LayoutPreset.TopRight);
        panel.OffsetLeft = -552;
        panel.OffsetRight = -252;
        panel.OffsetTop = 24;
        panel.OffsetBottom = 92;
        valleyTimeHud = panel;
        var row = new Godot.HBoxContainer { MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 10);
        panel.AddChild(row);
        valleyYearBar = new YearBar
        {
            Name = "HudYear",
            CustomMinimumSize = new(196, 52),
            MouseFilter = Godot.Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(valleyYearBar);
        valleyClockPicture = new ClockPicture
        {
            Name = "HudClock",
            Kind = ClockPictureKind.Now,
            CustomMinimumSize = new(60, 52),
            MouseFilter = Godot.Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(valleyClockPicture);
    }

    /// <summary>
    /// Shows the season of the valley, how far it has gone (<paramref name="progress"/>, 0 to 1) and the clock:
    /// <paramref name="hours"/> of the whole day (0 to 24), in whole minutes, so the badge is drawn again about once a
    /// second; <paramref name="night"/> puts the moon by the dial.
    /// </summary>
    internal void ValleyTime(ValleySeason season, float progress, float hours, bool night)
    {
        float minutes = Godot.Mathf.Floor(hours * 60) / 60;
        valleyYearBar.Season = season;
        valleyYearBar.Progress = Godot.Mathf.Floor(progress * 200) / 200;
        valleyClockPicture.Hours = minutes;
        valleyClockPicture.Night = night;
        valleyTimeHud.AccessibilityName = Texts.ValleyTime(season, (int)minutes);
    }

    internal void WitchHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = controller ? Texts.ACarodejnice : Texts.ECarodejnice;
    }

    /// <summary>
    /// The witch's panel: the weather of the day, the sun, the evening and the night, and below them the four seasons of
    /// the year, the season now framed in gold.
    /// </summary>
    internal void WeatherChoice(Character witch, Action<WeatherKind> select, ValleySeason season)
    {
        Clear();
        Text(witch.DisplayName, 30);
        // Two rows of three: the weather of the day, then the sun, the evening and the night.
        var row = new Godot.GridContainer { Columns = 3 };
        row.AddThemeConstantOverride("h_separation", 12);
        row.AddThemeConstantOverride("v_separation", 12);
        content.AddChild(row);
        foreach (
            var (kind, icon, name) in new[]
            {
                (WeatherKind.Rain, "rain", Texts.Dest),
                (WeatherKind.Wind, "wind", Texts.Vitr),
                (WeatherKind.Storm, "storm", Texts.Bourka),
                (WeatherKind.Clear, "clear", "Jasno"),
                (WeatherKind.Evening, "evening", Texts.Vecer),
                (WeatherKind.Night, "night", Texts.Noc),
            }
        )
        {
            var button = IconButton(icon, () => select(kind), "Weather_" + kind, row);
            button.AccessibilityName = name;
            button.TooltipText = name;
        }
        // The seasons of the year in their order, from the spring.
        var seasons = new Godot.HBoxContainer
        {
            Alignment = Godot.BoxContainer.AlignmentMode.Center,
            Name = "WitchSeasons",
        };
        seasons.AddThemeConstantOverride("separation", 12);
        content.AddChild(seasons);
        foreach (var each in Year.Order)
        {
            int value = (int)each;
            var button = SeasonsButton(
                new SeasonsSketch(SeasonsPictureKind.Valley) { Number = value },
                $"WitchSeason{each}",
                Texts.SeasonName(each),
                () => Send(new UiIntent.WitchSeason(value)),
                seasons
            );
            button.CustomMinimumSize = new(104, 84);
            if (each == season)
                button.AddThemeStyleboxOverride("normal", Style("ffc928", 16));
        }
        BackButton();
    }
}
