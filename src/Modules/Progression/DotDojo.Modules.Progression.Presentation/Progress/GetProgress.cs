using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Progression.Application.Progress.GetProgress;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Progression.Presentation.Progress;

internal sealed class GetProgress : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("learners/{learnerId:guid}/progress", async (Guid learnerId, ISender sender) =>
        {
            Result<ProgressResponse> result = await sender.Send(new GetProgressQuery(learnerId));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithTags(Tags.Progress);
    }
}
