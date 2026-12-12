using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Exams.CloseExpiredExams;

/// <summary>
/// Termine les examens dont l'heure est passée sans que personne ne les ait terminés (onglet fermé) ; renvoie leur
/// nombre. Lancée à intervalle régulier par l'ordonnanceur.
/// </summary>
public sealed record CloseExpiredExamsCommand : ICommand<int>;
