using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the music glade (<c>docs/MUSIC_PLAN.md</c>), staged through a save like a loaded game: "music"
/// the glade from high over the road with an empty card, "music-full" the same with a full card (the flag and the band
/// with all its instruments), "music-close" BedĹ™ich by his music stand, "music-panel" his card with three notes and
/// "music-panel-full" a full card with the songs of the road, and lessons under way: "music-stairs" the car on the tone
/// stairs with the deepest bar glowing, "music-road" a lap of the singing road with the tempo in the corner panel,
/// "music-rhythm" the stump, the woodpecker and the three cards of rhythm, "music-shed" an instrument on the trailer by
/// the shed, "music-box" the music box on the trailer by the nest, and "music-tune" a tune played back on the stairs.
/// </summary>
internal static class MusicCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.MusicGlade is not { } glade || world.Bandmaster is not { } bandmaster)
            return;
        var site = glade.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "music" => 0,
            "music-panel" => 3,
            "music-full" or "music-close" or "music-panel-full" => MusicPlans.Lessons,
            _ => MusicPlans.Lessons - 1,
        };
        data.Music.Stamps = Enumerable.Range(0, MusicPlans.Lessons).Select(i => i < stamps).ToArray();
        data.Music.Earned = data.Music.Stamps.ToArray();
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(glade.WorldAt(p, .15f), site.Heading(direction));
        void Go(Vector2 to, int stand = 12)
        {
            var from = site.ToLocal(car.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + .5f);
                Pose(from + direction * t, direction);
                game._Process(.1);
            }
            Frames(stand);
        }
        void Visit(Vector2 pad, int stand = 12)
        {
            Pose(pad - MusicPlans.StartDirection * 7, MusicPlans.StartDirection);
            Frames(1);
            Go(pad, stand);
        }
        void Near()
        {
            Pose(MusicPlans.BandmasterSpot + new Vector2(2.5f, 0), MusicPlans.StartDirection);
            Frames(1);
        }
        MusicLesson? Begin(MusicLessonKind lesson)
        {
            Near();
            game.OpenBandmaster(bandmaster);
            game.BeginMusicLesson((int)lesson);
            Frames(2);
            return game.MusicLessonNow;
        }
        Pose(MusicPlans.Start, MusicPlans.StartDirection);
        switch (view)
        {
            case "music-panel" or "music-panel-full":
                Near();
                game.OpenBandmaster(bandmaster);
                return;
            case "music-stairs" when Begin(MusicLessonKind.High) is { }:
                Go(MusicPlans.OnBar(2).Point, 6);
                break;
            case "music-road" when Begin(MusicLessonKind.Tempo) is { }:
                for (float s = 8; s < 40; s += .6f)
                {
                    Pose(MusicPlans.RoadAt(s), MusicPlans.RoadWay(s));
                    game._Process(.1);
                }
                return;
            case "music-rhythm" when Begin(MusicLessonKind.Rhythm) is { } lesson:
                while (lesson.Task is { Kind: MusicTaskKind.Echo } echo && game.MusicLessonNow == lesson)
                {
                    for (int i = 0; i < 60 && !lesson.Listening; i++)
                        game._Process(.1);
                    foreach (int beat in echo.Rhythm)
                    {
                        game.Interact();
                        game._Process(beat * MusicTheory.Eighth);
                    }
                    Frames(12);
                }
                Frames(10);
                break;
            case "music-shed" when Begin(MusicLessonKind.Band) is { } lesson:
                if (lesson.Task is { } fetch)
                    Visit(MusicPlans.ShedPad((int)fetch.Instrument));
                break;
            case "music-box" when Begin(MusicLessonKind.Loud) is { } lesson:
                for (int i = 0; i < 6 && lesson.Task is { Kind: MusicTaskKind.LoudOrQuiet } loud; i++)
                    Visit(loud.Loud ? MusicPlans.DrumPad : MusicPlans.NestPad);
                if (lesson.Task is { Kind: MusicTaskKind.MusicBox } box)
                    Visit(MusicPlans.PadOf(new MusicSpot(MusicSpotKind.Bush, box.Bush)));
                Go(MusicPlans.NestPad + new Vector2(-4, -6), 4);
                break;
            case "music-tune" when Begin(MusicLessonKind.Echo) is { } lesson:
                if (lesson.Task is { Kind: MusicTaskKind.Melody } tune)
                    Go(MusicPlans.OnBar(tune.Tones[0]).Point, 12);
                break;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the music glade, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("music") || world.MusicGlade is not { } glade)
            return false;
        switch (view)
        {
            case "music-panel" or "music-panel-full" or "music-road":
                // The panels, and the lap seen from behind the car as the child sees it.
                return true;
            case "music-close" when world.Bandmaster is { } bandmaster:
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(MusicPlans.BandmasterSpot + new Vector2(4, 6), 2.6f);
                camera.LookAt(bandmaster.GlobalPosition + Vector3.Up * 1.2f);
                return true;
            case "music-stairs" or "music-tune":
                // From beside the stairs, the bars climbing from the bear up to the bird.
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(new Vector2(-9.5f, 18), 13);
                camera.LookAt(glade.WorldAt(new Vector2(0, 38), 1.5f));
                return true;
            case "music-rhythm":
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(new Vector2(-8, 66), 8);
                camera.LookAt(glade.WorldAt(MusicPlans.CardPad(1), 1));
                return true;
            case "music-shed":
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(new Vector2(-5, 18), 8);
                camera.LookAt(glade.WorldAt(MusicPlans.ShedPad(2), 1));
                return true;
            case "music-box":
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(MusicPlans.NestPad + new Vector2(-8, -8), 6);
                camera.LookAt(glade.WorldAt(MusicPlans.NestPad, 1));
                return true;
            case "music-full":
                // Over the stage, the band with all its instruments and the flag.
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(new Vector2(-2, 22), 12);
                camera.LookAt(glade.WorldAt(MusicPlans.StagePad(2) + new Vector2(5, 0), 1.5f));
                return true;
            default:
                // From high over the road before the gate: the stairs in the middle, the stage and the shed beside them.
                camera.SetProcess(false);
                camera.GlobalPosition = glade.WorldAt(new Vector2(0, -24), 46);
                camera.LookAt(glade.WorldAt(new Vector2(0, 40)));
                return true;
        }
    }
}
