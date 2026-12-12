using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Katas;

internal sealed class GetKata : IEndpoint
{
    internal const string RouteName = "GetKata";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("katas/{id:guid}", async (Guid id, ISender sender) =>
        {
            Result<KataResponse> result = await sender.Send(new GetKataQuery(id));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithName(RouteName)
        .WithTags(Tags.Katas);
    }
}
