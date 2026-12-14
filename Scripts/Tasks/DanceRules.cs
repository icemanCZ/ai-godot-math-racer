using System;
using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The tasks of the lessons of the dance card (<c>docs/DANCE_PLAN.md</c>), drawn from a seed: the sides of the balloons,
/// the shoes and gloves to sort, the story, the numbers and the guests of the row, what goes through the mirror, the
/// strips of dance steps, the hands and steps face to face and the ways of the pup. Every strip of steps stays on the
/// floor and never comes back to a tile it passed, every way of the pup can be walked round its pots, and both sides
/// come in every lesson.
/// </summary>
internal static class DanceRules
{
    internal static DanceTask[] Tasks(DanceLessonKind kind, int seed)
    {
        var random = new Random(seed);
        T[] Shuffled<T>(IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToArray();
        DanceSide AnySide() => random.Next(2) == 0 ? DanceSide.Heart : DanceSide.Pencil;
        DanceSide[] BothSides(int count)
        {
            // Both sides come, the first two differ, and the rest are drawn.
            var sides = new List<DanceSide> { AnySide() };
            sides.Add(Other(sides[0]));
            while (sides.Count < count)
                sides.Add(AnySide());
            return sides.Take(count).ToArray();
        }
        switch (kind)
        {
            case DanceLessonKind.Sides:
            {
                var first = BothSides(3);
                var slalom = AnySide();
                return Enumerable
                    .Range(0, DancePlans.Cones)
                    .Select(cone =>
                        cone < 3
                            ? new DanceTask(DanceTaskKind.Balloon)
                            {
                                Cone = cone,
                                Side = first[cone],
                                Gold = true,
                            }
                            : new DanceTask(DanceTaskKind.Balloon)
                            {
                                Cone = cone,
                                Side = cone % 2 == 1 ? slalom : Other(slalom),
                                Slalom = true,
                            }
                    )
                    .ToArray();
            }
            case DanceLessonKind.Shoes:
            {
                var shoes = Shuffled(new[] { DanceThing.ShoeLeft, DanceThing.ShoeRight });
                var third = random.Next(2) == 0 ? DanceThing.ShoeLeft : DanceThing.ShoeRight;
                var rest = Shuffled(
                    new[]
                    {
                        DanceThing.GloveLeft,
                        DanceThing.GloveRight,
                        DanceThing.Sock,
                        DanceThing.Cap,
                        Mirror(third),
                    }
                );
                return shoes
                    .Append(third)
                    .Concat(rest)
                    .Select((thing, i) => new DanceTask(DanceTaskKind.Sort) { Thing = thing, Gold = i < 2 })
                    .ToArray();
            }
            case DanceLessonKind.Row:
            {
                int story = random.Next(DancePlans.Stories);
                var tasks = Enumerable
                    .Range(0, DancePlans.StoryPictures)
                    .Select(board => new DanceTask(DanceTaskKind.Story)
                    {
                        Board = board,
                        Story = story,
                        Gold = board == 0,
                    })
                    .ToList();
                int from = random.Next(0, 5);
                var gaps = Shuffled(Enumerable.Range(0, DancePlans.Boards)).Take(2).OrderBy(b => b).ToArray();
                var numbers = Segment(from, gaps);
                for (int i = 0; i < gaps.Length; i++)
                {
                    tasks.Add(
                        new DanceTask(DanceTaskKind.Number)
                        {
                            Board = gaps[i],
                            Number = from + gaps[i],
                            Numbers = (int[])numbers.Clone(),
                            Gold = i == 0,
                        }
                    );
                    numbers[gaps[i]] = from + gaps[i];
                }
                var ordinals = Shuffled(Enumerable.Range(1, DancePlans.Seats)).Take(3).ToArray();
                for (int i = 0; i < 3; i++)
                {
                    bool left = i < 2;
                    tasks.Add(
                        new DanceTask(DanceTaskKind.Seat)
                        {
                            Ordinal = ordinals[i],
                            FromLeft = left,
                            Seat = Sides.SeatOf(ordinals[i], left),
                            Thing = DanceThing.Ribbon,
                            Gold = i == 0,
                        }
                    );
                }
                return tasks.ToArray();
            }
            case DanceLessonKind.Mirror:
            {
                var tasks = new List<DanceTask>
                {
                    new(DanceTaskKind.MirrorShoe) { Thing = AnyShoe(random), Gold = true },
                    new(DanceTaskKind.MirrorWing) { Thing = DanceThing.Wing, Side = AnySide() },
                };
                var turned = Shuffled(new[] { true, true, false });
                foreach (bool back in turned)
                    tasks.Add(MirrorNumber(random, back));
                tasks.Add(new DanceTask(DanceTaskKind.MirrorShoe) { Thing = AnyShoe(random) });
                return tasks.ToArray();
            }
            case DanceLessonKind.Steps:
                return new[] { 3, 5, 7 }.Select((count, i) => StepsTask(random, count, i < 2)).ToArray();
            case DanceLessonKind.Face:
            {
                var hands = BothSides(4);
                var steps = Shuffled(new[] { DanceSide.Heart, DanceSide.Pencil });
                return hands
                    .Select(
                        (side, i) =>
                            new DanceTask(DanceTaskKind.Hand)
                            {
                                Side = side,
                                Facing = i >= 2,
                                Thing = DanceThing.ShoeLeft,
                                Gold = i == 0,
                            }
                    )
                    .Concat(steps.Select(side => new DanceTask(DanceTaskKind.Step) { Side = side, Facing = true }))
                    .ToArray();
            }
            case DanceLessonKind.Program:
                return new[]
                {
                    ProgramTask(random, 0, 2, 0),
                    ProgramTask(random, 0, 3, 0),
                    ProgramTask(random, 2, 2, 0),
                    ProgramTask(random, 2, 3, 0),
                    ProgramTask(random, random.Next(4), 4, 2),
                };
            case DanceLessonKind.Ball:
            {
                int ordinal = random.Next(2, DancePlans.Seats);
                return new[]
                {
                    new DanceTask(DanceTaskKind.Seat)
                    {
                        Ordinal = ordinal,
                        FromLeft = false,
                        Seat = Sides.SeatOf(ordinal, false),
                        Thing = DanceThing.Ribbon,
                    },
                    new DanceTask(DanceTaskKind.MirrorShoe) { Thing = AnyShoe(random) },
                    StepsTask(random, 5, false),
                    new DanceTask(DanceTaskKind.Step) { Side = AnySide(), Facing = true },
                    ProgramTask(random, random.Next(4), 4, 1),
                };
            }
            default:
                return Array.Empty<DanceTask>();
        }
    }

    internal static DanceSide Other(DanceSide side) => side == DanceSide.Heart ? DanceSide.Pencil : DanceSide.Heart;

    private static DanceThing Mirror(DanceThing thing) => DancePlans.Mirrored(thing);

    private static DanceThing AnyShoe(Random random) =>
        random.Next(2) == 0 ? DanceThing.ShoeLeft : DanceThing.ShoeRight;

    /// <summary>Six numbers from <paramref name="from"/> on the boards, with the gaps missing (−1).</summary>
    private static int[] Segment(int from, IEnumerable<int> gaps)
    {
        var numbers = Enumerable.Range(from, DancePlans.Boards).ToArray();
        foreach (int gap in gaps)
            numbers[gap] = -1;
        return numbers;
    }

    /// <summary>A number missing from the boards, turned back to front when <paramref name="back"/> (a digit that shows it).</summary>
    private static DanceTask MirrorNumber(Random random, bool back)
    {
        while (true)
        {
            int from = random.Next(0, 5);
            int gap = random.Next(DancePlans.Boards);
            int number = from + gap;
            if (back && !DancePlans.Turnable(number))
                continue;
            return new DanceTask(DanceTaskKind.MirrorNumber)
            {
                Board = gap,
                Number = number,
                Mirrored = back,
                Thing = DanceThing.Number,
                Numbers = Segment(from, new[] { gap }),
            };
        }
    }

    /// <summary>
    /// A strip of <paramref name="count"/> dance steps from a tile of the row by the gate, facing away from it: it stays
    /// on the floor, never passes a tile twice, and goes both to the heart and to the pencil side when it is longer than
    /// three.
    /// </summary>
    private static DanceTask StepsTask(Random random, int count, bool gold)
    {
        for (int attempt = 0; ; attempt++)
        {
            int start = DancePlans.TileOf(random.Next(1, 4), 0);
            int facing = 0;
            var cards = new List<DanceCard>();
            var seen = new HashSet<int> { start };
            int tile = start;
            bool stuck = false;
            for (int i = 0; i < count && !stuck; i++)
            {
                var options = Shuffled(random, new[] { DanceCard.Forward, DanceCard.Heart, DanceCard.Pencil })
                    .Where(card =>
                    {
                        int next = DancePlans.Next(tile, Sides.Turn(facing, card));
                        return next >= 0 && !seen.Contains(next);
                    })
                    .ToArray();
                if (options.Length == 0)
                {
                    stuck = true;
                    break;
                }
                // The first step goes straight on, so that the car starts by driving.
                var card = i == 0 ? DanceCard.Forward : options[0];
                if (i == 0 && !options.Contains(DanceCard.Forward))
                {
                    stuck = true;
                    break;
                }
                facing = Sides.Turn(facing, card);
                tile = DancePlans.Next(tile, facing);
                seen.Add(tile);
                cards.Add(card);
            }
            if (stuck)
                continue;
            bool both = cards.Contains(DanceCard.Heart) && cards.Contains(DanceCard.Pencil);
            if (count > 3 && !both && attempt < 200)
                continue;
            if (count == 3 && cards.All(card => card == DanceCard.Forward) && attempt < 200)
                continue;
            return new DanceTask(DanceTaskKind.Steps)
            {
                Cards = cards.ToArray(),
                StartTile = start,
                StartFacing = 0,
                Gold = gold,
            };
        }
    }

    /// <summary>
    /// A way of the pup: it starts facing <paramref name="facing"/> (0 away from the car, 2 toward it) and its flower lies
    /// <paramref name="length"/> cards away, with <paramref name="pots"/> flower pots off that way. The pup must turn at
    /// least once.
    /// </summary>
    private static DanceTask ProgramTask(Random random, int facing, int length, int pots)
    {
        while (true)
        {
            int start = random.Next(DancePlans.Tiles);
            var cards = new List<DanceCard>();
            for (int i = 0; i < length; i++)
                cards.Add((DanceCard)random.Next(3));
            if (cards.All(card => card == DanceCard.Forward))
                continue;
            var way = Sides.Walk(start, facing, cards, Array.Empty<int>());
            if (way.End != DanceWalkEnd.Walked)
                continue;
            var tiles = way.Path.Select(step => step.Tile).ToArray();
            if (tiles.Distinct().Count() != tiles.Length)
                continue;
            int goal = way.Last;
            var free = Enumerable.Range(0, DancePlans.Tiles).Where(tile => !tiles.Contains(tile)).ToArray();
            var potTiles = Shuffled(random, free).Take(pots).ToArray();
            // A pot stands where a pup that went straight on would walk, so that it must be walked round.
            if (
                pots > 0
                && !Sides.Way(start, facing, Enumerable.Repeat(DanceCard.Forward, 2)).Skip(1).Any(potTiles.Contains)
            )
            {
                int ahead = DancePlans.Next(start, facing);
                if (ahead >= 0 && !tiles.Contains(ahead))
                    potTiles[0] = ahead;
            }
            return new DanceTask(DanceTaskKind.Program)
            {
                StartTile = start,
                StartFacing = facing,
                GoalTile = goal,
                Pots = potTiles,
                Cards = cards.ToArray(),
            };
        }
    }

    private static T[] Shuffled<T>(Random random, IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToArray();
}
