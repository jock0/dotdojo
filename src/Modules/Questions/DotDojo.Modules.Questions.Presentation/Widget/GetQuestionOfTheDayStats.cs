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
        // The totals of the anonymous counter, without the detail of today's answers: that one comes back to whoever
        // answers. Cached for five minutes, emptied by a new answer.
        app.MapGet("widget/stats", async (int? days, ISender sender, CancellationToken cancellationToken) =>
        {
            Result<QuestionOfTheDayStatsResponse> result = await sender.Send(
                new GetQuestionOfTheDayStatsQuery(Math.Clamp(days ?? DefaultDays, 1, GetQuestionOfTheDayStatsQuery.MaxDays)),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireCors(EndpointPolicies.PublicWidget)
        .RequireRateLimiting(EndpointPolicies.PublicWidget)
        .CacheOutput(EndpointPolicies.PublicWidgetStats)
        .WithTags(Tags.Widget);
    }
}
