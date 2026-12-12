using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Exams.GetExam;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Exams;

internal sealed class GetExam : IEndpoint
{
    internal const string RouteName = "GetExam";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("exams/{id:guid}", async (Guid id, ISender sender) =>
        {
            Result<ExamResponse> result = await sender.Send(new GetExamQuery(id));

            return result.Match(Results.Ok, ApiResults.Problem);
        })
        .WithName(RouteName)
        .WithTags(Tags.Exams);
    }
}
