using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The music glade of the blackbird bandmaster Bedřich (<c>docs/MUSIC_PLAN.md</c>), an activity without a question that
/// teaches listening: high and low, up and down, loud and quiet, fast and slow, rhythm, the instruments and tunes. Kos
/// Bedřich's panel (state <see cref="GameState.MusicStatus"/>) shows the card of music, a note for each of eight lessons,
/// and with a full card the songs of the singing road. A green check mark puts the car at the gate with the trailer and
/// begins a lesson (<see cref="MusicLesson"/>); here the car's place becomes the glade's sounds (the bars of the tone
/// stairs ring as the car drives over them, the singing road plays a note at each groove, each shelf of the shed plays
/// its instrument), and the lesson's events become his words, the load of the trailer, the pads and bars that glow, the
/// corner panel, the notes of the card, the coins and the woodpecker chick Ťukálek (<c>Game.MusicEvents.cs</c>). The
/// talk key taps the rhythm on the stump. Only the card and the song of the road are saved (<c>SaveData.Music</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard musicCard = new(MusicPlans.Lessons);
    private MusicLesson? musicLesson;

    /// <summary>What the trailer shows of the lesson's load; empty when it shows nothing.</summary>
    private string musicCargoKey = "";

    /// <summary>How many lessons were begun since the game started, which draws each one's tasks.</summary>
    private int musicLessonsBegun;

    private MusicSong roadSong = MusicPlans.FirstRoadSong;
    private string musicFlash = "";
    private double musicFlashTime;

    /// <summary>What the car was on in the last frame: a bar, a pad, the place on the road; for the glade's sounds.</summary>
    private int musicBar = -1;
    private MusicSpot musicSpot;
    private float musicRoadS = -1;
    private (MusicSong Song, (float S, int Note)[] Grooves) musicGrooves = (MusicSong.Kubo, []);

    /// <summary>Things the game does a moment later: a sound after the words, a bar blinking in turn, a peck.</summary>
    private readonly List<(double At, Action Do)> musicCues = new();
    private double musicClock;

    /// <summary>When the metronome of the steady lap claps next, and until when the music box plays from its bush.</summary>
    private double musicClapAt,
        musicBoxUntil;

    private bool MusicWanted => world.MusicGlade != null && world.Bandmaster != null && world.MusicPlace != null;

    private bool MusicCardFull => musicCard.Full;

    /// <summary>Every lesson hitches the trailer: no other task may use it meanwhile.</summary>
    private bool MusicUseTrailer => musicLesson != null;

    /// <summary>The blackbird's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool MusicFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && duoLesson == null
        && !footballMatch.Playing
        && mazeRun == null
        && marketLesson == null
        && danceLesson == null
        && seasonsLesson == null
        && iceShift == null;

    /// <summary>The blackbird shows his mark while the card is not full and no lesson is under way.</summary>
    private bool BandmasterAwaits => MusicWanted && musicLesson == null && MusicFree && !MusicCardFull;

    /// <summary>The card, the song of the road and the lesson under way, for the checks.</summary>
    internal bool[] MusicStamps => musicCard.Stamps;

    internal MusicSong RoadSongNow => roadSong;

    internal MusicLesson? MusicLessonNow => musicLesson;

    /// <summary>The blackbird's panel: the card of music, and with a full card the songs of the road.</summary>
    internal void OpenBandmaster(Character bandmaster)
    {
        if (bandmaster.Role is not MusicRole || !MusicWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.MusicStatus, bandmaster);
        ShowMusic();
        Speak(
            !MusicFree ? MusicTexts.Busy
                : musicLesson != null ? MusicTexts.UnderWay
                : musicCard.Count == 0 ? bandmaster.Greeting + "\n" + MusicTexts.Wanted
                : MusicCardFull ? MusicTexts.AllStamps
                : MusicTexts.Again,
            bandmaster
        );
    }

    private void ShowMusic()
    {
        if (nearby is not { Role: MusicRole } bandmaster)
            return;
        ui.MusicPanel(
            bandmaster,
            musicCard.Stamps,
            Enumerable.Range(0, MusicPlans.Lessons).Select(musicCard.Open).ToArray(),
            MusicFree && musicLesson == null,
            musicCard.EverFull,
            roadSong,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.WoodpeckerChick),
            CardResettable(LessonCard.Music)
        );
    }

    /// <summary>A green check mark of the card: the car goes to the gate with the trailer, and the lesson begins.</summary>
    internal void BeginMusicLesson(int lesson)
    {
        if (
            State != GameState.MusicStatus
            || nearby is not { Role: MusicRole } bandmaster
            || !MusicWanted
            || lesson < 0
            || lesson >= MusicPlans.Lessons
            || !musicCard.Open(lesson)
            || !MusicFree
            || musicLesson != null
        )
            return;
        var kind = (MusicLessonKind)lesson;
        int seed = Settings.Seed * 7949 + 173 * ++musicLessonsBegun + lesson;
        bandmaster.Celebrate();
        CloseInteraction();
        musicLesson = new MusicLesson(kind, MusicRules.Tasks(kind, seed));
        musicFlashTime = 0;
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        trailer.SetCargo(null);
        musicCargoKey = "";
        world.MusicGlade!.Sleep(false);
        world.MusicGlade.Player.Stop();
        musicCues.Clear();
        PutMusicCar(MusicPlans.Start, MusicPlans.StartDirection);
        UpdatePostGuides();
        var words = new List<string> { MusicTexts.Intro(lesson) };
        HandleMusicEvents(musicLesson, musicLesson.Begin().ToArray(), words);
    }

    /// <summary>Puts the car at a point of the glade facing a way of it, and tells the lesson.</summary>
    private void PutMusicCar(Vector2 point, Vector2 direction)
    {
        if (world.MusicGlade is not { } glade)
            return;
        vehicle.SetPose(glade.WorldAt(point, .15f), glade.Site.Heading(direction));
        var local = glade.Site.ToLocal(vehicle.Position);
        musicLesson?.Teleported(local);
        musicBar = MusicPlans.BarAt(local) ?? -1;
        musicSpot = MusicPlans.SpotAt(local);
        musicRoadS = -1;
    }

    /// <summary>Does <paramref name="what"/> after <paramref name="seconds"/>.</summary>
    private void MusicCue(float seconds, Action what) => musicCues.Add((musicClock + seconds, what));

    /// <summary>
    /// The glade moves on: its sounds follow the car (the bars, the grooves of the road, the shelves of the shed, the
    /// musicians); the lesson under way is told where the car is, and what it did is said and paid; the glows, the
    /// trailer and the corner panel follow.
    /// </summary>
    private void TickMusic(double delta)
    {
        if (State is GameState.Title || world.MusicGlade is not { } glade)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        musicClock += dt;
        for (int i = musicCues.Count - 1; i >= 0; i--)
            if (musicCues[i].At <= musicClock)
            {
                var cue = musicCues[i];
                musicCues.RemoveAt(i);
                cue.Do();
            }
        bool exploring = State == GameState.Exploring;
        var local = glade.Site.ToLocal(vehicle.Position);
        bool near = MusicPlans.InYard(local, 40);
        glade.Tick(dt, near);
        if (exploring && musicFlashTime > 0)
            musicFlashTime -= delta;
        if (musicLesson != null && !MusicFree)
            EndMusicLesson(MusicTexts.Stopped);
        if (exploring && dt > 0 && MusicPlans.InYard(local, 1))
            SoundMusicGlade(glade, local);
        if (exploring && dt > 0 && musicLesson is { } lesson)
        {
            var events = lesson.Tick(local, dt);
            if (events.Count > 0)
                HandleMusicEvents(lesson, events.ToArray(), new List<string>());
            TickMusicTask(glade);
        }
        ShowMusicGlade(glade);
        ShowMusicHud(exploring);
    }

    /// <summary>
    /// The sounds of the glade as the car drives: a bar rings as the car comes onto it, the road plays the next note of
    /// its song at each groove, a shelf of the shed plays its instrument and a musician who holds his plays his.
    /// </summary>
    private void SoundMusicGlade(MusicGlade glade, Vector2 local)
    {
        int bar = MusicPlans.BarAt(local) ?? -1;
        if (bar >= 0 && bar != musicBar)
        {
            glade.Player.Play(MusicTimbre.Bar, bar);
            glade.LightBar(bar);
        }
        musicBar = bar;
        var spot = MusicPlans.SpotAt(local);
        if (spot != musicSpot && spot.Kind != MusicSpotKind.None)
        {
            if (spot.Kind == MusicSpotKind.Shed && !MusicHolds((Instrument)spot.Index))
                glade.Player.Solo((Instrument)spot.Index);
            if (spot.Kind == MusicSpotKind.Stage && MusicHolds((Instrument)spot.Index))
            {
                glade.Player.Solo((Instrument)spot.Index, 0, glade.SeatAt((Instrument)spot.Index));
                glade.BandPlays(1.5f);
            }
            if (spot.Kind == MusicSpotKind.Drum && musicLesson?.Task?.Kind != MusicTaskKind.LoudOrQuiet)
                glade.Player.Play(MusicTimbre.Drum, 0, 0, 3);
        }
        musicSpot = spot;
        // The singing road: the lesson's song, or the song of the road.
        var song = musicLesson?.RoadSong ?? roadSong;
        if (musicGrooves.Song != song || musicGrooves.Grooves.Length == 0)
            musicGrooves = (song, MusicPlans.Grooves(song));
        var (s, off) = MusicPlans.NearestOnRoad(local);
        if (off > MusicPlans.RoadHalf + 1.5f)
        {
            musicRoadS = -1;
            return;
        }
        if (musicRoadS >= 0)
        {
            var notes = MusicSongs.Notes(song);
            foreach (var (at, note) in musicGrooves.Grooves)
                if (Tasks.MusicLesson.Crossed(musicRoadS, s, at, MusicPlans.RoadLength))
                    glade.Player.Play(MusicTimbre.Bar, notes[note].Tone, 0, -2);
        }
        musicRoadS = s;
    }

    /// <summary>Whether a musician holds his instrument: in a lesson as it stands, else all once the band lesson is done.</summary>
    private bool MusicHolds(Instrument instrument) =>
        musicLesson?.Holds(instrument) ?? musicCard.WasEarned((int)MusicLessonKind.Band);

    /// <summary>What a task does while it runs: the metronome of the steady lap, the music box that plays on.</summary>
    private void TickMusicTask(MusicGlade glade)
    {
        if (musicLesson?.Task is not { } task)
            return;
        if (task.Kind == MusicTaskKind.Steady && musicClock >= musicClapAt)
        {
            musicClapAt = musicClock + MusicSongs.MiddleQuarter;
            glade.Player.Play(MusicTimbre.Clap, 0, 0, 2);
        }
        if (task.Kind == MusicTaskKind.MusicBox && !musicLesson.BoxFound && musicClock >= musicBoxUntil)
            musicBoxUntil = musicClock + PlayMusicBox(glade, task.Bush) + 1.5f;
    }

    /// <summary>The lullaby of the music box from its bush, heard louder the nearer the car comes.</summary>
    private static float PlayMusicBox(MusicGlade glade, int bush) =>
        glade.Player.Song(MusicTimbre.Box, MusicSong.Lullaby, .42f, 0, 4, glade.BushSound(bush), 2);

    /// <summary>What the glade shows for the lesson under way, or as it stands between lessons.</summary>
    private void ShowMusicGlade(MusicGlade glade)
    {
        var lesson = musicLesson;
        var task = lesson?.Task;
        Instrument? carried = lesson?.Cargo is { Kind: MusicCargo.Instrument } held ? held.Instrument : null;
        glade.ShowHeld(MusicHolds, carried);
        glade.ShowAnimals(lesson?.Cargo is { Kind: MusicCargo.Animal } animal ? animal.Animal : null);
        glade.ShowBoxHome(
            lesson?.Kind == MusicLessonKind.Loud && task?.Kind != MusicTaskKind.LoudOrQuiet && lesson.Done > 3
        );
        glade.Glow(lesson == null ? [] : MusicGlowOf(lesson));
        glade.GlowBars(
            task is { Gold: true, Kind: MusicTaskKind.FindLow } ? [0]
            : task is { Gold: true, Kind: MusicTaskKind.FindHigh } ? [MusicPlans.Bars - 1]
            : []
        );
        if (lesson == null)
        {
            if (glade.CardsShown > 0)
                glade.ShowCards(null);
            return;
        }
        if (task is { Kind: MusicTaskKind.Card } card)
        {
            if (glade.CardsShown == 0)
                glade.ShowCards(card.Cards);
        }
        else if (glade.CardsShown > 0)
            glade.ShowCards(null);
        string key = lesson.Cargo is { } cargo ? $"{cargo.Kind}{cargo.Animal}{cargo.Instrument}" : "";
        if (key == musicCargoKey || trailer.Dumping)
            return;
        musicCargoKey = key;
        trailer.SetCargo(lesson.Cargo is { } load ? MusicCargoNode(load) : null);
    }

    /// <summary>The load of the trailer as it is drawn on it.</summary>
    private static Node3D MusicCargoNode(MusicLoad load)
    {
        var node = new Node3D { Name = "MusicCargo" };
        Node3D model = load.Kind switch
        {
            MusicCargo.Animal => MusicModels.Animal(load.Animal, 1.3f),
            MusicCargo.MusicBox => MusicModels.MusicBox(1.4f),
            MusicCargo.Instrument => MusicModels.Instrument(
                load.Instrument,
                load.Instrument == Instrument.Bass ? .9f : 1.3f
            ),
            _ => new Node3D(),
        };
        // The trailer is seen from behind: a thing looks along the car (−Z).
        model.Rotation = new Vector3(0, Mathf.Pi, 0);
        node.AddChild(model);
        Graphics.Art.Outline(node, .015f);
        return node;
    }

    /// <summary>The pads that glow gold for the task under way, where the way is shown.</summary>
    private static IEnumerable<MusicSpot> MusicGlowOf(MusicLesson lesson)
    {
        if (lesson.Task is not { } task)
            yield break;
        bool loaded = lesson.Cargo != null;
        switch (task.Kind)
        {
            case MusicTaskKind.Animal when !loaded:
                yield return new MusicSpot(MusicSpotKind.Animals);
                break;
            case MusicTaskKind.Animal when task.Gold:
            case MusicTaskKind.HighOrLow when task.Gold:
                bool high = task.Kind == MusicTaskKind.Animal ? MusicPlans.IsHigh(task.Animal) : task.Tone >= 4;
                yield return new MusicSpot(high ? MusicSpotKind.High : MusicSpotKind.Low);
                break;
            case MusicTaskKind.LoudOrQuiet when task.Gold:
                yield return new MusicSpot(task.Loud ? MusicSpotKind.Drum : MusicSpotKind.Nest);
                break;
            case MusicTaskKind.MusicBox when loaded:
                yield return new MusicSpot(MusicSpotKind.Nest);
                break;
            case MusicTaskKind.FastOrSlow when task.Gold:
                yield return new MusicSpot(task.Quick ? MusicSpotKind.Hare : MusicSpotKind.Tortoise);
                break;
            case MusicTaskKind.Echo:
                yield return new MusicSpot(MusicSpotKind.Stump);
                break;
            case MusicTaskKind.Card when task.Gold:
                yield return new MusicSpot(MusicSpotKind.Card, task.Card);
                break;
            case MusicTaskKind.Fetch when loaded:
                yield return new MusicSpot(MusicSpotKind.Stage, (int)lesson.Cargo!.Value.Instrument);
                break;
            case MusicTaskKind.Fetch when task.Gold:
                yield return new MusicSpot(MusicSpotKind.Shed, (int)task.Instrument);
                break;
            case MusicTaskKind.Lowest or MusicTaskKind.Highest when task.Gold:
                var wanted = task.Kind == MusicTaskKind.Lowest ? MusicPlans.Deepest : MusicPlans.Highest;
                yield return new MusicSpot(MusicSpotKind.Stage, (int)wanted);
                break;
        }
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, a ring for each task and a note.</summary>
    private void ShowMusicHud(bool exploring)
    {
        string flash = musicFlashTime > 0 ? musicFlash : "";
        if (musicLesson is not { } lesson)
        {
            ui.MusicHud(exploring && flash != "", null, null, 0, 0, flash);
            return;
        }
        var sketch = MusicWish(lesson);
        string note = lesson.Task is { } task ? MusicTexts.Note(task.Kind) : "";
        ui.MusicHud(exploring, (int)lesson.Kind, sketch, lesson.Done, lesson.Goal, flash != "" ? flash : note);
    }

    /// <summary>What the corner panel shows the task under way wants.</summary>
    private static MusicSketch MusicWish(MusicLesson lesson)
    {
        if (lesson.Task is not { } task)
            return new MusicSketch(MusicPictureKind.Card);
        return task.Kind switch
        {
            MusicTaskKind.FindLow or MusicTaskKind.FindHigh or MusicTaskKind.HighOrLow => new MusicSketch(
                MusicPictureKind.HighLow
            )
            {
                Number =
                    task.Kind == MusicTaskKind.FindLow ? 0
                    : task.Kind == MusicTaskKind.FindHigh ? 1
                    : 2,
            },
            MusicTaskKind.Animal => new MusicSketch(MusicPictureKind.Animal) { Animal = task.Animal },
            MusicTaskKind.Way or MusicTaskKind.SameTone => new MusicSketch(MusicPictureKind.Way),
            MusicTaskKind.LoudOrQuiet => new MusicSketch(MusicPictureKind.Loud),
            MusicTaskKind.MusicBox => new MusicSketch(MusicPictureKind.Ear),
            MusicTaskKind.Listen or MusicTaskKind.Slow or MusicTaskKind.Fast or MusicTaskKind.Steady => new MusicSketch(
                MusicPictureKind.Tempo
            )
            {
                Number = (int)(lesson.Speed * 10),
                Song = task.Song ?? MusicSong.Star,
            },
            MusicTaskKind.FastOrSlow => new MusicSketch(MusicPictureKind.Tempo) { Number = -1 },
            MusicTaskKind.Echo or MusicTaskKind.Card => new MusicSketch(MusicPictureKind.Rhythm)
            {
                Rhythm = task.Kind == MusicTaskKind.Echo ? task.Rhythm : [],
                Number = lesson.Taps,
            },
            MusicTaskKind.Fetch or MusicTaskKind.Lowest or MusicTaskKind.Highest => new MusicSketch(
                MusicPictureKind.Band
            )
            {
                Number =
                    task.Kind == MusicTaskKind.Lowest ? 0
                    : task.Kind == MusicTaskKind.Highest ? 1
                    : -1,
            },
            MusicTaskKind.Melody => new MusicSketch(MusicPictureKind.Tune)
            {
                Rhythm = task.Tones,
                Hidden = !task.Gold,
                Number = lesson.Progress,
                Song = task.Song ?? MusicSong.Lullaby,
                Known = task.Song != null,
            },
            _ => new MusicSketch(MusicPictureKind.Tune)
            {
                Rhythm = Enumerable.Range(0, MusicPlans.Bars).ToArray(),
                Number = lesson.Progress,
            },
        };
    }

    private void FlashMusic(string note)
    {
        musicFlash = note;
        musicFlashTime = 5;
    }

    /// <summary>The glade shows the card: the notes for the chick and the flag.</summary>
    private void RefreshMusicWorld()
    {
        if (world.MusicGlade is not { } glade)
            return;
        glade.Stamps = musicCard.EarnedCount;
        glade.SetComplete(MusicCardFull);
    }

    /// <summary>The card is begun again (<see cref="ResetCard"/>): the chick and the song of the road stay.</summary>
    private void ResetMusicCard()
    {
        musicCard.Clear();
        RefreshMusicWorld();
    }

    /// <summary>A song of the blackbird's panel: the singing road plays it from now on. Only a full card offers it.</summary>
    internal void SetRoadSong(int song)
    {
        if (State != GameState.MusicStatus || !musicCard.EverFull || !Enum.IsDefined((MusicSong)song))
            return;
        roadSong = (MusicSong)song;
        ShowMusic();
        Speak(MusicTexts.RoadSong(roadSong), world.Bandmaster);
        world.MusicGlade?.Player.Song(MusicTimbre.Bar, roadSong, MusicSongs.MiddleQuarter, 1.5f);
        SaveProgress();
    }

    /// <summary>
    /// At the ball or a free dance of the dance meadow the forest band plays along once the card of music is full.
    /// Returns whether it plays.
    /// </summary>
    private bool BandPlaysAtBall()
    {
        if (!musicCard.EverFull || world.MusicGlade is not { } glade)
            return false;
        glade.Player.Band(MusicSong.Polka, MusicSongs.MiddleQuarter, _ => true, 2);
        return true;
    }

    /// <summary>Puts the card and the song of the road back from a save, before the pets are.</summary>
    private void RestoreMusic(MusicSave save)
    {
        EndMusicLesson(null);
        musicCard.Restore(save.Stamps, save.Earned);
        roadSong =
            musicCard.EverFull && Enum.IsDefined((MusicSong)save.RoadSong)
                ? (MusicSong)save.RoadSong
                : MusicPlans.FirstRoadSong;
        RefreshMusicWorld();
    }

    private MusicSave CaptureMusic() =>
        new()
        {
            Stamps = musicCard.Stamps,
            Earned = musicCard.Earned,
            RoadSong = (int)roadSong,
        };

    /// <summary>Whether the corner panel of the lesson shows, and its note, for the checks.</summary>
    internal bool MusicHudShown => ui.MusicHudShown;

    internal string MusicHudNote => ui.MusicHudNote;

    internal MusicPictureKind? MusicHudWanted => ui.MusicHudWanted;

    /// <summary>The blackbird's panel shuts, as its back button shuts it; for the checks.</summary>
    internal void CloseMusicPanel()
    {
        if (State == GameState.MusicStatus)
            CloseInteraction();
    }
}
