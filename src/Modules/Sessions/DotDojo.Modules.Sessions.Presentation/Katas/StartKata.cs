using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Katas.StartKata;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Katas;

internal sealed class StartKata : IEndpoint
{
    private const int DefaultQuestionCount = 10;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("katas", async (Request request, HttpContext context, ISender sender) =>
        {
            // In free mode the kata is played without the learner id: nothing is counted, every level is open.
            Result<Guid> result = await sender.Send(
                new StartKataCommand(
                    request.ThemeCode,
                    request.QuestionCount ?? DefaultQuestionCount,
                    FreeMode.IsOn(context) ? null : request.LearnerId,
                    request.Level));

            // The Location header comes from the route of GetKata, wherever the API is mounted (/api).
            return result.Match(
                id => Results.CreatedAtRoute(GetKata.RouteName, new { id }, new { id }),
                ApiResults.Problem);
        })
        .WithTags(Tags.Katas);
    }

    internal sealed class Request
    {
        public string ThemeCode { get; init; } = string.Empty;

        public int? QuestionCount { get; init; }

        public Guid? LearnerId { get; init; }

        public string? Level { get; init; }
    }
}
