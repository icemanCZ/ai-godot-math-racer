using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The rules of the music glade (<c>docs/MUSIC_PLAN.md</c>) without a scene, run by <see cref="UnitChecks"/>: the pads,
/// the bars of the stairs and the singing road do not overlap and each is found where it is; the songs keep to the eight
/// bars; the judge of a rhythm takes a rhythm tapped slower or faster and refuses one tapped short or evenly; the tasks
/// of every lesson on many seeds; every lesson driven through by a car that stops on pads and bars, laps the road at the
/// speed wanted and taps the stump; the mistakes of the great concert; and the saves the rule of the glade refuses.
/// </summary>
internal static class MusicUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Plan(check);
        Songs(check);
        Rhythms(check);
        TasksAreSound(check);
        foreach (var kind in Enum.GetValues<MusicLessonKind>())
            for (int seed = 1; seed <= 6; seed++)
                LessonDone(check, kind, seed);
        Mistakes(check);
        SavesRefused(check);
    }

    private static void Plan(Action<bool, string> check)
    {
        var spots = MusicPlans.AllSpots();
        bool found = spots.All(spot => MusicPlans.SpotAt(MusicPlans.PadOf(spot)) == spot);
        check(found, "MusicPlans: a car on each pad stands on that pad");
        bool apart = true;
        for (int i = 0; i < spots.Length; i++)
        for (int j = i + 1; j < spots.Length; j++)
            apart &= MusicPlans.PadOf(spots[i]).DistanceTo(MusicPlans.PadOf(spots[j])) > 2 * MusicPlans.PadRadius;
        check(apart, "MusicPlans: no two pads overlap");
        check(
            spots.All(spot => MusicPlans.InYard(MusicPlans.PadOf(spot)))
                && spots.All(spot => MusicPlans.BarAt(MusicPlans.PadOf(spot)) == null),
            "MusicPlans: every pad is inside the fence and off the stairs"
        );
        check(
            spots
                .Where(spot => spot.Kind != MusicSpotKind.Bush)
                .All(spot => !MusicPlans.OnRoad(MusicPlans.PadOf(spot))),
            "MusicPlans: no pad is on the singing road"
        );
        check(
            Enumerable.Range(0, MusicPlans.Bars).All(bar => MusicPlans.BarAt(MusicPlans.OnBar(bar).Point) == bar),
            "MusicPlans: the middle of each bar is that bar, from the deepest by the gate to the highest"
        );
        check(
            MusicPlans.BarAt(MusicPlans.LowPad) == null
                && MusicPlans.BarAt(MusicPlans.HighPad) == null
                && MusicPlans.LowPad.Y < MusicPlans.OnBar(0).Point.Y
                && MusicPlans.HighPad.Y > MusicPlans.OnBar(MusicPlans.Bars - 1).Point.Y,
            "MusicPlans: the bear's platform is below the stairs and the bird's above"
        );
        bool rises = true;
        for (float y = MusicPlans.FootStart; y + .5f <= MusicPlans.TopEnd; y += .5f)
            rises &= MusicPlans.StairsRise(new(0, y + .5f)) >= MusicPlans.StairsRise(new(0, y));
        check(rises, "MusicPlans: the stairs climb all the way from the foot to the top");
        bool round = true;
        for (float s = 0; s < MusicPlans.RoadLength; s += .5f)
        {
            var p = MusicPlans.RoadAt(s);
            round &= MusicPlans.OnRoad(p) && MusicPlans.InYard(p) && MusicPlans.StairsRise(p) == null;
            round &= Mathf.Abs(MusicPlans.NearestOnRoad(p).S - s) < .3f || s < .3f || s > MusicPlans.RoadLength - .3f;
        }
        check(round, "MusicPlans: the singing road goes round inside the fence, clear of the stairs");
        check(
            MusicPlans.RoadAt(0).DistanceTo(MusicPlans.RoadAt(MusicPlans.RoadLength)) < .01f,
            "MusicPlans: the singing road is a closed lap"
        );
        check(
            MusicPlans.BandOf(MusicPlans.SlowBelow - .5f) == TempoBand.Slow
                && MusicPlans.BandOf(MusicPlans.MiddleSpeed) == TempoBand.Middle
                && MusicPlans.BandOf(MusicPlans.FastAbove + .5f) == TempoBand.Fast,
            "MusicPlans: the tortoise, the heart and the hare are three speeds apart"
        );
        check(
            MusicPlans.IsHigh(SingingAnimal.Mouse)
                && MusicPlans.IsHigh(SingingAnimal.Chick)
                && MusicPlans.IsHigh(SingingAnimal.Bird)
                && !MusicPlans.IsHigh(SingingAnimal.Cow)
                && !MusicPlans.IsHigh(SingingAnimal.Bear)
                && !MusicPlans.IsHigh(SingingAnimal.Frog),
            "MusicPlans: the mouse, the chick and the bird sing high, the cow, the bear and the frog low"
        );
    }

    private static void Songs(Action<bool, string> check)
    {
        foreach (var song in MusicPlans.Songs)
        {
            var notes = MusicSongs.Notes(song);
            check(
                notes.Length >= 8 && notes.All(note => note.Tone is >= 0 and < MusicPlans.Bars && note.Eighths > 0),
                $"MusicSongs: {song} keeps to the eight bars of the stairs"
            );
            var grooves = MusicPlans.Grooves(song);
            bool inOrder =
                grooves.Length > 0 && grooves.Select(g => g.S).Zip(grooves.Skip(1)).All(p => p.First < p.Second.S);
            check(
                inOrder && grooves.All(g => g.Note >= 0 && g.Note < notes.Length && g.S < MusicPlans.RoadLength),
                $"MusicPlans: the grooves of {song} follow one another round the road"
            );
        }
        check(
            MusicSongs.Echoed.All(song => MusicSongs.Beginning(song).Length == MusicSongs.EchoLength),
            "MusicSongs: each song echoed has a beginning of four tones"
        );
        check(
            MusicSongs.Frequency(0, 0) < MusicSongs.Frequency(MusicPlans.Bars - 1, 0)
                && Mathf.Abs(MusicSongs.Frequency(MusicPlans.Bars - 1, 0) / MusicSongs.Frequency(0, 0) - 2) < .01f,
            "MusicSongs: the stairs span one octave from c to c"
        );
    }

    private static void Rhythms(Action<bool, string> check)
    {
        var all = MusicTheory.Even.Concat(MusicTheory.WithTiTi).Concat(MusicTheory.Long).Concat(MusicTheory.Cards);
        foreach (var rhythm in all)
        {
            var exact = MusicTheory.Times(rhythm);
            string name = MusicTheory.Sound(rhythm);
            check(MusicTheory.Matches(rhythm, exact), $"MusicTheory: {name} tapped in time is right");
            check(
                MusicTheory.Matches(rhythm, exact.Select(t => 10 + t * 1.6f).ToList())
                    && MusicTheory.Matches(rhythm, exact.Select(t => t * .7f).ToList()),
                $"MusicTheory: {name} tapped slower or faster is right"
            );
            check(!MusicTheory.Matches(rhythm, exact.Skip(1).ToList()), $"MusicTheory: {name} tapped short is wrong");
            if (rhythm.Distinct().Count() > 1)
                check(
                    !MusicTheory.Matches(rhythm, Enumerable.Range(0, rhythm.Length).Select(i => i * .45f).ToList()),
                    $"MusicTheory: {name} tapped evenly is wrong"
                );
        }
        check(
            MusicTheory.Cards.Select(MusicTheory.Sound).Distinct().Count() == MusicTheory.Cards.Length,
            "MusicTheory: the cards of rhythm sound different"
        );
        var random = new Random(5);
        check(
            Enum.GetValues<ToneWay>()
                .All(way =>
                    Enumerable.Range(0, 20).All(_ => MusicTheory.WayOf(MusicTheory.TonesGoing(way, random)) == way)
                ),
            "MusicTheory: the tones drawn for a way go that way"
        );
    }

    private static void TasksAreSound(Action<bool, string> check)
    {
        foreach (var kind in Enum.GetValues<MusicLessonKind>())
        {
            bool sound = true;
            for (int seed = 1; seed <= 40; seed++)
            {
                var tasks = MusicRules.Tasks(kind, seed);
                sound &= tasks.Length >= 4;
                foreach (var task in tasks)
                {
                    sound &= task.Tone is >= 0 and < MusicPlans.Bars;
                    sound &= task.Tones.All(tone => tone is >= 0 and < MusicPlans.Bars);
                    sound &= task.Bush >= 0 && task.Bush < MusicPlans.Bushes;
                    if (task.Kind == MusicTaskKind.Card)
                        sound &=
                            task.Cards.Length == MusicPlans.CardCount
                            && task.Card is >= 0 and < MusicPlans.CardCount
                            && task.Cards[task.Card].SequenceEqual(task.Rhythm);
                    if (task.Kind == MusicTaskKind.Echo)
                        sound &= task.Rhythm.Length >= 3;
                    if (task.Kind == MusicTaskKind.Way)
                        sound &= task.Tones.Length == 3 && MusicTheory.WayOf(task.Tones) == task.Way;
                    if (task.Kind == MusicTaskKind.HighOrLow)
                        sound &= MusicPlans.HighTone(task.Tone) != null;
                    if (task.Kind == MusicTaskKind.Melody && task.Song is { } song)
                        sound &= task.Tones.SequenceEqual(MusicSongs.Beginning(song));
                }
                if (kind == MusicLessonKind.Band)
                {
                    var fetched = tasks.Where(t => t.Kind == MusicTaskKind.Fetch).Select(t => t.Instrument).ToArray();
                    sound &=
                        fetched.Length == MusicPlans.Instruments.Length && fetched.Distinct().Count() == fetched.Length;
                }
                sound &= tasks.Select(Describe).SequenceEqual(MusicRules.Tasks(kind, seed).Select(Describe));
            }
            check(sound, $"MusicRules: the tasks of {kind} hold on forty seeds and repeat with their seed");
        }
    }

    /// <summary>A task as text, to compare tasks drawn twice and to name one that went wrong.</summary>
    private static string Describe(MusicTask t) =>
        $"{t.Kind} tone {t.Tone} tones {string.Join(",", t.Tones)} song {t.Song} {t.Animal} {t.Way} loud {t.Loud} "
        + $"bush {t.Bush} rhythm {string.Join(",", t.Rhythm)} card {t.Card} {t.Instrument} quick {t.Quick} gold {t.Gold}";

    /// <summary>A car in the glade's frame that drives a lesson as the game would: put back when the lesson says so.</summary>
    private sealed class Car
    {
        private const float Step = .25f;
        private readonly MusicLesson lesson;
        internal Vector2 At;

        internal Car(MusicLesson lesson)
        {
            this.lesson = lesson;
            At = MusicPlans.Start;
            lesson.Teleported(At);
            Apply(lesson.Begin());
        }

        private void Apply(IReadOnlyList<MusicEvent> events)
        {
            if (!events.Any(e => e.Kind == MusicEventKind.Reset))
                return;
            At = lesson.Pose.Point;
            lesson.Teleported(At);
        }

        internal void Tick(float dt) => Apply(lesson.Tick(At, dt));

        /// <summary>The talk key: the lesson may put the car back, as the game would.</summary>
        internal void Key() => Apply(lesson.Tap());

        internal void Stand(float seconds)
        {
            for (float t = 0; t < seconds && !lesson.Over; t += Step)
                Tick(Step);
        }

        internal void Go(Vector2 to, float speed = 5)
        {
            var task = lesson.Task;
            while (At.DistanceTo(to) > .01f && lesson.Task == task && !lesson.Over)
            {
                At = At.MoveToward(to, speed * Step);
                var before = At;
                Tick(Step);
                if (At != before)
                    return;
            }
        }

        internal void StopAt(Vector2 point)
        {
            At = point - MusicPlans.StartDirection * 7;
            lesson.Teleported(At);
            Go(point);
            Stand(1.5f);
        }

        internal void StopOnBar(int bar)
        {
            if (Mathf.Abs(At.X) > 1 || At.Y > MusicPlans.BarsEnd)
            {
                At = MusicPlans.LowPad;
                lesson.Teleported(At);
            }
            Go(MusicPlans.OnBar(bar).Point);
            Stand(1.5f);
        }

        internal void Lap(float speed)
        {
            var task = lesson.Task;
            float s = MusicPlans.NearestOnRoad(At).S;
            for (int i = 0; i < 400 && lesson.Task == task && !lesson.Over; i++)
            {
                s += speed * Step;
                At = MusicPlans.RoadAt(s);
                Tick(Step);
            }
        }

        internal void Tap(int[] rhythm)
        {
            Stand(MusicTheory.Length(rhythm) + 1.5f);
            foreach (int beat in rhythm)
            {
                Key();
                Tick(beat * MusicTheory.Eighth);
            }
            Stand(1);
        }
    }

    private static void Solve(MusicLesson lesson, Car car, MusicTask task)
    {
        switch (task.Kind)
        {
            case MusicTaskKind.FindLow:
                car.StopOnBar(0);
                break;
            case MusicTaskKind.FindHigh:
                car.StopOnBar(MusicPlans.Bars - 1);
                break;
            case MusicTaskKind.HighOrLow:
                car.StopAt(MusicPlans.HighTone(task.Tone) == true ? MusicPlans.HighPad : MusicPlans.LowPad);
                break;
            case MusicTaskKind.Animal:
                if (lesson.Cargo == null)
                    car.StopAt(MusicPlans.AnimalsPad);
                car.StopAt(MusicPlans.IsHigh(task.Animal) ? MusicPlans.HighPad : MusicPlans.LowPad);
                break;
            case MusicTaskKind.Way when task.Way == ToneWay.Same:
                car.Stand(MusicPlans.StayHold + MusicTheory.TuneLength(3) + 1.5f);
                break;
            case MusicTaskKind.Way:
                car.StopAt(task.Way == ToneWay.Up ? MusicPlans.HighPad : MusicPlans.LowPad);
                break;
            case MusicTaskKind.SameTone:
                car.StopOnBar(task.Tone);
                break;
            case MusicTaskKind.LoudOrQuiet:
                car.StopAt(task.Loud ? MusicPlans.DrumPad : MusicPlans.NestPad);
                break;
            case MusicTaskKind.MusicBox:
                if (!lesson.BoxFound)
                    car.StopAt(MusicPlans.PadOf(new MusicSpot(MusicSpotKind.Bush, task.Bush)));
                car.StopAt(MusicPlans.NestPad);
                break;
            case MusicTaskKind.Listen:
                car.Lap(6);
                break;
            case MusicTaskKind.Slow:
                car.Lap(3);
                break;
            case MusicTaskKind.Fast:
                car.Lap(11);
                break;
            case MusicTaskKind.Steady:
                car.Lap(MusicPlans.MiddleSpeed);
                break;
            case MusicTaskKind.FastOrSlow:
                car.StopAt(task.Quick ? MusicPlans.HarePad : MusicPlans.TortoisePad);
                break;
            case MusicTaskKind.Echo:
                if (!MusicPlans.OnPad(MusicPlans.StumpPad, car.At))
                    car.StopAt(MusicPlans.StumpPad);
                car.Tap(task.Rhythm);
                break;
            case MusicTaskKind.Card:
                car.StopAt(MusicPlans.CardPad(task.Card));
                break;
            case MusicTaskKind.Fetch:
                if (lesson.Cargo is not { Kind: MusicCargo.Instrument } held || held.Instrument != task.Instrument)
                    car.StopAt(MusicPlans.ShedPad((int)task.Instrument));
                car.StopAt(MusicPlans.StagePad((int)task.Instrument));
                break;
            case MusicTaskKind.Lowest:
                car.StopAt(MusicPlans.StagePad((int)MusicPlans.Deepest));
                break;
            case MusicTaskKind.Highest:
                car.StopAt(MusicPlans.StagePad((int)MusicPlans.Highest));
                break;
            case MusicTaskKind.Melody:
                for (int i = lesson.Progress; i < task.Tones.Length && lesson.Task == task; i++)
                    if (i > 0 && MusicPlans.BarAt(car.At) == task.Tones[i])
                    {
                        car.Key();
                        car.Stand(.25f);
                    }
                    else
                        car.StopOnBar(task.Tones[i]);
                break;
            default:
                car.At = MusicPlans.LowPad;
                lesson.Teleported(car.At);
                car.Go(MusicPlans.OnBar(MusicPlans.Bars - 1).Point);
                car.Stand(1);
                break;
        }
    }

    private static void LessonDone(Action<bool, string> check, MusicLessonKind kind, int seed)
    {
        var lesson = new MusicLesson(kind, MusicRules.Tasks(kind, seed));
        var car = new Car(lesson);
        string missed = "";
        for (int guard = 0; guard < 80 && !lesson.Over && lesson.Task is { } task; guard++)
        {
            int before = lesson.Mistakes;
            Solve(lesson, car, task);
            if (lesson.Mistakes > before && missed == "")
                missed = $", first missed {Describe(task)}";
        }
        check(
            lesson.Over && lesson.Done == lesson.Goal && lesson.Mistakes == 0 && lesson.Earned,
            $"MusicLesson: {kind} on seed {seed} is driven through without a mistake ({lesson.Done} of {lesson.Goal}{missed})"
        );
    }

    private static void Mistakes(Action<bool, string> check)
    {
        // The great concert: the wrong instrument brought to the stage three times is one mistake too many.
        var concert = new MusicLesson(MusicLessonKind.Concert, MusicRules.Tasks(MusicLessonKind.Concert, 3));
        var car = new Car(concert);
        var first = concert.Task!;
        check(first.Kind == MusicTaskKind.Fetch, "MusicRules: the great concert begins with an instrument to fetch");
        var other = MusicPlans.Instruments.First(i => i != first.Instrument && !concert.Holds(i));
        car.StopAt(MusicPlans.ShedPad((int)other));
        for (int i = 0; i <= MusicPlans.ConcertMistakes; i++)
            car.StopAt(MusicPlans.StagePad((int)first.Instrument));
        check(
            concert.Mistakes == MusicPlans.ConcertMistakes + 1
                && concert.Cargo is { Instrument: var kept }
                && kept == other,
            "MusicLesson: the wrong instrument stays on the trailer and each try is a mistake"
        );
        for (int guard = 0; guard < 80 && !concert.Over && concert.Task is { } task; guard++)
            Solve(concert, car, task);
        check(concert.Over && !concert.Earned, "MusicLesson: the great concert with three mistakes gives no note");

        // A bar in the middle is no answer to the bird or the bear, and a drive away ends the lesson.
        var high = new MusicLesson(MusicLessonKind.High, MusicRules.Tasks(MusicLessonKind.High, 1));
        var stairs = new Car(high);
        stairs.StopOnBar(MusicPlans.MiddleBar);
        check(high.Index == 0 && high.Mistakes == 0, "MusicLesson: the middle bar is not the deepest, and no mistake");
        stairs.At = new Vector2(0, -30);
        high.Teleported(stairs.At);
        stairs.Stand(2);
        check(high.Over && high.Done == 0, "MusicLesson: a car that drives away ends the lesson");
    }

    private static void SavesRefused(Action<bool, string> check)
    {
        static SaveData With(Action<MusicSave> change)
        {
            var data = new SaveData();
            change(data.Music);
            return data;
        }
        bool[] All(bool value) => Enumerable.Repeat(value, MusicPlans.Lessons).ToArray();
        check(!OutlandRules.HasInvalidMusic(new SaveData()), "OutlandRules: an empty card of music is valid");
        check(
            !OutlandRules.HasInvalidMusic(
                With(music =>
                {
                    music.Stamps = All(true);
                    music.Earned = All(true);
                    music.RoadSong = (int)MusicSong.Joy;
                })
            ),
            "OutlandRules: a full card may choose the song of the road"
        );
        check(
            OutlandRules.HasInvalidMusic(With(music => music.Stamps = new bool[7])),
            "OutlandRules: a card of seven notes is refused"
        );
        check(
            OutlandRules.HasInvalidMusic(With(music => music.RoadSong = 42)),
            "OutlandRules: a song that does not exist is refused"
        );
        check(
            OutlandRules.HasInvalidMusic(With(music => music.RoadSong = (int)MusicSong.Star)),
            "OutlandRules: another song of the road without a full card is refused"
        );
        check(
            OutlandRules.HasInvalidMusic(
                With(music =>
                {
                    music.Stamps = new[] { false, true, false, false, false, false, false, false };
                    music.Earned = new bool[MusicPlans.Lessons];
                })
            ),
            "OutlandRules: a note before the one before it is refused"
        );
        var panel = new SaveData { State = GameState.MusicStatus, Nearby = World.DormouseId };
        check(OutlandRules.HasInvalidMusic(panel), "OutlandRules: the card of music at the dormouse is refused");
    }
}
