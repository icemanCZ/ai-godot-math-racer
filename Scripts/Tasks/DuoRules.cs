using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The rules of the ants' lessons for two (<c>docs/DUO_PLAN.md</c>) without a scene, so that <c>unit-checks</c> can try
/// them: whether the numbers the two cars stand on answer a round, what the other car still needs, and whether the cars
/// hold the log between them.
/// </summary>
internal static class DuoRules
{
    /// <summary>
    /// Whether Tik standing on <paramref name="tik"/> and Tak on <paramref name="tak"/> answer <paramref name="task"/>.
    /// The free play takes every pair.
    /// </summary>
    public static bool Right(DuoLessonKind kind, DuoTask task, int tik, int tak) =>
        kind switch
        {
            DuoLessonKind.Together or DuoLessonKind.Same => tik == task.Target && tak == task.Target,
            DuoLessonKind.Five or DuoLessonKind.Ten => tik + tak == task.Target,
            DuoLessonKind.More => tak - tik == task.Target,
            DuoLessonKind.Free => true,
            _ => false,
        };

    /// <summary>
    /// The number the other car needs once one has chosen <paramref name="chosen"/>, or null when none of the grid
    /// answers (a sum smaller than the chosen number, or a difference that leaves the grid).
    /// </summary>
    public static int? Needed(DuoLessonKind kind, DuoTask task, bool tikChose, int chosen)
    {
        int? needed = kind switch
        {
            DuoLessonKind.Together or DuoLessonKind.Same => task.Target,
            DuoLessonKind.Five or DuoLessonKind.Ten => task.Target - chosen,
            DuoLessonKind.More => tikChose ? chosen + task.Target : chosen - task.Target,
            _ => null,
        };
        return needed is >= 0 and < DuoPlans.Numbers ? needed : null;
    }

    /// <summary>Whether two cars <paramref name="apart"/> metres from each other hold the log between them.</summary>
    public static bool Holds(float apart, bool wide) =>
        wide
            ? apart >= DuoPlans.WideMin && apart <= DuoPlans.WideMax
            : apart >= DuoPlans.LogMin && apart <= DuoPlans.LogMax;
}
