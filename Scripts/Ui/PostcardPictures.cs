using System.Linq;
using Godot;

namespace MathRacer.Ui;

/// <summary>
/// The pictures of the postcards of the album (Game.Postcards): a frame round a sky, and the bridge, the village, the
/// farm, the garage, the garden, the meadow or the lighthouse on its cape. Drawn by <see cref="DeliveryPicture"/> on its
/// canvas of 180 by 150.
/// </summary>
internal static class PostcardPictures
{
    internal static void Draw(CanvasItem canvas, string icon, Color green, Color ink)
    {
        canvas.DrawRect(new Rect2(9, 12, 162, 125), new Color("ffedce"));
        canvas.DrawRect(new Rect2(18, 21, 144, 107), new Color("aadbec"));
        if (icon == "postcard-bridge")
        {
            canvas.DrawRect(new Rect2(18, 88, 144, 40), new Color("59bad4"));
            canvas.DrawArc(new(90, 120), 54, Mathf.Pi, Mathf.Tau, 32, new Color("8d6146"), 12, true);
            canvas.DrawLine(new(36, 95), new(144, 95), new Color("b88752"), 10, true);
            Oval(canvas, new(133, 114), new(13, 6), green);
            canvas.DrawCircle(new(133, 111), 4, new Color("e782ae"));
        }
        else if (icon == "postcard-lighthouse")
        {
            // The sea, the cape and a white tower with red bands, its lantern lit and its beam over the water.
            canvas.DrawRect(new Rect2(18, 92, 144, 36), new Color("59bad4"));
            canvas.DrawColoredPolygon(
                new Vector2[] { new(18, 128), new(18, 80), new(60, 76), new(98, 92), new(70, 128) },
                new Color("c9b27c")
            );
            canvas.DrawColoredPolygon(
                new Vector2[] { new(70, 33), new(162, 22), new(162, 46) },
                new Color(1, .95f, .62f, .55f)
            );
            canvas.DrawColoredPolygon(
                new Vector2[] { new(42, 82), new(50, 40), new(66, 40), new(74, 82) },
                Colors.White
            );
            var band = new Color("e2563b");
            canvas.DrawColoredPolygon(
                new Vector2[] { new(44.5f, 70), new(46.5f, 59), new(69.5f, 59), new(71.5f, 70) },
                band
            );
            canvas.DrawColoredPolygon(new Vector2[] { new(48, 51), new(49, 45), new(67, 45), new(68, 51) }, band);
            canvas.DrawRect(new Rect2(50, 28, 16, 12), new Color("ffd86f"));
            canvas.DrawColoredPolygon(new Vector2[] { new(46, 29), new(58, 18), new(70, 29) }, band);
            canvas.DrawRect(new Rect2(54, 66, 8, 16), ink);
        }
        else
        {
            canvas.DrawColoredPolygon(
                new Vector2[] { new(18, 85), new(67, 43), new(117, 80), new(162, 57), new(162, 128), new(18, 128) },
                green
            );
            if (icon == "postcard-garage")
            {
                canvas.DrawRect(new Rect2(43, 62, 94, 60), new Color("76b69e"));
                canvas.DrawRect(new Rect2(38, 56, 104, 10), new Color("e6af63"));
                canvas.DrawRect(new Rect2(55, 74, 70, 48), ink);
                canvas.DrawRect(new Rect2(63, 91, 54, 19), new Color("e96f61"));
                canvas.DrawRect(new Rect2(74, 83, 32, 10), new Color("9ed5df"));
                canvas.DrawCircle(new(72, 111), 6, Colors.White);
                canvas.DrawCircle(new(108, 111), 6, Colors.White);
            }
            else if (icon == "postcard-garden")
            {
                canvas.DrawRect(new Rect2(32, 85, 116, 35), new Color("885f47"));
                foreach (int x in new[] { 53, 90, 127 })
                {
                    canvas.DrawLine(new(x, 100), new(x, 66), new Color("427846"), 5, true);
                    canvas.DrawCircle(new(x, 65), 11, new Color("ee87ab"));
                    canvas.DrawCircle(new(x, 65), 4, new Color("ffd86f"));
                }
            }
            else if (icon == "postcard-meadow")
            {
                canvas.DrawCircle(new(131, 44), 13, new Color("ffd86f"));
                canvas.DrawColoredPolygon(
                    new Vector2[] { new(48, 128), new(82, 85), new(99, 85), new(88, 128) },
                    new Color("dfbc83")
                );
                foreach (var flower in new Vector2[] { new(39, 102), new(111, 111), new(141, 91) })
                {
                    canvas.DrawCircle(flower, 5, Colors.White);
                    canvas.DrawCircle(flower, 2, new Color("edb24c"));
                }
            }
            else if (icon == "postcard-farm")
            {
                House(90, 66, 72, "ca6252", "704b47");
                canvas.DrawRect(new Rect2(77, 92, 26, 31), new Color("f3cf97"));
            }
            else
            {
                House(60, 82, 41, "ffd794", "a25c53");
                House(112, 73, 49, "fff0cd", "9b6863");
                canvas.DrawRect(new Rect2(54, 94, 12, 14), new Color("70adc7"));
                canvas.DrawRect(new Rect2(106, 88, 12, 14), new Color("70adc7"));
            }
        }

        void House(float x, float y, float width, string wall, string roof)
        {
            canvas.DrawRect(new Rect2(x - width / 2, y, width, 123 - y), new Color(wall));
            canvas.DrawColoredPolygon(
                new Vector2[] { new(x - width / 2 - 6, y), new(x, y - 24), new(x + width / 2 + 6, y) },
                new Color(roof)
            );
        }
    }

    private static void Oval(CanvasItem canvas, Vector2 p, Vector2 radius, Color color) =>
        canvas.DrawColoredPolygon(
            Enumerable
                .Range(0, 40)
                .Select(i =>
                    p + new Vector2(Mathf.Cos(i * Mathf.Tau / 40) * radius.X, Mathf.Sin(i * Mathf.Tau / 40) * radius.Y)
                )
                .ToArray(),
            color
        );
}
