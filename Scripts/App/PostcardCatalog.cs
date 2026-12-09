using System;
using System.Linq;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Quizzes;
using MathRacer.Saves;

namespace MathRacer.App;

/// <summary>One card of the album: its name and clue, the word of its picture in syllables, and its letters question.</summary>
internal sealed record Postcard(string Name, string Clue, string Segmented, string[] Pictures, int Correct)
{
    internal string Icon => Pictures[Correct];
    internal string Word => Segmented.Replace("-", "");
}

/// <summary>
/// The cards of the album of postcards and the rules of their questions, which saves check too. The album's flow (the
/// photo, the pages, the answers) is <c>Game.Postcards.cs</c>, where the viewpoints are placed by
/// <see cref="PostcardViewpoints"/>.
/// </summary>
internal static class PostcardCatalog
{
    internal static readonly Postcard[] Cards =
    {
        new(
            Texts.MostALekniny,
            Texts.UPrijezduKMostu,
            "most",
            new[] { "postcard-village", "postcard-bridge", "postcard-farm" },
            1
        ),
        new(
            Texts.DomeckyPodKopcem,
            Texts.NaSilniciNadVesnici,
            "do-meč-ky",
            new[] { "postcard-bridge", "postcard-farm", "postcard-village" },
            2
        ),
        new(
            Texts.FarmaMeziLoukami,
            Texts.NaSilniciUFarmy,
            "far-ma",
            new[] { "postcard-farm", "postcard-village", "postcard-bridge" },
            0
        ),
        new(
            Texts.GarazUCesty,
            Texts.PoblizGaraze,
            "ga-ráž",
            new[] { "postcard-garden", "postcard-garage", "postcard-meadow" },
            1
        ),
        new(
            Texts.ZahradaPlnaKvetin,
            Texts.UZahradnictvi,
            "za-hra-da",
            new[] { "postcard-meadow", "postcard-garage", "postcard-garden" },
            2
        ),
        new(
            Texts.LoukaULesniCesty,
            Texts.ULucnichKvetin,
            "lou-ka",
            new[] { "postcard-meadow", "postcard-garden", "postcard-garage" },
            0
        ),
        // Beyond the old valley, at the sea: shown once the lighthouse stands. Its pictures start with other letters
        // than the M of "maják" ("most" does), so the letters question has one answer.
        new(
            OutlandTexts.MajakNaMysu,
            OutlandTexts.UMorePodMajakem,
            "ma-ják",
            new[] { "postcard-farm", "postcard-lighthouse", "postcard-garden" },
            1
        ),
    };

    /// <summary>The postcard of the lighthouse, the last of the album; its sign stands once the lighthouse is built.</summary>
    internal const int Lighthouse = 6;

    /// <summary>The cards of the first albums, the bridge, the village and the farm.</summary>
    internal const int OriginalCount = 3;

    /// <summary>The lengths of the album in older saves: three cards, then six before the lighthouse came.</summary>
    internal static readonly int[] OlderCounts = { OriginalCount, 6 };
    internal static int Count => Cards.Length;

    /// <summary>The stamps that bring the sticker of the valley's map.</summary>
    internal const int RewardStamps = 3;
    internal static readonly CarReward Reward = new(CarAccessory.ValleyMap.Id, true);
    private static readonly QuizType[] QuizTypes = { QuizType.Syllables, QuizType.Letters, QuizType.Reading };

    internal static int Index(string icon) => Array.FindIndex(Cards, card => card.Icon == icon);

    internal static SyllableChallenge Syllables(int index, int seed)
    {
        var card = Cards[index];
        return SyllableChallengeGenerator.Create(card.Icon, card.Segmented, new Random(seed + 260 + index));
    }

    /// <summary>Whether the syllables a save has picked on a card belong to that card's question.</summary>
    internal static bool ValidSelection(int index, int seed, PostcardProgress card) =>
        card.Selection == default || card.Selection.IsValid(Syllables(index, seed));

    /// <summary>
    /// The question of a postcard. After a wrong answer on the open page (<paramref name="attempt"/> of them) a numbers
    /// or reading card asks the next question of its own stream, and a letters card moves its pictures; the syllables
    /// stay with the card's word. Each card asks the first kind of its own order that is on.
    /// </summary>
    internal static IChallenge Question(int index, int attempt, QuizType enabled, bool threeTermMath)
    {
        var card = Cards[index];
        var math = new ChallengeGenerator(Settings.Seed + 280 + index);
        var type = Enumerable
            .Range(0, QuizTypes.Length)
            .Select(offset => QuizTypes[(index + offset) % QuizTypes.Length])
            .FirstOrDefault(
                candidate => enabled.HasFlag(candidate),
                enabled.HasFlag(QuizType.Math) ? QuizType.Math
                    : enabled.HasFlag(QuizType.Compare) ? QuizType.Compare
                    : QuizType.Sequence
            );
        return type switch
        {
            QuizType.Letters => new LetterChallenge(
                card.Word[..1].ToUpperInvariant(),
                Enumerable
                    .Range(0, card.Pictures.Length)
                    .Select(i => card.Pictures[(i + attempt) % card.Pictures.Length])
                    .Select(icon => new PictureWord(icon, Cards[Index(icon)].Word))
                    .ToArray()
            ),
            QuizType.Syllables => Syllables(index, Settings.Seed),
            QuizType.Reading => Nth(new ReadingChallengeGenerator(Settings.Seed + 300 + index).Next, attempt),
            QuizType.Compare => Nth(new CompareChallengeGenerator(Settings.Seed + 320 + index).Next, attempt),
            QuizType.Sequence => Nth(new SequenceChallengeGenerator(Settings.Seed + 340 + index).Next, attempt),
            QuizType.Math => Nth(() => math.Next(threeTermMath), attempt),
            _ => throw new InvalidOperationException("At least one quiz type must be enabled."),
        };

        static IChallenge Nth(Func<IChallenge> next, int skipped)
        {
            var question = next();
            for (int i = 0; i < skipped; i++)
                question = next();
            return question;
        }
    }
}
