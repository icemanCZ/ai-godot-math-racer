using System;
using System.Collections.Generic;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;

namespace MathRacer.Quizzes;

/// <summary>
/// The questions the game asks: which kinds are switched on, which kind comes next, the generators (each with its
/// own seeded stream, so a valley asks the same questions every time) and the question that is open with the
/// wrong answers tried so far. It holds no scene nodes: <see cref="Game"/> shows the question and speaks.
/// </summary>
internal sealed class QuizSession
{
    private static readonly QuizType[] Rotation =
    {
        QuizType.Math,
        QuizType.Syllables,
        QuizType.Letters,
        QuizType.Reading,
        QuizType.Compare,
        QuizType.Sequence,
        QuizType.Claps,
        QuizType.Sides,
    };

    public static int RotationLength => Rotation.Length;

    private readonly ChallengeGenerator math = new(Settings.Seed + 204);
    private readonly LetterChallengeGenerator letters = new(Settings.Seed + 205);
    private readonly SyllableChallengeGenerator syllables = new(Settings.Seed + 206);
    private readonly ReadingChallengeGenerator reading = new(Settings.Seed + 207);
    private readonly CompareChallengeGenerator compare = new(Settings.Seed + 208);
    private readonly SequenceChallengeGenerator sequence = new(Settings.Seed + 209);
    private readonly ClapChallengeGenerator claps = new(Settings.Seed + 210);
    private readonly SideChallengeGenerator sides = new(Settings.Seed + 211);
    private readonly Random loadRandom = new(Settings.Seed + 2313);

    public QuizType Enabled { get; set; } = QuizType.All;
    public bool ThreeTermMath { get; set; }

    /// <summary>Position in the rotation of the kind that comes next.</summary>
    public int NextQuiz { get; set; }

    /// <summary>The open question, if any.</summary>
    public IChallenge? Current { get; set; }

    /// <summary>The wrong answers already tried for the open question.</summary>
    public HashSet<int> Rejected { get; } = new();

    public SyllableSelection Selection { get; set; }

    /// <summary>The open question is the word quiz that replaces cargo counting at a handover.</summary>
    public bool Handover { get; set; }

    /// <summary>The trip that starts once the open question is solved.</summary>
    public Game.Departure Departure { get; set; }

    /// <summary>The panel that offered the trip, for the kinds of trip that return to one.</summary>
    public GameState DepartureState { get; set; }

    /// <summary>
    /// The next question of the next enabled kind. With <paramref name="load"/>, an arithmetic turn becomes the
    /// trailer loading question for that material.
    /// </summary>
    public IChallenge Next(HaulLoad? load)
    {
        QuizType type;
        do
        {
            type = Rotation[NextQuiz];
            NextQuiz = (NextQuiz + 1) % Rotation.Length;
        } while (!Enabled.HasFlag(type));
        return type switch
        {
            QuizType.Math when load is HaulLoad cargo => LoadChallenge.Create(loadRandom, cargo),
            QuizType.Math => math.Next(ThreeTermMath),
            QuizType.Letters => letters.Next(),
            QuizType.Syllables => syllables.Next(),
            QuizType.Reading => reading.Next(),
            QuizType.Compare => compare.Next(),
            QuizType.Sequence => sequence.Next(),
            QuizType.Claps => claps.Next(),
            QuizType.Sides => sides.Next(),
            _ => throw new InvalidOperationException("At least one quiz type must be enabled."),
        };
    }

    /// <summary>
    /// The question of a gate of the ferrywoman's rally: the next enabled kind that has three answers to drive through,
    /// so never syllables, which are put together, nor claps, which have four answers, nor left and right, whose answers
    /// are pictures; with only those enabled, a letter question.
    /// </summary>
    public IChallenge NextGate()
    {
        for (int i = 0; i < Rotation.Length; i++)
        {
            var type = Rotation[NextQuiz];
            NextQuiz = (NextQuiz + 1) % Rotation.Length;
            if (type is QuizType.Syllables or QuizType.Claps or QuizType.Sides || !Enabled.HasFlag(type))
                continue;
            return type switch
            {
                QuizType.Math => math.Next(ThreeTermMath),
                QuizType.Letters => letters.Next(),
                QuizType.Reading => reading.Next(),
                QuizType.Sequence => sequence.Next(),
                _ => compare.Next(),
            };
        }
        return letters.Next();
    }

    /// <summary>
    /// A new question of the same kind as <paramref name="missed"/>, asked after a wrong answer so that the answers
    /// cannot be tried one after another. It is never the same question again. A delivery has none: its answer is
    /// the cargo really carried.
    /// </summary>
    public IChallenge? Another(IChallenge missed)
    {
        for (int attempt = 0; ; attempt++)
        {
            IChallenge? next = missed switch
            {
                MathChallenge => math.Next(ThreeTermMath),
                LoadChallenge load => LoadChallenge.Create(loadRandom, load.Cargo),
                LetterChallenge => letters.Next(),
                SyllableChallenge => syllables.Next(),
                ReadingChallenge => reading.Next(),
                CompareChallenge => compare.Next(),
                SequenceChallenge => sequence.Next(),
                ClapChallenge => claps.Next(),
                SideChallenge => sides.Next(),
                _ => null,
            };
            if (next == null || attempt == 8 || Key(next) != Key(missed))
                return next;
        }
    }

    /// <summary>What makes two questions of one kind the same for a child.</summary>
    private static string Key(IChallenge question) =>
        question switch
        {
            LoadChallenge load => load.Present.ToString(),
            SyllableChallenge syllables => syllables.PictureId,
            ClapChallenge clap => clap.PictureId,
            ReadingChallenge reading => reading.Word,
            LetterChallenge letter => letter.Letter,
            _ => question.Expression,
        };

    /// <summary>Forgets the open question together with the wrong answers already tried and the trip that waited for it.</summary>
    public void Clear()
    {
        Departure = Game.Departure.None;
        Current = null;
        Rejected.Clear();
    }
}
