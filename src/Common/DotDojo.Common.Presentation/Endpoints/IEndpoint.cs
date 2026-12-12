using Microsoft.AspNetCore.Routing;

namespace DotDojo.Common.Presentation.Endpoints;

/// <summary>Un point d'entrée HTTP de l'API ; chaque module déclare les siens.</summary>
public interface IEndpoint
{
    /// <summary>Déclare la route, la méthode HTTP et le gestionnaire de l'endpoint.</summary>
    void MapEndpoint(IEndpointRouteBuilder app);
}
