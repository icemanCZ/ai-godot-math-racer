using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>): her panel, the calendar with a picture and
/// a stamp for each of the eight lessons and a green check mark under each lesson that is open, and with a full calendar
/// four pictures of the valley in its seasons; the row of the tree's looks to tap in the year's order; the wardrobe of
/// sixteen clothes to choose for Hajánek; and the corner panel of a lesson. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer seasonsHud = null!;
    private SeasonsPicture seasonsHudLesson = null!;
    private SeasonsPicture seasonsHudWanted = null!;
    private TrafficDots seasonsDots = null!;
    private Label seasonsNote = null!;

    internal void DormouseHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + SeasonsTexts.DormouseHint;
    }

    private void SetupSeasons()
    {
        seasonsHud = new PanelContainer
        {
            Name = "SeasonsHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("4f7a3a", .9f);
        seasonsHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(seasonsHud);
        seasonsHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        seasonsHud.OffsetLeft = 32;
        seasonsHud.OffsetRight = 32 + 460;
        seasonsHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        seasonsHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        seasonsHudLesson = new SeasonsPicture
        {
            Name = "SeasonsHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(seasonsHudLesson);
        seasonsHudWanted = new SeasonsPicture
        {
            Name = "SeasonsHudWanted",
            CustomMinimumSize = new(140, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(seasonsHudWanted);
        seasonsDots = new TrafficDots { Name = "SeasonsDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(seasonsDots);
        seasonsNote = HudLabel("SeasonsNote", 19);
        seasonsNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        seasonsNote.CustomMinimumSize = new(360, 0);
        column.AddChild(seasonsNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now, a ring for each of the <paramref name="goal"/> tasks with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void SeasonsHud(bool visible, int? lesson, SeasonsSketch? wanted, int done, int goal, string note)
    {
        seasonsHud.Visible = visible && !modal.Visible;
        if (!seasonsHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        seasonsHud.OffsetTop = top;
        seasonsHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            seasonsHudLesson.Sketch = new SeasonsSketch(SeasonsPictureKind.Lesson) { Number = shown };
        seasonsHudWanted.Visible = wanted != null;
        if (wanted != null)
            seasonsHudWanted.Sketch = wanted;
        seasonsDots.Visible = lesson != null && goal > 0;
        seasonsDots.Show(done, goal);
        seasonsNote.Text = note;
        seasonsNote.Visible = note != "";
        seasonsHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool SeasonsHudShown => seasonsHud.Visible;

    internal string SeasonsHudNote => seasonsHud.Visible ? seasonsNote.Text : "";

    internal SeasonsPictureKind? SeasonsHudWanted =>
        seasonsHud.Visible && seasonsHudWanted.Visible ? seasonsHudWanted.Kind : null;

    /// <summary>
    /// The dormouse's panel: the calendar of eight lessons, each with its picture, its stamp once done and a green check
    /// mark that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and
    /// none has one while the trailer is busy elsewhere. With a full calendar, four pictures of the valley choose its
    /// season, the one chosen with a gold frame. Below, the stamps that bring Hajánek.
    /// </summary>
    internal void SeasonsPanel(
        Character dormouse,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        ValleySeason valley,
        CollectorPet? kit,
        bool resettable
    )
    {
        Clear();
        Text(dormouse.DisplayName, 30);
        var card = new PanelContainer { Name = "SeasonsCalendar" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("7cc24a");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "SeasonsLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"SeasonsLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new SeasonsPicture
                {
                    Name = $"SeasonsStamp{i}",
                    Sketch = new SeasonsSketch(SeasonsPictureKind.Lesson) { Number = i },
                    Faded = !open[i] && !stamps[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(92, 92),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            if (!open[i] || !free)
            {
                cell.AddChild(new Control { CustomMinimumSize = new(110, 58) });
                continue;
            }
            int lesson = i;
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddChild(row);
            var go = AcceptButton(
                () => Send(new UiIntent.SeasonsLesson(lesson)),
                $"SeasonsStart{i}",
                SeasonsTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        if (full)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "SeasonsValleyRow" };
            row.AddThemeConstantOverride("separation", 18);
            content.AddChild(row);
            foreach (
                var season in new[]
                {
                    ValleySeason.Spring,
                    ValleySeason.Summer,
                    ValleySeason.Autumn,
                    ValleySeason.Winter,
                }
            )
            {
                int value = (int)season;
                var button = SeasonsButton(
                    new SeasonsSketch(SeasonsPictureKind.Valley) { Number = value },
                    $"SeasonsValley{season}",
                    SeasonsTexts.ValleyButton(season),
                    () => Send(new UiIntent.SeasonsValley(value)),
                    row
                );
                button.CustomMinimumSize = new(112, 92);
                if (season == valley)
                    button.AddThemeStyleboxOverride("normal", Style("ffc928", 16));
                first ??= button;
            }
        }
        PetGoal(kit, new SeasonsPicture { Sketch = new SeasonsSketch(SeasonsPictureKind.Calendar) });
        CardResetButton(LessonCard.Seasons, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }

    /// <summary>The panel of the tree's looks: four trees in a shuffled row, and the row of the year filled as they are tapped.</summary>
    internal void SeasonsOrder(Character dormouse, IReadOnlyList<Season> shuffled, IReadOnlyList<Season> tapped)
    {
        Clear();
        Text(dormouse.DisplayName, 26);
        var placed = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "SeasonsOrderRow" };
        placed.AddThemeConstantOverride("separation", 14);
        content.AddChild(placed);
        for (int i = 0; i < 4; i++)
        {
            var slot = new PanelContainer { CustomMinimumSize = new(120, 130) };
            slot.AddThemeStyleboxOverride("panel", Style(i < tapped.Count ? "e6f2d8" : "ece6d8", 14));
            placed.AddChild(slot);
            if (i < tapped.Count)
                slot.AddChild(
                    new SeasonsPicture
                    {
                        Name = $"SeasonsPlaced{i}",
                        Sketch = new SeasonsSketch(SeasonsPictureKind.Tree) { Season = tapped[i] },
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                    }
                );
        }
        var looks = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "SeasonsLooks" };
        looks.AddThemeConstantOverride("separation", 18);
        content.AddChild(looks);
        Button? first = null;
        foreach (var look in shuffled)
        {
            int value = (int)look;
            var button = SeasonsButton(
                new SeasonsSketch(SeasonsPictureKind.Tree) { Season = look },
                $"SeasonsLook{look}",
                SeasonsTexts.Season(look),
                () => Send(new UiIntent.SeasonsLook(value)),
                looks
            );
            button.CustomMinimumSize = new(120, 140);
            button.Disabled = tapped.Contains(look);
            if (!button.Disabled)
                first ??= button;
        }
        var back = BackButton();
        (first ?? back).GrabFocus();
    }

    /// <summary>
    /// The wardrobe: the weather Hajánek goes out in, the sixteen clothes (those he wears already are pale), the ones
    /// chosen with a gold frame, and the green check mark that puts them on the trailer.
    /// </summary>
    internal void SeasonsWardrobe(
        Character dormouse,
        DressWeather weather,
        IReadOnlyList<Clothes> chosen,
        IReadOnlyList<Clothes> worn
    )
    {
        Clear();
        Text(dormouse.DisplayName, 26);
        var top = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "SeasonsWeatherRow" };
        content.AddChild(top);
        top.AddChild(
            new SeasonsPicture
            {
                Name = "SeasonsDressWeather",
                Sketch = new SeasonsSketch(SeasonsPictureKind.Dress) { Dress = weather },
                CustomMinimumSize = new(120, 96),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var grid = new GridContainer { Columns = 8, Name = "SeasonsClothes" };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(grid);
        Button? first = null;
        foreach (var piece in SeasonsPlans.AllClothes)
        {
            int value = (int)piece;
            var button = SeasonsButton(
                new SeasonsSketch(SeasonsPictureKind.Clothes) { Clothes = piece },
                $"SeasonsClothes{piece}",
                SeasonsTexts.Clothes(piece),
                () => Send(new UiIntent.SeasonsClothes(value)),
                grid
            );
            button.CustomMinimumSize = new(88, 88);
            button.Disabled = worn.Contains(piece);
            if (chosen.Contains(piece))
                button.AddThemeStyleboxOverride("normal", Style("ffc928", 16));
            if (!button.Disabled)
                first ??= button;
        }
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "SeasonsActions" };
        content.AddChild(actions);
        var load = SeasonsButton(
            new SeasonsSketch(SeasonsPictureKind.Load),
            "SeasonsLoad",
            SeasonsTexts.LoadSpoken,
            () => Send(new UiIntent.SeasonsLoad()),
            actions
        );
        load.CustomMinimumSize = new(120, 80);
        load.Disabled = chosen.Count == 0;
        var back = BackButton();
        (chosen.Count > 0 ? load : first ?? back).GrabFocus();
    }

    /// <summary>The clothes chosen in the wardrobe as the panel shows them, for the checks.</summary>
    internal IReadOnlyList<string> SeasonsPanelButtons =>
        modal.Visible
            ? content.FindChildren("Seasons*", "Button", true, false).Select(node => node.Name.ToString()).ToArray()
            : System.Array.Empty<string>();

    /// <summary>A button that is a picture of the wheel of the year, read aloud with <paramref name="spoken"/>.</summary>
    private Button SeasonsButton(
        SeasonsSketch sketch,
        string name,
        string spoken,
        System.Action action,
        Container parent
    )
    {
        var button = Button("", action, parent, narrate: false);
        button.Name = name;
        button.AccessibilityName = spoken;
        button.TooltipText = spoken;
        NarrateHighlight(button, () => spoken);
        var picture = new SeasonsPicture { Sketch = sketch, MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return button;
    }
}
