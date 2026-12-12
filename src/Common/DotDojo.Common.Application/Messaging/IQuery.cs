using DotDojo.Common.Domain;
using MediatR;

namespace DotDojo.Common.Application.Messaging;

/// <summary>Une lecture : elle renvoie une réponse et ne change rien.</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
