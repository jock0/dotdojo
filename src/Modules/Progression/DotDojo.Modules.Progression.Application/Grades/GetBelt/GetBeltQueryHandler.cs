using System.Data.Common;
using Dapper;
using DotDojo.Common.Application.Data;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Progression.Application.Grades.GetBelt;

/// <summary>One indexed read per page view (the sensei of every page): the grades passed, nothing else.</summary>
internal sealed class GetBeltQueryHandler(IDbConnectionFactory dbConnectionFactory)
    : IQueryHandler<GetBeltQuery, BeltResponse>
{
    public async Task<Result<BeltResponse>> Handle(GetBeltQuery request, CancellationToken cancellationToken)
    {
        const string sql =
            """
            SELECT grade
            FROM progression.grade_results
            WHERE learner_id = @LearnerId AND passed = 1;
            """;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        IEnumerable<string> passed = await connection.QueryAsync<string>(
            new CommandDefinition(sql, new { request.LearnerId }, cancellationToken: cancellationToken));

        Grade belt = passed.Select(Enum.Parse<Grade>).DefaultIfEmpty(Grade.White).Max();

        return new BeltResponse(belt.ToString());
    }
}
