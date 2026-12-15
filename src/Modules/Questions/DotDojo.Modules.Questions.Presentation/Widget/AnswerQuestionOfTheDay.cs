using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Questions.Application.Answers.AnswerQuestionOfTheDay;
using DotDojo.Modules.Questions.Domain.Answers;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace DotDojo.Modules.Questions.Presentation.Widget;

internal sealed class AnswerQuestionOfTheDay : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // The anonymous counter: the page and the widget call it once the visitor has answered. Only the day, the
        // question, the option, the source and the verdict are kept; the address of the call reaches the in-memory rate
        // limit of the host, nothing else, and is never logged.
        app.MapPost("widget/answer", async (
            Request request,
            HttpContext context,
            IOptions<WidgetOptions> options,
            ISender sender,
            IOutputCacheStore cache,
            CancellationToken cancellationToken) =>
        {
            string origin = context.Request.Headers.Origin.ToString();
            AnswerSource source = AnswerSources.Resolve(
                origin.Length == 0 ? null : origin,
                context.Request.Host.Value ?? string.Empty,
                request.Source,
                options.Value.AllowedOrigins);

            Result<QuestionOfTheDayTallyResponse> result = await sender.Send(
                new AnswerQuestionOfTheDayCommand(request.Date, request.QuestionId, request.Option, source),
                cancellationToken);

            if (result.IsSuccess)
            {
                // The totals of the page are cached for five minutes; a new answer makes them stale at once.
                await cache.EvictByTagAsync(EndpointPolicies.PublicWidgetStatsTag, cancellationToken);
            }

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .RequireCors(EndpointPolicies.PublicWidget)
        .RequireRateLimiting(EndpointPolicies.PublicWidgetAnswer)
        .WithTags(Tags.Widget);
    }

    internal sealed class Request
    {
        public string QuestionId { get; init; } = string.Empty;

        public DateOnly Date { get; init; }

        public string? Option { get; init; }

        // The ?src= of the DotDojo page; ignored for a call from another site, which is named by its Origin.
        public string? Source { get; init; }
    }
}
