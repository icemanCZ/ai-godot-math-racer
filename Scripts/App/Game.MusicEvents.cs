using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Tasks;

namespace MathRacer.App;

/// <summary>
/// The music glade, its second part: what a step of a lesson did becomes the blackbird's words, the tunes, tones,
/// rhythms and songs of the glade and the coins of the game; the taps of the talk key on the stump; and the end of a
/// lesson with its note of the card. A tune is played after the words that ask for it, so that the two do not mix.
/// </summary>
public partial class Game
{
    /// <summary>What a step of the lesson did: the blackbird's words, the glade's sounds, the car put back and the coins.</summary>
    private void HandleMusicEvents(MusicLesson lesson, MusicEvent[] events, List<string> words)
    {
        var glade = world.MusicGlade!;
        var player = glade.Player;
        var bandmaster = world.Bandmaster;
        bool stamped = musicCard.WasEarned((int)lesson.Kind);
        var taskDone = events.FirstOrDefault(e => e.Kind == MusicEventKind.TaskDone);
        var task = taskDone is { Kind: MusicEventKind.TaskDone } done ? lesson.Tasks[done.Number] : lesson.Task;
        bool sound = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case MusicEventKind.Asked:
                    words.Add(MusicAsk(lesson, lesson.Tasks[happened.Number]));
                    break;
                case MusicEventKind.Reset:
                    PutMusicCar(lesson.Pose.Point, lesson.Pose.Direction);
                    break;
                case MusicEventKind.Sound:
                    sound = true;
                    break;
                case MusicEventKind.Bar:
                    player.Play(MusicTimbre.Bar, happened.Number);
                    glade.LightBar(happened.Number, 1);
                    break;
                case MusicEventKind.ToneRight:
                    bandmaster?.Celebrate();
                    words.Add(
                        task?.Kind == MusicTaskKind.FindLow ? MusicTexts.LowRight
                            : task?.Kind == MusicTaskKind.FindHigh ? MusicTexts.HighRight
                            : MusicTexts.SameRight
                    );
                    break;
                case MusicEventKind.ToneWrong:
                    if (task?.Kind == MusicTaskKind.SameTone)
                    {
                        // Both tones, the one stood on and the one wanted, and which way to go.
                        player.Play(MusicTimbre.Bar, happened.Wanted, .8f);
                        words.Add(MusicTexts.SameWrong(happened.Number > happened.Wanted));
                    }
                    else
                        words.Add(MusicTexts.ToneWrong(happened.Number > happened.Wanted));
                    break;
                case MusicEventKind.EndRight:
                    bandmaster?.Celebrate();
                    words.Add(
                        task?.Kind == MusicTaskKind.Animal
                            ? MusicTexts.AnimalRight(task.Animal, happened.Flag)
                            : MusicTexts.EndRight(happened.Flag)
                    );
                    break;
                case MusicEventKind.EndWrong:
                    words.Add(
                        task?.Kind == MusicTaskKind.Animal
                            ? MusicTexts.AnimalWrong(task.Animal, happened.Flag)
                            : MusicTexts.EndWrong(happened.Flag)
                    );
                    break;
                case MusicEventKind.Loaded:
                    words.Add(MusicLoaded(happened.Load));
                    if (happened.Load.Kind == MusicCargo.Instrument)
                        player.Solo(happened.Load.Instrument);
                    if (happened.Load.Kind == MusicCargo.MusicBox)
                    {
                        player.Stop(2);
                        musicBoxUntil = double.MaxValue;
                    }
                    break;
                case MusicEventKind.Swapped:
                    break;
                case MusicEventKind.NoCargo:
                    words.Add(
                        task?.Kind switch
                        {
                            MusicTaskKind.Animal => MusicTexts.NoAnimal,
                            MusicTaskKind.Fetch => MusicTexts.NoInstrument,
                            MusicTaskKind.MusicBox => MusicTexts.NoBox,
                            _ => MusicTexts.NoCargo,
                        }
                    );
                    break;
                case MusicEventKind.WayRight:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.WayRight(happened.Way));
                    break;
                case MusicEventKind.WayWrong:
                    words.Add(MusicTexts.WayWrong(happened.Way));
                    break;
                case MusicEventKind.LoudRight:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.LoudRight(happened.Flag));
                    break;
                case MusicEventKind.LoudWrong:
                    words.Add(MusicTexts.LoudWrong(happened.Flag));
                    break;
                case MusicEventKind.BushEmpty:
                    words.Add(MusicTexts.BushEmpty);
                    break;
                case MusicEventKind.BoxHome:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.BoxHome);
                    player.Song(MusicTimbre.Box, MusicSong.Lullaby, .5f, 0, -6);
                    break;
                case MusicEventKind.TempoRight:
                    bandmaster?.Celebrate();
                    words.Add(
                        task?.Kind switch
                        {
                            MusicTaskKind.Listen => MusicTexts.RoadSame,
                            MusicTaskKind.Steady => MusicTexts.Steady,
                            _ => MusicTexts.TempoRight(task?.Kind == MusicTaskKind.Slow),
                        }
                    );
                    break;
                case MusicEventKind.TempoWrong:
                    words.Add(MusicTexts.TempoWrong(happened.Flag));
                    break;
                case MusicEventKind.QuickRight:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.QuickRight(happened.Flag));
                    break;
                case MusicEventKind.QuickWrong:
                    words.Add(MusicTexts.QuickWrong(happened.Flag));
                    break;
                case MusicEventKind.Tapped:
                    player.Play(MusicTimbre.Knock, 0, 0, 3);
                    break;
                case MusicEventKind.RhythmRight:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.RhythmRight);
                    break;
                case MusicEventKind.RhythmWrong:
                    words.Add(MusicTexts.RhythmWrong(happened.Number, task?.Rhythm.Length ?? 0));
                    break;
                case MusicEventKind.CardRight:
                    bandmaster?.Celebrate();
                    words.Add(MusicTexts.CardRight);
                    break;
                case MusicEventKind.CardWrong:
                    player.Rhythm(MusicTimbre.Knock, task!.Cards[happened.Number]);
                    words.Add(MusicTexts.CardWrong);
                    break;
                case MusicEventKind.InstrumentRight:
                    bandmaster?.Celebrate();
                    var instrument = happened.Load.Instrument;
                    player.Solo(instrument, .3f, glade.SeatAt(instrument));
                    glade.BandPlays(2.5f);
                    words.Add(MusicTexts.InstrumentRight(instrument));
                    break;
                case MusicEventKind.InstrumentWrong:
                    player.Solo(happened.Load.Instrument);
                    words.Add(MusicTexts.InstrumentWrong(happened.Load.Instrument));
                    break;
                case MusicEventKind.MusicianRight:
                    bandmaster?.Celebrate();
                    player.Solo((Instrument)happened.Number, 0, glade.SeatAt((Instrument)happened.Number));
                    words.Add(MusicTexts.MusicianRight(task?.Kind == MusicTaskKind.Lowest));
                    break;
                case MusicEventKind.MusicianWrong:
                    player.Solo((Instrument)happened.Number, 0, glade.SeatAt((Instrument)happened.Number));
                    words.Add(MusicTexts.MusicianWrong((Instrument)happened.Number));
                    break;
                case MusicEventKind.NoteRight:
                    if (task?.Kind == MusicTaskKind.Melody && happened.Number < task.Tones.Length)
                        words.Add(MusicTexts.NoteRight);
                    break;
                case MusicEventKind.NoteWrong:
                    words.Add(MusicTexts.NoteWrong(happened.Number > happened.Wanted));
                    sound = true;
                    break;
                case MusicEventKind.ScaleStep:
                    glade.LightBar(happened.Number, 1);
                    break;
                case MusicEventKind.TaskDone:
                    MusicTaskDone(lesson, task, happened.FirstTry, stamped, words);
                    break;
                case MusicEventKind.Finished:
                    FinishMusicLesson(lesson, words);
                    return;
                case MusicEventKind.Abandoned:
                    EndMusicLesson(MusicTexts.Abandoned);
                    return;
            }
        words.RemoveAll(word => word == "");
        if (words.Count > 0)
            Speak(string.Join(" ", words), bandmaster);
        if (sound && lesson.Task is { } now)
            PlayMusicTask(lesson, now, SpeechLength(words));
    }

    /// <summary>About how long the voice says <paramref name="words"/> (s), so that a tune waits for them.</summary>
    private static float SpeechLength(List<string> words) =>
        Godot.Mathf.Min(9, words.Sum(word => word.Length) * .062f + (words.Count > 0 ? .4f : 0));

    /// <summary>The sound of a task: its tone, tune, drum, voice, rhythm, band or instrument, after a pause.</summary>
    private void PlayMusicTask(MusicLesson lesson, MusicTask task, float delay)
    {
        if (world.MusicGlade is not { } glade)
            return;
        var player = glade.Player;
        player.Stop(0);
        switch (task.Kind)
        {
            case MusicTaskKind.HighOrLow:
            case MusicTaskKind.SameTone:
                player.Play(MusicTimbre.Bar, task.Tone, delay);
                player.Play(MusicTimbre.Bar, task.Tone, delay + .9f);
                break;
            case MusicTaskKind.Animal:
                bool high = MusicPlans.IsHigh(task.Animal);
                MusicCue(
                    lesson.Cargo == null ? delay : .3f,
                    () => SpeakSound(MusicTexts.Voice(task.Animal), high ? 1.9f : .5f, high ? 1.3f : .8f, 1, false)
                );
                break;
            case MusicTaskKind.Way:
                player.Tune(MusicTimbre.Whistle, task.Tones, delay, .55f);
                break;
            case MusicTaskKind.LoudOrQuiet:
                player.Rhythm(MusicTimbre.Drum, new[] { 2, 2, 2, 2 }, delay, task.Loud ? 6 : -18);
                break;
            case MusicTaskKind.MusicBox:
                musicBoxUntil = musicClock + delay;
                break;
            case MusicTaskKind.Steady:
                musicClapAt = musicClock + delay;
                break;
            case MusicTaskKind.FastOrSlow:
                player.Band(
                    task.Song ?? MusicSong.Polka,
                    task.Quick ? MusicSongs.FastQuarter : MusicSongs.SlowQuarter,
                    _ => true,
                    delay,
                    0
                );
                glade.BandPlays(8);
                break;
            case MusicTaskKind.Echo:
            case MusicTaskKind.Card:
                player.Rhythm(MusicTimbre.Knock, task.Rhythm, delay, 3);
                foreach (float at in MusicTheory.Times(task.Rhythm))
                    MusicCue(delay + at, glade.Peck);
                break;
            case MusicTaskKind.Fetch:
                player.Solo(task.Instrument, delay);
                break;
            case MusicTaskKind.Lowest:
            case MusicTaskKind.Highest:
                player.Band(MusicSong.Kubo, MusicSongs.MiddleQuarter, _ => true, delay, 0);
                glade.BandPlays(10);
                break;
            case MusicTaskKind.Melody:
                player.Tune(MusicTimbre.Whistle, task.Tones, delay, .6f);
                // The first time the bars blink in turn, the way to drive.
                if (task.Gold)
                    for (int i = 0; i < task.Tones.Length; i++)
                    {
                        int bar = task.Tones[i];
                        MusicCue(delay + task.Tones.Length * .6f + .5f + i * .9f, () => glade.BlinkBar(bar));
                    }
                break;
        }
        lesson.SoundDelayed(delay);
    }

    /// <summary>What the blackbird asks for a task.</summary>
    private static string MusicAsk(MusicLesson lesson, MusicTask task) =>
        task.Kind switch
        {
            MusicTaskKind.FindLow => MusicTexts.AskLow,
            MusicTaskKind.FindHigh => MusicTexts.AskHigh,
            MusicTaskKind.HighOrLow => task.Gold ? MusicTexts.HighRule + " " + MusicTexts.AskHighOrLow : "",
            MusicTaskKind.Animal => MusicTexts.AskAnimal(task.Animal, task.Gold),
            MusicTaskKind.Way => task.Gold ? MusicTexts.WayRule + " " + MusicTexts.AskWay(true) : "",
            MusicTaskKind.SameTone => task.Gold ? MusicTexts.AskSameTone : "",
            MusicTaskKind.LoudOrQuiet => task.Gold ? MusicTexts.LoudRule + " " + MusicTexts.AskLoudOrQuiet : "",
            MusicTaskKind.MusicBox => task.Gold ? MusicTexts.AskBox : MusicTexts.NoBox,
            MusicTaskKind.Listen => MusicTexts.AskListen,
            MusicTaskKind.Slow => MusicTexts.AskSlow,
            MusicTaskKind.Fast => MusicTexts.AskFast,
            MusicTaskKind.Steady => MusicTexts.AskSteady,
            MusicTaskKind.FastOrSlow => task.Gold ? MusicTexts.TempoRule + " " + MusicTexts.AskFastOrSlow : "",
            MusicTaskKind.Echo => MusicTexts.AskEcho(task.Gold || lesson.Kind == MusicLessonKind.Concert),
            MusicTaskKind.Card => task.Gold ? MusicTexts.RhythmRule + " " + MusicTexts.AskCard : MusicTexts.AskCard,
            MusicTaskKind.Fetch => MusicTexts.AskFetch(task.Gold || lesson.Kind == MusicLessonKind.Concert),
            MusicTaskKind.Lowest => task.Gold ? MusicTexts.BandRule + " " + MusicTexts.AskLowest : MusicTexts.AskLowest,
            MusicTaskKind.Highest => MusicTexts.AskHighest,
            MusicTaskKind.Melody => MusicTexts.AskMelody(task.Tones.Length, task.Song, task.Gold),
            _ => MusicTexts.AskScale,
        };

    private static string MusicLoaded(MusicLoad load) =>
        load.Kind switch
        {
            MusicCargo.Animal => MusicTexts.Loaded(MusicTexts.Animal(load.Animal)),
            MusicCargo.MusicBox => MusicTexts.BoxFound,
            MusicCargo.Instrument => MusicTexts.Loaded(MusicTexts.InstrumentName(load.Instrument)),
            _ => "",
        };

    /// <summary>A task is done: its coins (only at the first try), and the band when a tune or the box was the task.</summary>
    private void MusicTaskDone(MusicLesson lesson, MusicTask? done, bool firstTry, bool stamped, List<string> words)
    {
        int coins =
            !firstTry ? 0
            : stamped ? MusicPlans.ReplayCoins
            : MusicPlans.TaskCoins;
        if (coins > 0)
            AddCoins(coins);
        var glade = world.MusicGlade!;
        if (done?.Kind == MusicTaskKind.Melody)
        {
            words.Add(MusicTexts.TuneRight);
            if (done.Song is { } song)
            {
                glade.Player.Band(song, MusicSongs.MiddleQuarter, lesson.Holds, 1.5f, 0);
                glade.BandPlays(8);
            }
            else
                glade.Player.Tune(MusicTimbre.Flute, done.Tones, 1.2f);
        }
        if (done?.Kind == MusicTaskKind.Scale)
            words.Add(MusicTexts.ScaleRight);
        // The last music box home: the band plays the lullaby quietly and the chicks fall asleep.
        if (done?.Kind == MusicTaskKind.MusicBox && lesson.Task?.Kind != MusicTaskKind.MusicBox)
        {
            glade.Player.Band(MusicSong.Lullaby, MusicSongs.SlowQuarter, _ => true, 2.5f, 0);
            glade.BandPlays(12);
            glade.Sleep(true);
            words.Add(MusicTexts.Asleep);
        }
        words.RemoveAll(word => word == "");
        FlashMusic(MusicTexts.Coins(words.Count > 0 ? words[^1] : MusicTexts.Steps, coins));
        // The next task is asked by its own event.
    }

    /// <summary>
    /// The lesson's tasks are done: its note (the great concert only with at most two mistakes), the coins, the flag of a
    /// full card and the chick, who comes with the eighth note. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishMusicLesson(MusicLesson lesson, List<string> words)
    {
        var glade = world.MusicGlade!;
        int index = (int)lesson.Kind;
        EndMusicLesson(null);
        if (!lesson.Earned)
        {
            FlashMusic(MusicTexts.ConcertAgain);
            words.Clear();
            words.Add(MusicTexts.ConcertAgain);
            Speak(string.Join(" ", words), world.Bandmaster);
            return;
        }
        var (first, paid) = musicCard.Stamp(index);
        int coins = paid ? MusicPlans.CoinsOfStamp(lesson.Kind) : 0;
        bool card = first && MusicCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshMusicWorld();
        string message =
            card ? MusicTexts.Card(coins)
            : first ? MusicTexts.Stamp(index, coins)
            : MusicTexts.Repeated;
        CelebrateAt(glade.Site.Middle + Godot.Vector3.Up * 9, WithPets(message, EarnPets()));
        // The band plays for the note: the whole song of joy after the concert, a short tune after a lesson.
        if (lesson.Kind == MusicLessonKind.Concert)
        {
            glade.Player.Band(MusicSong.Joy, MusicSongs.MiddleQuarter, _ => true, 2, 0);
            glade.BandPlays(10);
        }
        else
            glade.Player.Tune(MusicTimbre.Trumpet, new[] { 0, 2, 4, 7 }, .5f, .25f);
        words.RemoveAll(word => word == "");
        words.Add(
            card ? MusicTexts.CardSpoken
            : first ? MusicTexts.StampSpoken(index)
            : MusicTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Bandmaster);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The lesson ends: done, or with a note. What the trailer carried goes and the pads stop glowing.</summary>
    private void EndMusicLesson(string? note)
    {
        bool trailerUsed = MusicUseTrailer;
        musicLesson = null;
        musicCargoKey = "";
        musicCues.Clear();
        musicBoxUntil = 0;
        if (world.MusicGlade is { } glade)
        {
            glade.Player.Stop(2);
            glade.ShowCards(null);
        }
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        if (State == GameState.MusicStatus)
            ShowMusic();
        RefreshMusicWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashMusic(note);
        Speak(note, world.Bandmaster);
    }

    /// <summary>
    /// The talk key in a lesson of the glade: a tap of the rhythm on the stump, or the tone of the bar the car stands on
    /// played again for a tune whose tone comes twice. Returns whether the key was the lesson's.
    /// </summary>
    private bool TapMusic()
    {
        if (musicLesson is not { WantsTaps: true } lesson)
            return false;
        var events = lesson.Tap();
        if (events.Count > 0)
            HandleMusicEvents(lesson, events.ToArray(), new List<string>());
        return true;
    }
}
