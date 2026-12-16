using System;
using System.Linq;

namespace MathRacer.Buildings;

/// <summary>A note of a song: a bar of the tone stairs (0 the deepest c to 7 the high c) and how many eighths it lasts.</summary>
internal readonly record struct SongNote(int Tone, int Eighths);

/// <summary>
/// The songs of the music glade (<c>docs/MUSIC_PLAN.md</c>), written on the eight tones of the tone stairs, the scale of
/// C major from c to the c above it: a lullaby (Brahms's), Bedřich's own polka, Brother John (Bratře Kubo), Twinkle
/// twinkle little star, the ode to joy and the cuckoo's call. All are free to play; each has a picture and none needs
/// reading. A song is written as Czech musicians name the tones, <c>c d e f g a h</c> and <c>C</c> for the high c, each
/// with how many eighths it lasts: <c>g4</c> is a half note of g.
/// </summary>
internal static class MusicSongs
{
    /// <summary>The frequency of each bar of the stairs (Hz): c1 d1 e1 f1 g1 a1 h1 c2.</summary>
    public static readonly float[] Frequencies = { 261.63f, 293.66f, 329.63f, 349.23f, 392f, 440f, 493.88f, 523.25f };

    /// <summary>The names of the tones of the bars, as the notes of a song are written.</summary>
    private const string Names = "cdefgahC";

    /// <summary>The frequency of a bar of the stairs, an octave lower or higher by <paramref name="octave"/>.</summary>
    public static float Frequency(int tone, int octave = 0) =>
        Frequencies[Math.Clamp(tone, 0, Frequencies.Length - 1)] * MathF.Pow(2, octave);

    /// <summary>The notes of a song written as <c>"e1 e1 g4"</c>.</summary>
    public static SongNote[] Parse(string written) =>
        written
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(note => new SongNote(Names.IndexOf(note[0]), int.Parse(note[1..])))
            .ToArray();

    private static readonly SongNote[] Lullaby = Parse(
        "e1 e1 g4 e1 e1 g4 e1 g1 C2 h3 a1 a2 g2 d1 e1 f2 d2 d1 e1 f4 d1 f1 h1 a1 g2 h2 C4"
    );

    private static readonly SongNote[] Polka = Parse("c1 e1 g1 e1 c1 e1 g2 f1 a1 f1 d1 e1 g1 c2");

    private static readonly SongNote[] Kubo = Parse(
        "c2 d2 e2 c2 c2 d2 e2 c2 e2 f2 g4 e2 f2 g4 g1 a1 g1 f1 e2 c2 g1 a1 g1 f1 e2 c2"
    );

    private static readonly SongNote[] Star = Parse("c2 c2 g2 g2 a2 a2 g4 f2 f2 e2 e2 d2 d2 c4");

    private static readonly SongNote[] Joy = Parse("e2 e2 f2 g2 g2 f2 e2 d2 c2 c2 d2 e2 e3 d1 d4");

    private static readonly SongNote[] Cuckoo = Parse("g2 e2 g2 e2 g1 g1 a1 a1 g2 e2");

    /// <summary>The notes of a song.</summary>
    public static SongNote[] Notes(MusicSong song) =>
        song switch
        {
            MusicSong.Lullaby => Lullaby,
            MusicSong.Polka => Polka,
            MusicSong.Kubo => Kubo,
            MusicSong.Star => Star,
            MusicSong.Joy => Joy,
            _ => Cuckoo,
        };

    /// <summary>The tones of a song alone, in order.</summary>
    public static int[] Tones(MusicSong song) => Array.ConvertAll(Notes(song), note => note.Tone);

    /// <summary>The songs whose beginnings the echo of a tune asks for.</summary>
    public static readonly MusicSong[] Echoed = { MusicSong.Cuckoo, MusicSong.Kubo, MusicSong.Star, MusicSong.Joy };

    /// <summary>How many first tones of a song the echo of a tune asks for.</summary>
    public const int EchoLength = 4;

    /// <summary>The first tones of a song, for the echo of a tune.</summary>
    public static int[] Beginning(MusicSong song) => Tones(song)[..EchoLength];

    /// <summary>How long a quarter note lasts (s) when the band plays fast, slowly or in the middle tempo.</summary>
    public const float FastQuarter = .3f,
        SlowQuarter = .95f,
        MiddleQuarter = .5f;
}
