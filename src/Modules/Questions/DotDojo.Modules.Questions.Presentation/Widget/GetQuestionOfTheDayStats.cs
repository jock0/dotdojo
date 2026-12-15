using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Questions.Application.Answers.GetQuestionOfTheDayStats;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Questions.Presentation.Widget;

internal sealed class GetQuestionOfTheDayStats : IEndpoint
{
    private const int DefaultDays = 7;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // The totals of the anonymous counter, without the detail of today's answers by option: that one comes back to
        // whoever answers. The query keeps them five minutes in the cache the page reads too, emptied by a new answer;
        // no output cache here, which would be a second copy.
        app.MapGet("widget/stats", async (int? days, ISender sender, CancellationToken cancellationToken) =>
        {
            Result<QuestionOfTheDayStatsResponse> result = await sender.Send(
                new GetQuestionOfTheDayStatsQuery(Math.Clamp(days ?? DefaultDays, 1, GetQuestionOfTheDayStatsQuery.MaxDays)),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireCors(EndpointPolicies.PublicWidget)
        .RequireRateLimiting(EndpointPolicies.PublicWidget)
        .WithTags(Tags.Widget);
    }
}
