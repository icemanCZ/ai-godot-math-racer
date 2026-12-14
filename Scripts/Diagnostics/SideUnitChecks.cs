using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using MathRacer.App;
using MathRacer.Quizzes;
using MathRacer.Saves;

namespace MathRacer.Diagnostics;

/// <summary>
/// The questions of left and right (<see cref="SideChallenge"/>) without a scene, run by <see cref="UnitChecks"/>: the
/// generator asks every kind of question on both sides equally often and always with one right answer, the middle of a
/// row is never the answer, a shoe or an arrow of the side asked lies on either side of the screen, the buttons never
/// say the side, a question survives a save and a damaged one is refused. The views of the captures are here too.
/// </summary>
internal static class SideUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Generated(check);
        Spoken(check);
        Saved(check);
    }

    /// <summary>A question of one kind for a view of the captures ("sides-row", "sides-back"), or null.</summary>
    internal static SideChallenge? View(string view) =>
        view switch
        {
            "sides-row" => new(SideTask.Row, false, 2, new[] { "cat", "dog", "fish", "car", "sun" }, false),
            "sides-pair" => new(SideTask.Pair, true, 0, new[] { "shoe-right", "shoe-left" }, false),
            "sides-glove" => new(SideTask.Pair, false, 0, new[] { "glove-left", "glove-right" }, false),
            "sides-turn" => new(
                SideTask.Turn,
                true,
                0,
                new[] { SideChallenge.TurnRight, SideChallenge.Straight, SideChallenge.TurnLeft },
                false
            ),
            "sides-front" => new(SideTask.Figure, true, 0, Array.Empty<string>(), false),
            "sides-back" => new(SideTask.Figure, true, 0, Array.Empty<string>(), true),
            _ => null,
        };

    private static void Generated(Action<bool, string> check)
    {
        var questions = new SideChallengeGenerator(53);
        var again = new SideChallengeGenerator(53);
        var asked = new Dictionary<(SideTask, bool), int>();
        var onScreen = new HashSet<(SideTask, bool, int)>();
        var things = new HashSet<string>();
        bool sound = true,
            same = true,
            middle = false;
        for (int i = 0; i < 1000; i++)
        {
            var q = questions.Next();
            same &= q.Expression == again.Next().Expression;
            sound &= q.IsValid() && q.Choices.Count(q.Accepts) == 1 && q.Choices.Contains(q.Answer);
            asked[(q.Task, q.Left)] = asked.GetValueOrDefault((q.Task, q.Left)) + 1;
            if (q.Task is SideTask.Pair or SideTask.Turn)
                onScreen.Add((q.Task, q.Left, q.Answer));
            if (q.Task == SideTask.Pair)
                things.Add(q.Thing);
            if (q.Task == SideTask.Row)
                middle |= 2 * q.Answer == q.Items.Count - 1;
            if (q.Task == SideTask.Figure)
                onScreen.Add((q.Task, q.Left, q.Back ? 1 : 0));
        }
        check(same, "SideChallengeGenerator: one seed asks the same questions every time");
        check(sound, "SideChallengeGenerator: 1000 questions are sound and have one right answer each");
        check(
            asked.Count == 8 && asked.Values.All(count => count == 125),
            "SideChallengeGenerator: every kind asks the left and the right equally often, in rounds of eight"
        );
        check(!middle, "SideChallengeGenerator: the middle picture of a row is never the answer");
        check(
            Enum.GetValues<SideTask>()
                .Where(task => task != SideTask.Row)
                .All(task =>
                    new[] { true, false }.All(left =>
                        onScreen.Count(seen => seen.Item1 == task && seen.Item2 == left) >= 2
                    )
                ),
            "SideChallengeGenerator: a shoe or an arrow of the side asked lies at more than one place, and the girl is "
                + "seen from the front and from the back"
        );
        check(things.SetEquals(SideChallenge.Things), "SideChallengeGenerator: pairs of shoes and of gloves are asked");
        check(
            QuizSession.RotationLength == 8 && QuizType.All.HasFlag(QuizType.Sides),
            "QuizSession: left and right is the eighth kind of question and is switched on in a new game"
        );
        check(
            new SideChallenge(SideTask.Row, true, 2, new[] { "cat", "dog", "fish", "car" }, false).Answer == 1
                && new SideChallenge(SideTask.Row, false, 1, new[] { "cat", "dog", "fish" }, false).Answer == 2
                && new SideChallenge(SideTask.Pair, true, 0, new[] { "shoe-right", "shoe-left" }, false).Answer == 1
                && new SideChallenge(SideTask.Figure, false, 0, Array.Empty<string>(), true).Answer == 1,
            "SideChallenge: the second from the left, the first from the right, the left shoe and the right hand"
        );
    }

    private static void Spoken(Action<bool, string> check)
    {
        var questions = new SideChallengeGenerator(7);
        bool asked = true,
            silent = true;
        for (int i = 0; i < 200; i++)
        {
            var q = questions.Next();
            string question = SideTexts.Question(q);
            asked &=
                question.Length > 0
                && (q.Task == SideTask.Figure || question.Contains(q.Left ? "lev" : "prav"))
                && SideTexts.Missed(q).EndsWith(question)
                && SideTexts.Asked("Bára", q).EndsWith(question);
            if (q.Task != SideTask.Figure)
                silent &= q.Choices.All(choice =>
                    SideTexts.Choice(q, choice) is { Length: > 0 } label
                    && !label.Contains("lev")
                    && !label.Contains("prav")
                );
        }
        check(asked, "SideTexts: the voice asks for the side of the answer and says it again after a wrong answer");
        check(silent, "SideTexts: a picture to tap never says on which side it lies");
    }

    private static void Saved(Action<bool, string> check)
    {
        var rule = SaveRules.All.First(rule => rule.Name == "quiz and bandits").Invalid;
        bool Refused(SideChallenge question)
        {
            var data = new SaveData();
            data.Quiz.Challenge = question;
            return rule(JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(data))!);
        }
        var questions = new SideChallengeGenerator(11);
        bool kept = true;
        for (int i = 0; i < 64; i++)
        {
            var q = questions.Next();
            var data = new SaveData();
            data.Quiz.Challenge = q;
            var back = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(data))!;
            kept &=
                back.Quiz.Challenge is SideChallenge loaded
                && loaded.Expression == q.Expression
                && loaded.Answer == q.Answer
                && !rule(back);
        }
        check(!rule(new SaveData()), "SaveRules: a save without an open question keeps the rule of the quiz");
        check(kept, "SaveRules: a question of left and right survives a save and is accepted");
        var none = Array.Empty<string>();
        check(
            Refused(new(SideTask.Row, true, 2, new[] { "cat", "dog", "fish" }, false)),
            "SaveRules: a row of three asked for its middle picture is refused"
        );
        check(
            Refused(new(SideTask.Row, true, 1, new[] { "cat", "dog", "pencil" }, false)),
            "SaveRules: a row with the pencil, the sign of the right, is refused"
        );
        check(
            Refused(new(SideTask.Row, true, 1, new[] { "cat", "cat", "dog" }, false)),
            "SaveRules: a row with a picture twice is refused"
        );
        check(
            Refused(new(SideTask.Pair, true, 0, new[] { "shoe-left", "shoe-left" }, false)),
            "SaveRules: a pair of two left shoes is refused"
        );
        check(
            Refused(new(SideTask.Pair, true, 0, new[] { "shoe-left", "glove-right" }, false)),
            "SaveRules: a pair of a shoe and a glove is refused"
        );
        check(
            Refused(new(SideTask.Turn, true, 0, new[] { "left", "right", "right" }, false)),
            "SaveRules: signs without the one straight on are refused"
        );
        check(
            Refused(new(SideTask.Figure, true, 0, new[] { "cat" }, false)),
            "SaveRules: a girl with a picture is refused"
        );
        check(Refused(new((SideTask)9, true, 0, none, false)), "SaveRules: a kind of question that does not exist");
        check(Refused(new(SideTask.Turn, true, 0, null!, false)), "SaveRules: signs without their list are refused");
    }
}
