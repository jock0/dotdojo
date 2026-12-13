using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Progression.Application.Grades.GetBelt;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Progression.Presentation.Grades;

/// <summary>La ceinture d'un apprenant, lue par wwwroot/sensei.js sur chaque page ; blanche pour un inconnu.</summary>
internal sealed class GetBelt : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("learners/{learnerId:guid}/belt", async (Guid learnerId, ISender sender) =>
        {
            Result<BeltResponse> result = await sender.Send(new GetBeltQuery(learnerId));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithTags(Tags.Progress);
    }
}
