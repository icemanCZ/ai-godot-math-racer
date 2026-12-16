using System;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The kinds of sound of the music glade; each is one generated sample, played higher or lower.</summary>
internal enum MusicTimbre
{
    /// <summary>A bar of the tone stairs: a wooden xylophone.</summary>
    Bar,

    /// <summary>Bedřich's whistle, for the tunes he plays first.</summary>
    Whistle,
    Flute,
    Trumpet,
    Bass,
    Triangle,
    Drum,

    /// <summary>The woodpecker's beak on the stump.</summary>
    Knock,

    /// <summary>A clap of the metronome and of the band's beat.</summary>
    Clap,

    /// <summary>The music box of the lullaby.</summary>
    Box,

    /// <summary>The tick of the singing road's groove.</summary>
    Groove,
}

/// <summary>
/// The sounds of the music glade, generated as waves (as the clock tower's cuckoo is, <c>ClockModels</c>), one
/// sample of each <see cref="MusicTimbre"/> on a base tone that is played higher or lower by the pitch of its player.
/// They are kept per instance, never in a static field: a generated sound shared through a static crashed the game at
/// quit (<c>docs/LESSONS.md</c>).
/// </summary>
internal sealed class MusicSounds
{
    private const int Rate = 22050;

    private readonly AudioStreamWav?[] made = new AudioStreamWav?[Enum.GetValues<MusicTimbre>().Length];

    /// <summary>The sample of a timbre, made the first time it is asked for.</summary>
    internal AudioStreamWav Sample(MusicTimbre timbre) => made[(int)timbre] ??= Make(timbre);

    /// <summary>The frequency the sample of a timbre sounds at, when it is played at its own pitch.</summary>
    internal static float Base(MusicTimbre timbre) =>
        timbre switch
        {
            MusicTimbre.Bass => MusicSongs.Frequency(0, -2),
            MusicTimbre.Triangle => MusicSongs.Frequency(0, 2),
            MusicTimbre.Drum or MusicTimbre.Knock or MusicTimbre.Clap or MusicTimbre.Groove => 1,
            _ => MusicSongs.Frequency(0),
        };

    /// <summary>How much a timbre is played faster to sound <paramref name="tone"/> of the stairs.</summary>
    internal static float Pitch(MusicTimbre timbre, int tone) =>
        Base(timbre) == 1 ? 1 : MusicSongs.Frequency(tone) * Octave(timbre) / Base(timbre);

    /// <summary>The octave a timbre plays the tones of the stairs in.</summary>
    private static float Octave(MusicTimbre timbre) =>
        timbre switch
        {
            MusicTimbre.Bass => .25f,
            MusicTimbre.Triangle => 4,
            MusicTimbre.Flute or MusicTimbre.Box => 2,
            _ => 1,
        };

    private static AudioStreamWav Make(MusicTimbre timbre)
    {
        float f = Base(timbre);
        return timbre switch
        {
            MusicTimbre.Bar => Wave(
                1.1f,
                t =>
                    (MathF.Sin(MathF.Tau * f * t) * .75f + MathF.Sin(MathF.Tau * f * 4 * t) * .2f * MathF.Exp(-t * 14))
                    * MathF.Exp(-t * 3.2f)
                    * Attack(t, .004f)
            ),
            MusicTimbre.Whistle => Wave(
                .42f,
                t =>
                    MathF.Sin(MathF.Tau * f * 2 * t * (1 + .006f * MathF.Sin(MathF.Tau * 6 * t)))
                    * Attack(t, .03f)
                    * Release(t, .42f, .1f)
                    * .8f
            ),
            MusicTimbre.Flute => Wave(
                .5f,
                t =>
                {
                    float vibrato = 1 + .005f * MathF.Sin(MathF.Tau * 5.5f * t);
                    float phase = MathF.Tau * f * vibrato * t;
                    return (MathF.Sin(phase) * .8f + MathF.Sin(2 * phase) * .1f + Noise(t) * .03f)
                        * Attack(t, .05f)
                        * Release(t, .5f, .12f);
                }
            ),
            MusicTimbre.Trumpet => Wave(
                .5f,
                t =>
                {
                    float phase = MathF.Tau * f * t;
                    float bright = 0;
                    for (int h = 1; h <= 7; h++)
                        bright += MathF.Sin(h * phase) / h;
                    return bright * .5f * Attack(t, .025f) * Release(t, .5f, .1f);
                }
            ),
            MusicTimbre.Bass => Wave(
                .8f,
                t =>
                {
                    float phase = MathF.Tau * f * t;
                    return (MathF.Sin(phase) * .7f + MathF.Sin(2 * phase) * .35f + MathF.Sin(3 * phase) * .12f)
                        * MathF.Exp(-t * 3)
                        * Attack(t, .01f);
                }
            ),
            MusicTimbre.Triangle => Wave(
                1.4f,
                t =>
                    (MathF.Sin(MathF.Tau * f * t) * .5f + MathF.Sin(MathF.Tau * f * 2.76f * t) * .3f)
                    * MathF.Exp(-t * 2.4f)
                    * Attack(t, .002f)
            ),
            MusicTimbre.Drum => Wave(
                .6f,
                t =>
                {
                    float pitch = 70 + 60 * MathF.Exp(-t * 30);
                    return (MathF.Sin(MathF.Tau * pitch * t) * .9f + Noise(t) * .25f * MathF.Exp(-t * 40))
                        * MathF.Exp(-t * 6);
                }
            ),
            MusicTimbre.Knock => Wave(
                .16f,
                t =>
                    (MathF.Sin(MathF.Tau * 900 * t) * .6f + MathF.Sin(MathF.Tau * 1450 * t) * .3f + Noise(t) * .2f)
                    * MathF.Exp(-t * 55)
            ),
            MusicTimbre.Clap => Wave(.15f, t => Noise(t) * MathF.Exp(-t * 45) * .8f),
            MusicTimbre.Box => Wave(
                1.2f,
                t =>
                    (MathF.Sin(MathF.Tau * f * t) * .6f + MathF.Sin(MathF.Tau * f * 3.01f * t) * .15f)
                    * MathF.Exp(-t * 4)
                    * Attack(t, .002f)
            ),
            _ => Wave(.08f, t => (MathF.Sin(MathF.Tau * 1800 * t) * .5f + Noise(t) * .3f) * MathF.Exp(-t * 80)),
        };
    }

    private static float Attack(float t, float length) => MathF.Min(1, t / length);

    private static float Release(float t, float length, float fade) => Math.Clamp((length - t) / fade, 0, 1);

    /// <summary>Noise that is the same each time the sample is made.</summary>
    private static float Noise(float t)
    {
        uint x = (uint)(t * Rate) * 2654435761u;
        x ^= x >> 13;
        x *= 1274126177u;
        return (x & 0xFFFF) / 32768f - 1;
    }

    private static AudioStreamWav Wave(float seconds, Func<float, float> sample)
    {
        int samples = (int)(Rate * seconds);
        var data = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            float value = sample(i / (float)Rate);
            short s = (short)(Math.Clamp(value, -1, 1) * .55f * short.MaxValue);
            data[i * 2] = (byte)(s & 0xFF);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = Rate,
            Stereo = false,
            Data = data,
        };
    }
}
