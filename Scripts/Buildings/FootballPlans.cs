using Godot;

namespace MathRacer.Buildings;

/// <summary>
/// The plan of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>) in the frame of its site (X across, +X on the
/// left seen from the road; Z along, from the road inward): the pitch between its boards, the two goals at its ends,
/// the two ways in from the road side, the referee and the scoreboard; and the numbers of a match, the ball and the
/// coins. The first car of the game for two defends the blue goal at +X and plays towards -X; the second car defends
/// the orange goal at -X.
/// </summary>
internal static class FootballPlans
{
    /// <summary>The valid goals that win a match.</summary>
    public const int WinGoals = 5;

    /// <summary>Coins for a goal that counts and for a match played to its end.</summary>
    public const int GoalCoins = 3,
        MatchCoins = 10;

    /// <summary>Half the length of the pitch (its ends at ±X) and its touchlines (Z), in metres.</summary>
    public const float HalfLength = 22,
        Near = 10,
        Far = 38;

    /// <summary>The middle of the pitch along Z: the centre spot and the middle of both goals.</summary>
    public const float Mid = (Near + Far) / 2;

    /// <summary>Half the width of a goal, and of the goal of a car that leads by <see cref="WideLead"/> or more.</summary>
    public const float GoalHalf = 4,
        WideHalf = 5.5f,
        GoalHeight = 3,
        NetDepth = 2.5f;

    /// <summary>The lead in goals from which the leading car's goal is wider.</summary>
    public const int WideLead = 2;

    /// <summary>The two ways in through the board on the road side, from |X| = <see cref="EntryInner"/> outwards.</summary>
    public const float EntryInner = 6,
        EntryOuter = 12;

    /// <summary>The ball: its radius, the speed it never passes and how fast a car's push sends it.</summary>
    public const float BallRadius = .8f,
        BallMaxSpeed = 24;

    /// <summary>The half sizes of a car as the ball meets it: across and along (its box is 1.85 × 3.1 m).</summary>
    public const float CarHalfWidth = .93f,
        CarHalfLength = 1.55f,
        CarHeight = 1.3f;

    /// <summary>How long the ball waits on the centre spot at a kick-off (s).</summary>
    public const float KickoffHold = 2.5f;

    /// <summary>How long the ball may lie stuck in a corner or by a car before the referee throws it in again (s).</summary>
    public const float StuckTime = 8,
        StuckMove = 2;

    public const float ZoneAlongMin = 2,
        ZoneAlongMax = Far + 3,
        ZoneAcross = HalfLength + NetDepth + 2.5f;

    /// <summary>
    /// The level deck the pitch lies on (<see cref="LevelDeck"/>): it reaches this far across, and along from
    /// <see cref="DeckNear"/> to <see cref="DeckFar"/>; between <see cref="ApronStart"/> and <see cref="DeckNear"/> it
    /// slopes down to the ground on the road side, where the cars come in. All of it lies inside the zone.
    /// </summary>
    public const float DeckHalf = HalfLength + NetDepth + 1,
        DeckNear = Near - 1.5f,
        DeckFar = Far + 1.5f,
        ApronStart = ZoneAlongMin + 1;

    /// <summary>The level deck as <see cref="LevelDeck"/> takes it.</summary>
    public static readonly DeckShape Deck = new(DeckHalf, DeckNear, DeckFar, ApronStart);

    /// <summary>
    /// How high the deck may stand over the ground where its apron begins, by the ways in (m); a place where it would
    /// stand higher is not taken, so that the cars can drive up.
    /// </summary>
    public const float MaxRise = 2.5f;

    /// <summary>Where the referee stands and the scoreboard, outside the board on the road side.</summary>
    public static readonly Vector2 RefereeSpot = new(3, Near - 3),
        BoardSpot = new(-3, Near - 2.4f),
        ChickSpot = new(4.6f, Near - 3.6f);

    /// <summary>The centre spot.</summary>
    public static readonly Vector2 Centre = new(0, Mid);

    /// <summary>Where the two cars stand at a kick-off, each in its own half, facing the ball.</summary>
    public static readonly Vector2 FirstStart = new(9, Mid),
        SecondStart = new(-9, Mid);

    /// <summary>The way each car faces at a kick-off: towards the goal it plays on.</summary>
    public static readonly Vector2 FirstFacing = new(-1, 0),
        SecondFacing = new(1, 0);

    /// <summary>The blue of the first car and its goal, the orange of the second, and the red of the game for two.</summary>
    public const string FirstColor = "3f86e0",
        SecondColor = "f09a2c",
        Red = "ff3b30";

    /// <summary>Whether a point of the frame is on the pitch, or <paramref name="margin"/> metres round it.</summary>
    public static bool OnPitch(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= HalfLength + margin && p.Y >= Near - margin && p.Y <= Far + margin;
}
