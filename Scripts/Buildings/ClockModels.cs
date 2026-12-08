using System;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The models of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>) that do not need the plaza's ground: a dial with its
/// twelve marks and its two hands, the cuckoo, a clock on a post or on the workshop's wall, and the sounds of the plaza,
/// made for each plaza (never shared in a static field, <c>docs/LESSONS.md</c>).
/// </summary>
internal static class ClockModels
{
    /// <summary>
    /// A round dial facing local +Z, of <paramref name="radius"/>: a white face with a dark rim, twelve marks (thicker at
    /// 12, 3, 6 and 9) and, on <paramref name="pivot"/>, the short hour hand and the long minute hand; both hands point
    /// up and turn about +Z (<see cref="SetHands"/>).
    /// </summary>
    internal static (Node3D Hour, Node3D Minute) Dial(Node3D parent, Vector3 center, float radius, string rim)
    {
        var dial = new Node3D { Name = "Dial", Position = center };
        parent.AddChild(dial);
        var face = Art.Cylinder(dial, Vector3.Zero, radius, radius, .08f, rim);
        face.RotationDegrees = new Vector3(90, 0, 0);
        var white = Art.Cylinder(dial, new Vector3(0, 0, .03f), radius * .9f, radius * .9f, .06f, "fbf7ec");
        white.RotationDegrees = new Vector3(90, 0, 0);
        for (int hour = 0; hour < 12; hour++)
        {
            float a = hour * Mathf.Tau / 12;
            bool main = hour % 3 == 0;
            var mark = Art.Block(
                dial,
                new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * radius * .76f + new Vector3(0, 0, .07f),
                new Vector3(radius * (main ? .07f : .045f), radius * (main ? .2f : .13f), .02f),
                "2a2c30"
            );
            mark.Rotation = new Vector3(0, 0, -a);
        }
        var hourHand = new Node3D { Name = "HourHand", Position = new Vector3(0, 0, .1f) };
        dial.AddChild(hourHand);
        Art.Block(hourHand, new Vector3(0, radius * .25f, 0), new Vector3(radius * .1f, radius * .55f, .03f), "2a2c30");
        var minuteHand = new Node3D { Name = "MinuteHand", Position = new Vector3(0, 0, .13f) };
        dial.AddChild(minuteHand);
        Art.Block(
            minuteHand,
            new Vector3(0, radius * .37f, 0),
            new Vector3(radius * .055f, radius * .8f, .03f),
            "2f5fa8"
        );
        Art.Ball(dial, new Vector3(0, 0, .16f), Vector3.One * radius * .07f, "c9a040");
        return (hourHand, minuteHand);
    }

    /// <summary>Turns the hands of a dial to an hour (0 to 12, a fraction between) and minutes (0 to 60).</summary>
    internal static void SetHands(Node3D hourHand, Node3D minuteHand, float hour, float minutes)
    {
        hourHand.Rotation = new Vector3(0, 0, -hour * Mathf.Tau / 12);
        minuteHand.Rotation = new Vector3(0, 0, -minutes * Mathf.Tau / 60);
    }

    /// <summary>
    /// The cuckoo of the tower: a small grey bird with a barred white breast, a yellow eye ring and beak and a long tail,
    /// facing local +Z. It sits in a little house behind two doors (<see cref="Cuckoo"/>).
    /// </summary>
    internal static Node3D CuckooBird(Node3D parent)
    {
        var bird = new Node3D { Name = "CuckooBird" };
        parent.AddChild(bird);
        Art.Ball(bird, new Vector3(0, 0, 0), new Vector3(.2f, .18f, .26f), "7d8088");
        Art.Ball(bird, new Vector3(0, -.03f, .06f), new Vector3(.15f, .14f, .2f), "f2efe6");
        for (int i = 0; i < 3; i++)
            Art.Block(bird, new Vector3(0, -.09f + i * .05f, .21f), new Vector3(.14f, .012f, .02f), "5a5d66");
        Art.Ball(bird, new Vector3(0, .17f, .12f), new Vector3(.13f, .13f, .13f), "7d8088");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(bird, new Vector3(side * .07f, .2f, .21f), Vector3.One * .035f, "f2c23a");
            Art.Ball(bird, new Vector3(side * .075f, .2f, .235f), Vector3.One * .018f, "1f1d1a");
            var wing = Art.Ball(bird, new Vector3(side * .16f, .02f, -.04f), new Vector3(.05f, .12f, .2f), "5a5d66");
            wing.Name = side < 0 ? "WingLeft" : "WingRight";
        }
        Art.Block(bird, new Vector3(0, .16f, .27f), new Vector3(.04f, .035f, .1f), "e8b83a");
        var tail = Art.Block(bird, new Vector3(0, -.02f, -.32f), new Vector3(.08f, .03f, .3f), "4a4d55");
        tail.RotationDegrees = new Vector3(-12, 0, 0);
        return bird;
    }

    /// <summary>
    /// A stopped clock as it stands by a road, or as it hangs on the workshop's wall: a round wooden clock with a white
    /// dial showing <paramref name="hour"/> o'clock, facing local +Z, a little roof over it and a bell on top.
    /// </summary>
    internal static Node3D WallClock(int hour)
    {
        var clock = new Node3D { Name = $"Clock{hour}" };
        var case_ = Art.Block(clock, new Vector3(0, 0, -.06f), new Vector3(1.05f, 1.15f, .14f), "8a5a32");
        case_.Name = "Case";
        var (hourHand, minuteHand) = Dial(clock, new Vector3(0, -.02f, .04f), .44f, "6b4424");
        SetHands(hourHand, minuteHand, hour % 12, 0);
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(clock, new Vector3(side * .3f, .68f, -.02f), new Vector3(.68f, .08f, .26f), "a33a2e");
            roof.RotationDegrees = new Vector3(0, 0, -side * 28);
        }
        Art.Cylinder(clock, new Vector3(0, .9f, -.02f), .09f, .05f, .14f, "e6b43c");
        return clock;
    }

    /// <summary>A stopped clock on a wooden post by a road, facing +Z of <paramref name="parent"/>'s frame.</summary>
    internal static Node3D Post(Node3D parent)
    {
        var post = new Node3D { Name = "Post" };
        parent.AddChild(post);
        Art.Cylinder(post, new Vector3(0, 1.05f, -.2f), .09f, .08f, 2.1f, "7a5536");
        Art.Block(post, new Vector3(0, .06f, -.2f), new Vector3(.6f, .12f, .6f), "9d968c");
        return post;
    }

    // ---- Sounds ----

    private const int Rate = 22050;

    /// <summary>One call of the cuckoo: two soft notes of a wooden pipe, the higher first ("ku-kú").</summary>
    internal static AudioStreamWav MakeCuckoo() => Wave(.7f, t =>
        {
            float Note(float start, float length, float pitch)
            {
                float u = t - start;
                if (u < 0 || u > length)
                    return 0;
                float envelope = MathF.Min(1, u / .03f) * MathF.Min(1, (length - u) / .08f);
                float wobble = 1 + .004f * MathF.Sin(MathF.Tau * 5 * u);
                float phase = MathF.Tau * pitch * wobble * u;
                return (MathF.Sin(phase) * .8f + MathF.Sin(2 * phase) * .12f + MathF.Sin(3 * phase) * .05f) * envelope;
            }
            return Note(0, .22f, 784) + Note(.3f, .34f, 640);
        });

    /// <summary>A dull knock of wood: the doors stay shut, the hour was not this one.</summary>
    internal static AudioStreamWav MakeKnock() => Wave(.45f, t =>
        {
            float decay = MathF.Exp(-t * 18);
            return (MathF.Sin(MathF.Tau * 220 * t) * .7f + MathF.Sin(MathF.Tau * 330 * t) * .3f) * decay
                + (MathF.Sin(MathF.Tau * 220 * (t - .16f)) * MathF.Exp(-MathF.Max(0, t - .16f) * 18))
                    * (t > .16f ? .6f : 0);
        });

    /// <summary>The tick and tock of a clock set going again.</summary>
    internal static AudioStreamWav MakeTick() => Wave(.9f, t =>
        {
            float Click(float at, float pitch)
            {
                float u = t - at;
                return u < 0 ? 0 : MathF.Sin(MathF.Tau * pitch * u) * MathF.Exp(-u * 70);
            }
            return Click(0, 2400) + Click(.45f, 1800);
        });

    private static AudioStreamWav Wave(float seconds, Func<float, float> sample)
    {
        int samples = (int)(Rate * seconds);
        var data = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            float value = sample(i / (float)Rate);
            short s = (short)(Math.Clamp(value, -1, 1) * .5f * short.MaxValue);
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
