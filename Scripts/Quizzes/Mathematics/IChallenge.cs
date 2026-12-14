using System.Collections.Generic;
using System.Text.Json.Serialization;
using MathRacer.Tasks;

namespace MathRacer.Quizzes;

/// <summary>An open question. Saves store it with a "$type" tag naming the concrete question kind.</summary>
[JsonPolymorphic]
[JsonDerivedType(typeof(MathChallenge), "math")]
[JsonDerivedType(typeof(LetterChallenge), "letters")]
[JsonDerivedType(typeof(SyllableChallenge), "syllables")]
[JsonDerivedType(typeof(ReadingChallenge), "reading")]
[JsonDerivedType(typeof(DeliveryChallenge), "delivery")]
[JsonDerivedType(typeof(LoadChallenge), "load")]
[JsonDerivedType(typeof(CompareChallenge), "compare")]
[JsonDerivedType(typeof(SequenceChallenge), "sequence")]
[JsonDerivedType(typeof(ClapChallenge), "claps")]
[JsonDerivedType(typeof(SideChallenge), "sides")]
public interface IChallenge
{
    bool Accepts(int choice);
    IReadOnlyList<int> Choices { get; }
    string Expression { get; }
}
