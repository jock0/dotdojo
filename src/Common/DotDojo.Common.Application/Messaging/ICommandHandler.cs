using DotDojo.Common.Domain;
using MediatR;

namespace DotDojo.Common.Application.Messaging;

/// <summary>Exécute une commande sans valeur de retour.</summary>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, Result>
    where TCommand : ICommand;

/// <summary>Exécute une commande et renvoie sa valeur.</summary>
public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, Result<TResponse>>
    where TCommand : ICommand<TResponse>;
