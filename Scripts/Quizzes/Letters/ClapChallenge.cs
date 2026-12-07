using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using MathRacer.App;

namespace MathRacer.Quizzes;

/// <summary>
/// Clapping a word, as children do in the first class before they read: a picture is shown, a voice says its word
/// ("kočka") and the child picks how many times to clap it, one clap for each syllable ("koč-ka", two). Nothing is read:
/// the buttons show the claps as hands with their number, and each is read aloud ("dvě tlesknutí").
/// </summary>
public sealed record ClapChallenge(string PictureId, string Segmented) : ISignChallenge
{
    public const int MostClaps = 4;

    private static readonly IReadOnlyList<int> ClapCounts = Array.AsReadOnly(new[] { 1, 2, 3, 4 });
    private static readonly string[] SpokenClaps =
    {
        Texts.JednoTlesknuti,
        Texts.DveTlesknuti,
        Texts.TriTlesknuti,
        Texts.CtyriTlesknuti,
    };

    [JsonIgnore]
    public IReadOnlyList<int> Choices => ClapCounts;

    /// <summary>The word as it is said, without the marks between its syllables.</summary>
    [JsonIgnore]
    public string Word => Segmented.Replace("-", "");

    /// <summary>How many times the word is clapped: one clap for each syllable.</summary>
    [JsonIgnore]
    public int Claps => Segmented.Split('-').Length;

    [JsonIgnore]
    public string Expression => Word;

    public bool Accepts(int choice) => choice == Claps;

    public string Label(int choice) => choice.ToString();

    public string Spoken(int choice) => SpokenClaps[Math.Clamp(choice, 1, MostClaps) - 1];

    internal bool IsValid() =>
        !string.IsNullOrWhiteSpace(PictureId)
        && !string.IsNullOrWhiteSpace(Segmented)
        && Segmented.Split('-') is { Length: >= 1 and <= MostClaps } syllables
        && syllables.All(syllable => syllable.Length > 0);
}

internal sealed class ClapChallengeGenerator(int seed)
{
    /// <summary>
    /// The pictures of the syllable quiz whose claps no one disputes. The apple is left out: some clap "ja-bl-ko" and
    /// some "jab-ko", and a child must not be told it is wrong for either.
    /// </summary>
    internal static IReadOnlyList<SyllableWord> Words { get; } =
        Array.AsReadOnly(SyllableChallengeGenerator.Words.Where(word => word.Id != "apple").ToArray());

    /// <summary>
    /// One, two and three claps come equally often; four only once in ten, because only one picture has four
    /// syllables. Most words have two, so a word drawn at random would nearly always want two claps.
    /// </summary>
    private static readonly int[] ClapRound = { 1, 2, 3, 1, 2, 3, 1, 2, 3, 4 };

    private readonly Random random = new(seed);
    private readonly Queue<int> round = new();
    private readonly Dictionary<int, List<SyllableWord>> remaining = new();

    internal ClapChallenge Next()
    {
        if (round.Count == 0)
        {
            var next = ClapRound.ToArray();
            random.Shuffle(next);
            foreach (int claps in next)
                round.Enqueue(claps);
        }
        int wanted = round.Dequeue();
        if (!remaining.TryGetValue(wanted, out var words) || words.Count == 0)
            remaining[wanted] = words = Words.Where(word => Syllables(word) == wanted).ToList();
        int index = random.Next(words.Count);
        var word = words[index];
        words.RemoveAt(index);
        return new(word.Id, word.Segmented);
    }

    internal static int Syllables(SyllableWord word) => word.Segmented.Split('-').Length;
}
