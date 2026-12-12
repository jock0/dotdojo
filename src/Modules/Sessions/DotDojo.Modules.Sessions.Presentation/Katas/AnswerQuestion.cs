using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Katas.AnswerQuestion;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Katas;

internal sealed class AnswerQuestion : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("katas/{id:guid}/answers", async (Guid id, Request request, ISender sender) =>
        {
            Result<AnswerResponse> result = await sender.Send(
                new AnswerQuestionCommand(id, request.QuestionId, request.SelectedKeys));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithTags(Tags.Katas);
    }

    internal sealed class Request
    {
        public string QuestionId { get; init; } = string.Empty;

        public IReadOnlyList<string> SelectedKeys { get; init; } = [];
    }
}
