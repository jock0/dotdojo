using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Exams.RecordExamAnswer;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Exams;

internal sealed class RecordExamAnswer : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // PUT: the answer to a question can be replaced until the end of the exam.
        app.MapPut("exams/{id:guid}/answers/{questionId}", async (Guid id, string questionId, Request request, ISender sender) =>
        {
            Result result = await sender.Send(new RecordExamAnswerCommand(id, questionId, request.SelectedKeys));

            return result.Match(Results.NoContent, ApiResults.Problem);
        })
        .WithTags(Tags.Exams);
    }

    internal sealed class Request
    {
        public IReadOnlyList<string> SelectedKeys { get; init; } = [];
    }
}
