using DotDojo.Common.Domain;
using MediatR;

namespace DotDojo.Common.Application.Messaging;

/// <summary>Une action qui change l'état de l'application et ne renvoie qu'un succès ou une erreur.</summary>
public interface ICommand : IRequest<Result>, IBaseCommand;

/// <summary>
/// Une action qui change l'état de l'application et renvoie une valeur, par exemple l'identifiant créé.
/// </summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>>, IBaseCommand;

/// <summary>
/// Marque toutes les commandes, avec ou sans valeur de retour, pour les comportements communs comme la validation.
/// </summary>
public interface IBaseCommand;
