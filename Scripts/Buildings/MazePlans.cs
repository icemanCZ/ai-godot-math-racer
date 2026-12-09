using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The gardens of the goat gardener's card, in their order, and the free play after them.</summary>
public enum MazeGardenKind
{
    /// <summary>One gate on each path; the gate shows a number with its dots, the plates show numbers.</summary>
    Same,

    /// <summary>Two gates on each path; the plates show sums to ten.</summary>
    Plus,

    /// <summary>Three gates on each path; the plates show sums and differences to ten.</summary>
    PlusMinus,

    /// <summary>The free play once the card is full: three gates on each path, new numbers each time.</summary>
    Free,
}

/// <summary>
/// A gate of the garden maze: whose path it closes (<see cref="First"/>: the first car's, at +X), the hedge line it
/// stands in (<see cref="Z"/>) and its opening from <see cref="From"/> to <see cref="To"/> metres off the middle hedge.
/// Its plates (<see cref="Plates"/>) lie on the other car's path, as points of the frame.
/// </summary>
internal sealed record MazeGate(bool First, float Z, float From, float To, Vector2[] Plates)
{
    /// <summary>The side of the frame its path is on: +1 for the first car, -1 for the second.</summary>
    public int Side => First ? 1 : -1;

    /// <summary>The middle of its opening, in the frame.</summary>
    public Vector2 Middle => new(Side * (From + To) / 2, Z);

    public float Width => To - From;
}

/// <summary>
/// The plan of the garden maze for two (<c>docs/MAZE_PLAN.md</c>) in the frame of its site (X across, +X on the left
/// seen from the road; Z along, from the road inward): a square garden of low hedges with a hedge down the middle, the
/// first car's path on the +X side and the second car's on the -X side. Each path winds through four rows to the
/// courtyard with the chest at the far end, and three gates close it; the plates that open a gate lie on the other
/// path, by the middle hedge, so that one car opens the way for the other and they take turns:
/// the first car's gate 1, the second's gate 1, the first's gate 2 and so on (<see cref="Gates"/>). Also the numbers
/// of the gardens and the coins.
/// </summary>
internal static class MazePlans
{
    /// <summary>The gardens of the card (the free play is not one).</summary>
    public const int Gardens = 3;

    /// <summary>Coins for a gate opened (one for each car), for the chest of a garden at its first stamp, and after.</summary>
    public const int GateCoins = 2,
        StampCoins = 10,
        AgainCoins = 5;

    /// <summary>The front hedge (on the road side), the back hedge and the outer hedges at ±X.</summary>
    public const float Near = 10,
        Far = 50,
        HalfWidth = 20;

    /// <summary>The hedge lines across each path, from the front one to the one before the courtyard.</summary>
    public static readonly float[] Rows = { Near, 17.5f, 25, 32.5f, 40 };

    /// <summary>Where the courtyard with the chest begins.</summary>
    public const float Courtyard = 40;

    /// <summary>The middle of the garden along Z, for the distance to the village and the views.</summary>
    public const float Mid = (Near + Far) / 2;

    /// <summary>The hedges: how thick and how high (low, so that the camera behind a car sees over them).</summary>
    public const float HedgeThickness = .8f,
        HedgeHeight = 1.1f;

    /// <summary>
    /// The openings in a hedge line: beside the middle hedge (<see cref="InnerFrom"/> to <see cref="InnerTo"/> off it)
    /// and by the outer hedge (<see cref="OuterFrom"/> to <see cref="OuterTo"/>).
    /// </summary>
    public const float InnerFrom = 3,
        InnerTo = 9.5f,
        OuterFrom = 12.8f,
        OuterTo = HalfWidth - HedgeThickness / 2;

    /// <summary>A plate: its half size, and how far apart the plates of a row lie across the path.</summary>
    public const float PlateHalf = 1,
        PlateStep = 2.8f;

    /// <summary>How long a car stands on a plate before it counts (s), and how slow it must be to stand (m/s).</summary>
    public const float StandTime = .5f,
        StandSpeed = .8f;

    /// <summary>How near to its closed gate a car is said to wait at it (m).</summary>
    public const float WaitReach = 7;

    /// <summary>Where the gardener stands, outside the front hedge between both ways in, and the kid by him.</summary>
    public static readonly Vector2 GardenerSpot = new(0, Near - 3),
        KidSpot = new(1.8f, Near - 3.5f);

    /// <summary>The chest in the courtyard.</summary>
    public static readonly Vector2 Chest = new(0, Far - 3.2f);

    /// <summary>Where each car stands at the start, before its way in, facing into the garden.</summary>
    public static readonly Vector2 FirstStart = new((OuterFrom + OuterTo) / 2, Near - 3.4f),
        SecondStart = new(-(OuterFrom + OuterTo) / 2, Near - 3.4f);

    public static readonly Vector2 StartFacing = new(0, 1);

    public const float ZoneAlongMin = 2,
        ZoneAlongMax = Far + 3,
        ZoneAcross = HalfWidth + 2.5f;

    /// <summary>
    /// The level deck the garden lies on (<see cref="LevelDeck"/>): it reaches this far across, and along from
    /// <see cref="DeckNear"/> to <see cref="DeckFar"/>; between <see cref="ApronStart"/> and <see cref="DeckNear"/> it
    /// slopes down to the ground on the road side, where the cars come in. All of it lies inside the zone.
    /// </summary>
    public const float DeckHalf = HalfWidth + 1,
        DeckNear = Near - 1.5f,
        DeckFar = Far + 1,
        ApronStart = ZoneAlongMin + 1;

    public static readonly DeckShape Deck = new(DeckHalf, DeckNear, DeckFar, ApronStart);

    /// <summary>How high the deck may stand over the ground where its apron begins, by the ways in (m).</summary>
    public const float MaxRise = 2.5f;

    /// <summary>The blue of the first car's path, the orange of the second's, and the red of the game for two.</summary>
    public const string FirstColor = "3f86e0",
        SecondColor = "f09a2c",
        Red = "ff3b30";

    /// <summary>
    /// The six gates in the order they open: the first car's gate 1, the second's gate 1, the first's gate 2, the
    /// second's gate 2, the first's gate 3 into the courtyard and the second's. The plates of each lie on the other path,
    /// in a row it reaches before it needs its own next gate.
    /// </summary>
    public static readonly MazeGate[] Gates = BuildGates();

    private static MazeGate[] BuildGates()
    {
        // Three plates side by side across the given path, halfway between its hedge lines, so that a car of 3.1 m
        // stands whole on each, the first beside the middle hedge.
        Vector2[] Lane(int side, float row) =>
            new[]
            {
                new Vector2(side * (HedgeThickness / 2 + .8f + PlateHalf), row + 3.75f),
                new Vector2(side * (HedgeThickness / 2 + .8f + PlateHalf + PlateStep), row + 3.75f),
                new Vector2(side * (HedgeThickness / 2 + .8f + PlateHalf + 2 * PlateStep), row + 3.75f),
            };
        return new[]
        {
            new MazeGate(true, Rows[1], InnerFrom, InnerTo, Lane(-1, Rows[0])),
            new MazeGate(false, Rows[1], InnerFrom, InnerTo, Lane(1, Rows[1])),
            new MazeGate(true, Rows[3], InnerFrom, InnerTo, Lane(-1, Rows[2])),
            new MazeGate(false, Rows[3], InnerFrom, InnerTo, Lane(1, Rows[3])),
            new MazeGate(true, Rows[4], OuterFrom, OuterTo, Lane(-1, Rows[3])),
            // The last plates lie in the courtyard, along its front hedge on the first car's side.
            new MazeGate(
                false,
                Rows[4],
                OuterFrom,
                OuterTo,
                new[]
                {
                    new Vector2(3.4f, Courtyard + 2),
                    new Vector2(6, Courtyard + 2),
                    new Vector2(8.6f, Courtyard + 2),
                }
            ),
        };
    }

    /// <summary>How many gates a garden closes: one on each path, two or three.</summary>
    public static int GatesOf(MazeGardenKind kind) =>
        kind switch
        {
            MazeGardenKind.Same => 2,
            MazeGardenKind.Plus => 4,
            _ => Gates.Length,
        };

    /// <summary>
    /// The hedges as boxes of the frame: the middle, length and yaw are not needed, as every hedge runs along X or Z.
    /// Each is (from, to) in the frame; the openings stay free.
    /// </summary>
    public static IEnumerable<(Vector2 From, Vector2 To)> Hedges()
    {
        // The middle hedge between both paths, from the front hedge to the courtyard.
        yield return (new Vector2(0, Near), new Vector2(0, Courtyard));
        // The back hedge, and the outer hedges.
        yield return (new Vector2(-HalfWidth, Far), new Vector2(HalfWidth, Far));
        foreach (int side in new[] { 1, -1 })
        {
            yield return (new Vector2(side * HalfWidth, Near), new Vector2(side * HalfWidth, Far));
            for (int row = 0; row < Rows.Length; row++)
            {
                float z = Rows[row];
                // The front hedge, the third line and the last have their opening by the outer hedge; the others
                // beside the middle hedge.
                if (row % 2 == 0)
                    yield return (new Vector2(0, z), new Vector2(side * OuterFrom, z));
                else
                {
                    yield return (new Vector2(0, z), new Vector2(side * InnerFrom, z));
                    yield return (new Vector2(side * InnerTo, z), new Vector2(side * HalfWidth, z));
                }
            }
        }
    }

    /// <summary>Whether a point of the frame is in the garden, or <paramref name="margin"/> metres round it.</summary>
    public static bool InGarden(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= HalfWidth + margin && p.Y >= Near - margin && p.Y <= Far + margin;

    /// <summary>Whether a point of the frame is in the courtyard with the chest.</summary>
    public static bool InCourtyard(Vector2 p) =>
        Mathf.Abs(p.X) < HalfWidth - HedgeThickness && p.Y > Courtyard + HedgeThickness && p.Y < Far - .5f;

    /// <summary>Whether a point of the frame is on the plate at <paramref name="plate"/>.</summary>
    public static bool OnPlate(Vector2 p, Vector2 plate) =>
        Mathf.Abs(p.X - plate.X) <= PlateHalf + .15f && Mathf.Abs(p.Y - plate.Y) <= PlateHalf + .15f;
}
