using DotDojo.Common.Application.Clock;
using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Questions.Presentation.Widget;

internal sealed class GetQuestionOfTheDay : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // Read-only and public: other sites call it, through the CORS, cache and rate limits of the host.
        app.MapGet("widget/question-of-the-day", async (string? lang, IDateTimeProvider clock, ISender sender) =>
        {
            string language = lang == "en" ? "en" : "fr";
            Result<QuestionOfTheDayResponse> result =
                await sender.Send(new GetQuestionOfTheDayQuery(DateOnly.FromDateTime(clock.UtcNow)));

            return result.Match(q => Results.Ok(ToResponse(q, language)), ApiResults.Problem);
        })
        .RequireCors(EndpointPolicies.PublicWidget)
        .RequireRateLimiting(EndpointPolicies.PublicWidget)
        .CacheOutput(EndpointPolicies.PublicWidget)
        .WithTags(Tags.Widget);
    }

    // One language per answer: a widget shows one, and its script stays small.
    private static Response ToResponse(QuestionOfTheDayResponse question, string language) =>
        new(
            question.Day,
            question.Id,
            question.ThemeCode,
            question.Level,
            question.HasSeveralAnswers,
            language,
            question.Statement.In(language),
            [.. question.Options.Select(o => new OptionResponse(o.Key, o.Text.In(language)))],
            question.CorrectKeys,
            question.Explanation.In(language));

    internal sealed record Response(
        DateOnly Day,
        string Id,
        string ThemeCode,
        string Level,
        bool HasSeveralAnswers,
        string Language,
        string Statement,
        IReadOnlyList<OptionResponse> Options,
        IReadOnlyList<string> CorrectKeys,
        string Explanation);

    internal sealed record OptionResponse(string Key, string Text);
}
