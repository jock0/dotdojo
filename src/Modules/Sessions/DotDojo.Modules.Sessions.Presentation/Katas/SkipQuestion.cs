using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Katas.SkipQuestion;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Katas;

internal sealed class SkipQuestion : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("katas/{id:guid}/skips", async (Guid id, Request request, ISender sender) =>
        {
            Result result = await sender.Send(new SkipQuestionCommand(id, request.QuestionId));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .WithTags(Tags.Katas);
    }

    internal sealed class Request
    {
        public string QuestionId { get; init; } = string.Empty;
    }
}
