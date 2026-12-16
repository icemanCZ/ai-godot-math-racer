using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Tasks;

namespace MathRacer.Buildings;

/// <summary>
/// Plays the sounds of the music glade: single tones and whole tunes, rhythms and songs, each note at its time. Most
/// sounds are heard as if beside the car; a sound with a place (the music box in its bush) is heard from there, so the
/// child finds it by ear. Notes due later are kept in order and started by <see cref="_Process"/>, so a new tune can
/// stop the old one (<see cref="Stop"/>).
/// </summary>
internal sealed partial class MusicPlayer : Node3D
{
    private readonly record struct Note(double At, MusicTimbre Timbre, float Pitch, float Db, Vector3? Where, int Tag);

    private readonly MusicSounds sounds = new();
    private readonly List<Note> due = new();
    private readonly List<AudioStreamPlayer> near = new();
    private readonly List<AudioStreamPlayer3D> far = new();
    private double clock;
    private int nextNear,
        nextFar;

    /// <summary>The notes played so far, for the checks.</summary>
    internal int Played { get; private set; }

    /// <summary>Whether notes are still waiting to sound.</summary>
    internal bool Busy => due.Count > 0;

    public override void _Ready()
    {
        for (int i = 0; i < 10; i++)
        {
            var player = new AudioStreamPlayer { Name = $"Near{i}", VolumeDb = -3 };
            AddChild(player);
            near.Add(player);
        }
        for (int i = 0; i < 6; i++)
        {
            var player = new AudioStreamPlayer3D
            {
                Name = $"Far{i}",
                MaxDistance = 70,
                UnitSize = 7,
                VolumeDb = 2,
            };
            AddChild(player);
            far.Add(player);
        }
    }

    public override void _Process(double delta)
    {
        clock += delta;
        while (due.Count > 0 && due[0].At <= clock)
        {
            var note = due[0];
            due.RemoveAt(0);
            Sound(note);
        }
    }

    private void Sound(Note note)
    {
        Played++;
        if (note.Where is { } where)
        {
            var player = far[nextFar++ % far.Count];
            player.GlobalPosition = where;
            player.Stream = sounds.Sample(note.Timbre);
            player.PitchScale = note.Pitch;
            player.VolumeDb = 2 + note.Db;
            player.Play();
            return;
        }
        var nearPlayer = near[nextNear++ % near.Count];
        nearPlayer.Stream = sounds.Sample(note.Timbre);
        nearPlayer.PitchScale = note.Pitch;
        nearPlayer.VolumeDb = -3 + note.Db;
        nearPlayer.Play();
    }

    /// <summary>Puts a note among those due, in the order of their times.</summary>
    private void Add(Note note)
    {
        int i = due.Count;
        while (i > 0 && due[i - 1].At > note.At)
            i--;
        due.Insert(i, note);
    }

    /// <summary>Stops every note still to come (of one <paramref name="tag"/>, or all).</summary>
    internal void Stop(int? tag = null) => due.RemoveAll(note => tag == null || note.Tag == tag);

    /// <summary>One tone of the stairs in a timbre, after <paramref name="delay"/> seconds.</summary>
    internal void Play(
        MusicTimbre timbre,
        int tone = 0,
        float delay = 0,
        float db = 0,
        Vector3? where = null,
        int tag = 0
    ) => Add(new(clock + delay, timbre, MusicSounds.Pitch(timbre, tone), db, where, tag));

    /// <summary>Tones one after another, <see cref="MusicTheory.ToneStep"/> apart. Returns how long they last.</summary>
    internal float Tune(
        MusicTimbre timbre,
        IReadOnlyList<int> tones,
        float delay = 0,
        float step = MusicTheory.ToneStep
    )
    {
        for (int i = 0; i < tones.Count; i++)
            Play(timbre, tones[i], delay + i * step);
        return delay + tones.Count * step;
    }

    /// <summary>A rhythm of eighths in a timbre. Returns how long it lasts.</summary>
    internal float Rhythm(MusicTimbre timbre, int[] rhythm, float delay = 0, float db = 0, Vector3? where = null)
    {
        var times = MusicTheory.Times(rhythm);
        foreach (float at in times)
            Play(timbre, 0, delay + at, db, where);
        return delay + MusicTheory.Length(rhythm);
    }

    /// <summary>A song with a quarter of <paramref name="quarter"/> seconds. Returns how long it lasts.</summary>
    internal float Song(
        MusicTimbre timbre,
        MusicSong song,
        float quarter,
        float delay = 0,
        float db = 0,
        Vector3? where = null,
        int tag = 0
    )
    {
        float at = delay;
        foreach (var note in MusicSongs.Notes(song))
        {
            Play(timbre, note.Tone, at, db, where, tag);
            at += note.Eighths * quarter / 2;
        }
        return at;
    }

    /// <summary>What an instrument of the band plays alone: its own short tune. Returns how long it lasts.</summary>
    internal float Solo(Instrument instrument, float delay = 0, Vector3? where = null) =>
        instrument switch
        {
            Instrument.Drum => Rhythm(MusicTimbre.Drum, new[] { 2, 2, 1, 1, 2 }, delay, 2, where),
            Instrument.Triangle => Motif(MusicTimbre.Triangle, new[] { 7, 7, 7 }, delay, .45f, where),
            Instrument.Flute => Motif(MusicTimbre.Flute, new[] { 2, 4, 5, 4 }, delay, .32f, where),
            Instrument.Trumpet => Motif(MusicTimbre.Trumpet, new[] { 0, 2, 4, 7 }, delay, .3f, where),
            _ => Motif(MusicTimbre.Bass, new[] { 0, 4, 0, 4 }, delay, .4f, where),
        };

    private float Motif(MusicTimbre timbre, int[] tones, float delay, float step, Vector3? where)
    {
        for (int i = 0; i < tones.Length; i++)
            Play(timbre, tones[i], delay + i * step, 0, where);
        return delay + tones.Length * step;
    }

    /// <summary>The timbre each instrument of the band plays a song in.</summary>
    internal static MusicTimbre TimbreOf(Instrument instrument) =>
        instrument switch
        {
            Instrument.Drum => MusicTimbre.Drum,
            Instrument.Triangle => MusicTimbre.Triangle,
            Instrument.Flute => MusicTimbre.Flute,
            Instrument.Trumpet => MusicTimbre.Trumpet,
            _ => MusicTimbre.Bass,
        };

    /// <summary>
    /// The whole band plays a song: the tune on the flute and the trumpet, the bass on the first note of each bar, the
    /// drum on each quarter and the triangle at the start of each bar; only the musicians who hold their instruments.
    /// Returns how long it lasts.
    /// </summary>
    internal float Band(MusicSong song, float quarter, Func<Instrument, bool> holds, float delay = 0, int tag = 1)
    {
        float at = delay,
            beat = 0;
        foreach (var note in MusicSongs.Notes(song))
        {
            if (holds(Instrument.Flute))
                Play(MusicTimbre.Flute, note.Tone, at, -2, null, tag);
            if (holds(Instrument.Trumpet))
                Play(MusicTimbre.Trumpet, note.Tone, at, -6, null, tag);
            at += note.Eighths * quarter / 2;
        }
        for (float t = delay; t < at - .01f; t += quarter, beat++)
        {
            if (holds(Instrument.Drum))
                Play(MusicTimbre.Drum, 0, t, beat % 2 == 0 ? 0 : -6, null, tag);
            if (beat % 4 == 0 && holds(Instrument.Bass))
                Play(MusicTimbre.Bass, beat % 8 == 0 ? 0 : 4, t, 0, null, tag);
            if (beat % 4 == 0 && holds(Instrument.Triangle))
                Play(MusicTimbre.Triangle, 7, t, -8, null, tag);
        }
        return at;
    }
}
