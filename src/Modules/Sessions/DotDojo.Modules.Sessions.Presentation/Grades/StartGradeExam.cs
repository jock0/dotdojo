using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Common.Presentation.Results;
using DotDojo.Modules.Sessions.Application.Grades.StartGradeExam;
using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Presentation.Exams;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DotDojo.Modules.Sessions.Presentation.Grades;

/// <summary>Démarre un examen de grade ; il se joue ensuite par les routes des examens (exams/{id}).</summary>
internal sealed class StartGradeExam : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("grade-exams", async (Request request, HttpContext context, ISender sender) =>
        {
            if (FreeMode.IsOn(context))
            {
                return ApiResults.Problem(Result.Failure(GradeErrors.FreeMode));
            }

            if (!Enum.TryParse(request.Grade, ignoreCase: true, out Grade grade) || !Enum.IsDefined(grade))
            {
                return ApiResults.Problem(Result.Failure(Error.Problem(
                    "Grades.Unknown",
                    $"'{request.Grade}' is not a belt: Yellow, Green, Blue, Brown or Black")));
            }

            Result<Guid> result = await sender.Send(new StartGradeExamCommand(request.LearnerId, grade));

            return result.Match(
                id => Results.CreatedAtRoute(GetExam.RouteName, new { id }, new { id }),
                ApiResults.Problem);
        })
        .WithTags(Tags.Grades);
    }

    internal sealed class Request
    {
        public Guid? LearnerId { get; init; }

        public string Grade { get; init; } = string.Empty;
    }
}
