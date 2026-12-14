namespace DotDojo.Common.Domain.Grades;

/// <summary>
/// La préparation au prochain grade (ADR 0011) : par famille, le taux de réussite des dernières réponses aux niveaux de
/// l'examen, puis la moyenne pondérée par les poids des familles. Lue par Progression (le calcul) et par la page des
/// règles (l'explication), pour qu'elles ne divergent jamais.
/// </summary>
public static class GradeReadiness
{
    /// <summary>Les dernières réponses d'une famille qui font sa préparation.</summary>
    public const int Window = 20;

    /// <summary>En dessous de ce nombre de réponses, une famille compte 0 % : la mesure ne dirait rien.</summary>
    public const int MinimumAnswers = 5;

    /// <summary>La note d'une famille en pour cent, arrondie vers le bas ; 0 sous le minimum de réponses.</summary>
    public static int FamilyPercent(int correct, int answers) =>
        answers < MinimumAnswers ? 0 : correct * 100 / answers;

    /// <summary>La préparation : la somme des notes pondérées par les poids des familles, sur 100, arrondie vers le bas.</summary>
    public static int Of(Func<ThemeFamily, int> familyPercent)
    {
        ArgumentNullException.ThrowIfNull(familyPercent);
        return ThemeFamilies.All.Sum(family => ThemeFamilies.Weight(family) * familyPercent(family)) / 100;
    }
}
