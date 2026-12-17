using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quartz;
using Xunit.Abstractions;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Posts;

/// <summary>
/// The whole chain of a scheduled post, in dry run: the bank of the repository is imported, Quartz runs the real job,
/// the engine of the site draws the image of the question of the day, and the dry run logs the request, writes the
/// image and the request, and records the day. Nothing reaches LinkedIn. The test writes what it saw to its output.
/// </summary>
[Collection(nameof(ScheduledDryRunCollection))]
public sealed class ScheduledDryRunTests(ScheduledDryRunWebAppFactory factory, ITestOutputHelper output)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];

    [Fact]
    public async Task TheJobTriggeredByQuartz_Should_RehearseThePostOfTheQuestionOfTheDay_WithoutCallingLinkedIn()
    {
        await ImportTheBankAsync();
        int firstLogLine = CapturedLog.Lines.Count;
        var day = DateOnly.FromDateTime(ScheduledDryRunWebAppFactory.Now);

        IScheduler scheduler = await factory.Services.GetRequiredService<ISchedulerFactory>().GetScheduler();
        var job = new JobKey(ConfigurePublishQuestionOfTheDayJob.JobName);
        (await scheduler.GetJobDetail(job)).Should().NotBeNull("Enabled=true schedules the job");
        await scheduler.TriggerJob(job);

        string row = await WaitForRowAsync(day);

        string[] runLog = [.. CapturedLog.Lines.Skip(firstLogLine)];
        string dryRunLine = runLog.Should().ContainSingle(line => line.Contains("LinkedIn dry run for", StringComparison.Ordinal)).Subject;
        string[] files = Directory.GetFiles(factory.DryRunFolder, $"dotdojo-linkedin-{day:yyyy-MM-dd}-fr-*");

        output.WriteLine("== diffusion.posts");
        output.WriteLine(row);
        output.WriteLine("== files");
        foreach (string file in files.Order(StringComparer.Ordinal))
        {
            output.WriteLine($"{file} ({new FileInfo(file).Length} bytes)");
        }

        output.WriteLine("== log of the run");
        foreach (string line in runLog)
        {
            output.WriteLine(line);
        }

        row.Should().Contain("status=DryRun").And.Contain("channel=linkedin").And.Contain("post_urn=NULL");
        files.Should().HaveCount(2, "one image, one request");

        string png = files.Single(file => file.EndsWith(".png", StringComparison.Ordinal));
        (await File.ReadAllBytesAsync(png)).Take(PngSignature.Length).Should().Equal(PngSignature);

        string request = await File.ReadAllTextAsync(files.Single(file => file.EndsWith(".json", StringComparison.Ordinal)));
        using var body = JsonDocument.Parse(request);
        body.RootElement.GetProperty("visibility").GetString().Should().Be("PUBLIC");
        body.RootElement.GetProperty("lifecycleState").GetString().Should().Be("PUBLISHED");
        body.RootElement.GetProperty("commentary").GetString().Should()
            .StartWith("Question du jour ")
            .And.Contain("https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin");

        dryRunLine.Should().Contain("nothing sent").And.Contain("LinkedIn-Version").And.NotContain("Bearer");
        string outcome = string.Create(CultureInfo.InvariantCulture, $"LinkedIn post of {day}: DryRun");
        runLog.Should().Contain(line => line.Contains(outcome, StringComparison.Ordinal));
        factory.OAuth.Calls.Should().BeEmpty();
        factory.Api.Calls.Should().BeEmpty();
    }

    private async Task ImportTheBankAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        Result<ImportQuestionsReport> import = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new ImportQuestionsCommand(ContentFolder()));

        import.IsSuccess.Should().BeTrue();
        import.Value.Created.Should().BePositive();
    }

    /// <summary>The row of the day, read with plain SQL once the job has written it; empty if it never comes.</summary>
    private async Task<string> WaitForRowAsync(DateOnly day)
    {
        DateTime deadline = DateTime.UtcNow + Timeout;
        while (true)
        {
            string row = await ReadRowAsync(day);
            if (row.Contains("status=DryRun", StringComparison.Ordinal) || DateTime.UtcNow > deadline)
            {
                return row;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200));
        }
    }

    private async Task<string> ReadRowAsync(DateOnly day)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();
        DbConnection connection = db.Database.GetDbConnection();
        await connection.OpenAsync();

        await using DbCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, question_day, channel, language, status, post_urn, created_on_utc, updated_on_utc, error " +
            "FROM diffusion.posts WHERE question_day = @day";
        DbParameter parameter = command.CreateParameter();
        parameter.ParameterName = "@day";
        parameter.Value = day.ToDateTime(TimeOnly.MinValue);
        command.Parameters.Add(parameter);

        await using DbDataReader reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return string.Empty;
        }

        return string.Join(
            ", ",
            Enumerable.Range(0, reader.FieldCount).Select(i => string.Create(
                CultureInfo.InvariantCulture,
                $"{reader.GetName(i)}={(reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture))}")));
    }

    private static string ContentFolder()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(
            folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder"),
            "content",
            "questions");
    }
}
