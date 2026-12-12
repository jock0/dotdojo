using DotDojo.Common.Domain;
using MediatR;

namespace DotDojo.Common.Application.Messaging;

/// <summary>Exécute une lecture et renvoie sa réponse.</summary>
public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>;
