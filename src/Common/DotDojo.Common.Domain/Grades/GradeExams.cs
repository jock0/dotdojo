namespace DotDojo.Common.Domain.Grades;

/// <summary>Les cinq examens de grade (ADR 0011), lus par Sessions (tirage, réussite) et Progression (préparation).</summary>
public static class GradeExams
{
    /// <summary>Un examen raté se repasse après ce délai.</summary>
    public static readonly TimeSpan RetakeDelay = TimeSpan.FromHours(24);

    /// <summary>Chaque niveau tiré d'une famille demande au moins ce multiple de questions publiées.</summary>
    public const int PoolMultiple = 2;

    /// <summary>Les grilles, de la jaune à la noire.</summary>
    public static IReadOnlyList<GradeExam> All { get; } =
    [
        new(Grade.Yellow, 20, [new(QuestionLevels.Junior, 70), new(QuestionLevels.Medior, 30)], 70, null, null),
        new(Grade.Green, 25, [new(QuestionLevels.Medior, 60), new(QuestionLevels.Junior, 40)], 75, null, null),
        new(Grade.Blue, 30, [new(QuestionLevels.Medior, 50), new(QuestionLevels.Senior, 50)], 75, null, null),
        new(Grade.Brown, 35, [new(QuestionLevels.Senior, 80), new(QuestionLevels.Expert, 20)], 80, null, null),
        new(Grade.Black, 40, [new(QuestionLevels.Senior, 50), new(QuestionLevels.Expert, 50)], 85, 70, 90)
    ];

    /// <summary>La grille d'un grade ; aucune pour la blanche.</summary>
    public static GradeExam? For(Grade grade) => All.FirstOrDefault(e => e.Grade == grade);

    /// <summary>Le grade suivant, ou null après la noire.</summary>
    public static Grade? Next(Grade current) => current == Grade.Black ? null : current + 1;

    /// <summary>
    /// Les niveaux qu'un kata compté propose à une ceinture (Mode Dojo) : ceux de l'examen visé et les niveaux
    /// inférieurs ; tous après la noire. Blanche et jaune : junior et medior ; verte : senior en plus ; bleue et
    /// au-delà : expert en plus.
    /// </summary>
    public static IReadOnlyList<string> KataLevels(Grade current)
    {
        int top = Next(current) is { } next
            ? For(next)!.Levels.Max(share => QuestionLevels.Points(share.Level))
            : QuestionLevels.Points(QuestionLevels.Expert);

        return [.. QuestionLevels.All.Where(level => QuestionLevels.Points(level) <= top)];
    }

    /// <summary>La ceinture à partir de laquelle un niveau s'ouvre aux katas comptés : blanche pour junior et medior.</summary>
    public static Grade UnlockedAt(string level) =>
        Enum.GetValues<Grade>().First(grade => KataLevels(grade).Contains(level));

    /// <summary>
    /// Ouvert : pour chaque famille et chaque niveau tirés, la banque publiée a au moins deux fois le nombre de questions
    /// tirées. <paramref name="published"/> compte les questions publiées par famille et niveau.
    /// </summary>
    public static bool IsOpen(GradeExam exam, Func<ThemeFamily, string, int> published)
    {
        ArgumentNullException.ThrowIfNull(exam);
        ArgumentNullException.ThrowIfNull(published);

        return exam.Slots().All(slot => published(slot.Family, slot.Level) >= PoolMultiple * slot.Count);
    }
}
