using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Exams.StartExam;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Exams;

internal sealed class StartExam : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("exams", async (Request request, ISender sender) =>
        {
            Result<Guid> result = await sender.Send(new StartExamCommand(
                request.ThemeCode,
                request.LearnerId,
                request.Level,
                request.QuestionCount ?? StartExamCommand.DefaultQuestionCount,
                request.DurationInMinutes ?? StartExamCommand.DefaultDurationInMinutes));

            return result.Match(
                id => Results.CreatedAtRoute(GetExam.RouteName, new { id }, new { id }),
                ApiResults.Problem);
        })
        .WithTags(Tags.Exams);
    }

    internal sealed class Request
    {
        public string ThemeCode { get; init; } = string.Empty;

        public Guid? LearnerId { get; init; }

        public string? Level { get; init; }

        public int? QuestionCount { get; init; }

        public int? DurationInMinutes { get; init; }
    }
}
