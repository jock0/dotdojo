using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Katas.StartReviewKata;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Katas;

internal sealed class StartReviewKata : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("katas/{id:guid}/review", async (Guid id, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new StartReviewKataCommand(id));

            return result.Match(
                reviewId => Results.CreatedAtRoute(GetKata.RouteName, new { id = reviewId }, new { id = reviewId }),
                ApiResults.Problem);
        })
        .WithTags(Tags.Katas);
    }
}
