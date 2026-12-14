using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Katas.StartKata;

/// <summary>
/// Démarre un kata de <paramref name="QuestionCount"/> questions tirées au hasard dans un thème, d'un seul niveau si
/// <paramref name="Level"/> est donné, rattaché à l'identifiant anonyme du navigateur s'il est fourni. Avec un
/// identifiant, le kata compte (Mode Dojo) et ne tire que dans les niveaux ouverts à la ceinture de l'apprenant ;
/// sans identifiant, rien n'est compté et tous les niveaux sont ouverts (mode libre, ADR 0011).
/// </summary>
public sealed record StartKataCommand(
    string ThemeCode,
    int QuestionCount,
    Guid? LearnerId = null,
    string? Level = null)
    : ICommand<Guid>;
