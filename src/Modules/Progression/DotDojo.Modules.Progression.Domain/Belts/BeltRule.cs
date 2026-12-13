namespace DotDojo.Modules.Progression.Domain.Belts;

/// <summary>
/// La ceinture d'un thème (ADR 0010) : la part des points du thème maîtrisés, une question comptant ses points quand
/// sa dernière réponse est juste. Rejouer la même question ne fait pas monter ; une erreur récente fait redescendre.
/// </summary>
public static class BeltRule
{
    private static readonly (Belt Belt, int Percent)[] Thresholds =
    [
        (Belt.Black, 90),
        (Belt.Brown, 75),
        (Belt.Blue, 60),
        (Belt.Green, 40),
        (Belt.Yellow, 20)
    ];

    /// <summary>La part des points maîtrisés, en pour cent arrondis vers le bas ; 0 pour un thème vide.</summary>
    public static int MasteredPercent(int masteredPoints, int totalPoints) =>
        totalPoints <= 0 ? 0 : masteredPoints * 100 / totalPoints;

    /// <summary>
    /// La ceinture : le seuil le plus haut atteint. La noire demande en plus une question senior ou expert maîtrisée,
    /// sinon le thème s'arrête à la marron.
    /// </summary>
    public static Belt For(int masteredPoints, int totalPoints, bool advancedMastered)
    {
        int percent = MasteredPercent(masteredPoints, totalPoints);

        foreach ((Belt belt, int threshold) in Thresholds)
        {
            if (percent >= threshold && (belt != Belt.Black || advancedMastered))
            {
                return belt;
            }
        }

        return Belt.White;
    }
}
