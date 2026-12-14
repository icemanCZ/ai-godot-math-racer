using System;

namespace MathRacer.Quizzes;

/// <summary>The kinds of question the game asks; a save and the garage switch them on and off.</summary>
[Flags]
public enum QuizType
{
    None = 0,
    Math = 1,
    Letters = 2,
    Syllables = 4,
    Reading = 8,

    /// <summary>Comparing two numbers with &lt;, = and &gt;.</summary>
    Compare = 16,

    /// <summary>Filling in the missing numbers of a row that goes up or down by one or two.</summary>
    Sequence = 32,

    /// <summary>Clapping a word that a voice says: one clap for each syllable, without reading.</summary>
    Claps = 64,

    /// <summary>Telling left from right: the heart is the left and the pencil the right, without reading.</summary>
    Sides = 128,
    All = Math | Letters | Syllables | Reading | Compare | Sequence | Claps | Sides,
}
