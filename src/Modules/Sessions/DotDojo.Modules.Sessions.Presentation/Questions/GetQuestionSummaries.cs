using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Questions.GetQuestionSummaries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Questions;

internal sealed class GetQuestionSummaries : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // GET questions/summaries?ids=dotnet.efcore-0001&ids=scrum.events-0004
        app.MapGet("questions/summaries", async (string[] ids, ISender sender) =>
        {
            Result<IReadOnlyList<QuestionSummaryResponse>> result =
                await sender.Send(new GetQuestionSummariesQuery(ids));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithTags(Tags.Questions);
    }
}
