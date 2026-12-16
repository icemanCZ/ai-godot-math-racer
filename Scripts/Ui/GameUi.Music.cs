using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// The music glade of the blackbird Bedřich (<c>docs/MUSIC_PLAN.md</c>): his panel, the card of music with a picture and
/// a note for each of the eight lessons and a green check mark under each lesson that is open, and with a full card the
/// six songs of the singing road; and the corner panel of a lesson. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer musicHud = null!;
    private MusicPicture musicHudLesson = null!;
    private MusicPicture musicHudWanted = null!;
    private TrafficDots musicDots = null!;
    private Label musicNote = null!;

    internal void BandmasterHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + MusicTexts.BandmasterHint;
    }

    private void SetupMusic()
    {
        musicHud = new PanelContainer
        {
            Name = "MusicHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("3c3a5a", .9f);
        musicHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(musicHud);
        musicHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        musicHud.OffsetLeft = 32;
        musicHud.OffsetRight = 32 + 460;
        musicHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        musicHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        musicHudLesson = new MusicPicture
        {
            Name = "MusicHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(musicHudLesson);
        musicHudWanted = new MusicPicture
        {
            Name = "MusicHudWanted",
            CustomMinimumSize = new(180, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(musicHudWanted);
        musicDots = new TrafficDots { Name = "MusicDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(musicDots);
        musicNote = HudLabel("MusicNote", 19);
        musicNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        musicNote.CustomMinimumSize = new(360, 0);
        column.AddChild(musicNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now, a ring for each of the <paramref name="goal"/> tasks with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void MusicHud(bool visible, int? lesson, MusicSketch? wanted, int done, int goal, string note)
    {
        musicHud.Visible = visible && !modal.Visible;
        if (!musicHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        musicHud.OffsetTop = top;
        musicHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            musicHudLesson.Sketch = new MusicSketch(MusicPictureKind.Lesson) { Number = shown };
        musicHudWanted.Visible = wanted != null;
        if (wanted != null)
            musicHudWanted.Sketch = wanted;
        musicDots.Visible = lesson != null && goal > 0;
        musicDots.Show(done, goal);
        musicNote.Text = note;
        musicNote.Visible = note != "";
        musicHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool MusicHudShown => musicHud.Visible;

    internal string MusicHudNote => musicHud.Visible ? musicNote.Text : "";

    internal MusicPictureKind? MusicHudWanted =>
        musicHud.Visible && musicHudWanted.Visible ? musicHudWanted.Kind : null;

    /// <summary>
    /// The blackbird's panel: the card of eight lessons, each with its picture, its note once done and a green check mark
    /// that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and none
    /// has one while the trailer is busy elsewhere. With a full card, six songs choose what the singing road plays, the
    /// one chosen with a gold frame. Below, the notes that bring Ťukálek.
    /// </summary>
    internal void MusicPanel(
        Character bandmaster,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        MusicSong roadSong,
        CollectorPet? chick,
        bool resettable
    )
    {
        Clear();
        Text(bandmaster.DisplayName, 30);
        var card = new PanelContainer { Name = "MusicCard" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("3c3a5a");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "MusicLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"MusicLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new MusicPicture
                {
                    Name = $"MusicStamp{i}",
                    Sketch = new MusicSketch(MusicPictureKind.Lesson) { Number = i },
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
                () => Send(new UiIntent.MusicLesson(lesson)),
                $"MusicStart{i}",
                MusicTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its note is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        if (full)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "MusicSongRow" };
            row.AddThemeConstantOverride("separation", 14);
            content.AddChild(row);
            foreach (var song in MusicPlans.Songs)
            {
                int value = (int)song;
                var button = Button("", () => Send(new UiIntent.MusicRoadSong(value)), row, narrate: false);
                string spoken = MusicTexts.SongButton(song);
                button.Name = $"MusicSong{song}";
                button.AccessibilityName = spoken;
                button.TooltipText = spoken;
                NarrateHighlight(button, () => spoken);
                var picture = new MusicPicture
                {
                    Sketch = new MusicSketch(MusicPictureKind.Song) { Song = song },
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                };
                button.AddChild(picture);
                picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                button.CustomMinimumSize = new(96, 84);
                if (song == roadSong)
                    button.AddThemeStyleboxOverride("normal", Style("3c3a5a", 16));
                first ??= button;
            }
        }
        PetGoal(chick, new MusicPicture { Sketch = new MusicSketch(MusicPictureKind.Card) });
        CardResetButton(LessonCard.Music, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
