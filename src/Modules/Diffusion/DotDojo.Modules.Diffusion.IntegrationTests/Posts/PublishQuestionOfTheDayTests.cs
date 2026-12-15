using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.IntegrationTests.Abstractions;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace DotDojo.Modules.Diffusion.IntegrationTests.Posts;

[Collection(nameof(IntegrationTestCollection))]
public sealed class PublishQuestionOfTheDayTests(IntegrationTestWebAppFactory factory) : IAsyncLifetime
{
    private static readonly Uri Site = new("https://dotdojo.maconsult.ltd");

    // Each test takes its own day: the rows of the others never get in the way.
    private static int _nextDay;

    private readonly DateOnly _day = new DateOnly(2027, 1, 1).AddDays(Interlocked.Increment(ref _nextDay));

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ARunStartedTwiceTheSameDay_Should_KeepOneRow_AndPostOnce()
    {
        int cardsBefore = factory.Cards.Calls;

        Result<PublishOutcome> first = await SendAsync();
        Result<PublishOutcome> second = await SendAsync();

        first.Value.Should().Be(PublishOutcome.DryRun);
        second.Value.Should().Be(PublishOutcome.AlreadyHandled);
        (factory.Cards.Calls - cardsBefore).Should().Be(1, "the second run neither draws nor posts");

        List<DiffusionPost> rows = await RowsAsync();
        rows.Should().ContainSingle().Which.Status.Should().Be(PostStatus.DryRun);
        Directory.GetFiles(factory.DryRunFolder, $"dotdojo-linkedin-{_day:yyyy-MM-dd}-*.png").Should().ContainSingle();
    }

    [Fact]
    public async Task TwoConcurrentRuns_Should_KeepOneRow_AndPostOnce()
    {
        Result<PublishOutcome>[] results = await Task.WhenAll(SendAsync(), SendAsync(), SendAsync());

        results.Select(r => r.Value).Should().ContainSingle(outcome => outcome == PublishOutcome.DryRun);
        results.Select(r => r.Value).Where(outcome => outcome != PublishOutcome.DryRun)
            .Should().AllBeEquivalentTo(PublishOutcome.AlreadyHandled);
        (await RowsAsync()).Should().ContainSingle();
    }

    [Fact]
    public async Task TheUniqueIndex_Should_RefuseASecondRow_ForTheSameDayAndChannel()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();
        DateTime now = DateTime.UtcNow;

        db.Add(DiffusionPost.Plan(_day, Channels.LinkedIn, "fr", now));
        await db.SaveChangesAsync();
        db.Add(DiffusionPost.Plan(_day, Channels.LinkedIn, "en", now));

        Func<Task> second = () => db.SaveChangesAsync();

        await second.Should().ThrowAsync<PostAlreadyExistsException>();
        (await RowsAsync()).Should().ContainSingle();
    }

    [Fact]
    public async Task TheDryRun_Should_WriteTheEscapedPost_AndTheImage()
    {
        await SendAsync();

        string request = await File.ReadAllTextAsync(Path.Combine(factory.DryRunFolder, $"dotdojo-linkedin-{_day:yyyy-MM-dd}-fr-paysage.json"));
        byte[] image = await File.ReadAllBytesAsync(Path.Combine(factory.DryRunFolder, $"dotdojo-linkedin-{_day:yyyy-MM-dd}-fr-paysage.png"));

        // The commentary as JSON holds C\# (escaped) and the hashtag template; a backslash is doubled in JSON.
        request.Should().Contain(@"Question du jour .NET · C\\# · Senior.")
            .And.Contain(@"{hashtag|\\#|dotnet}")
            .And.Contain("https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin");
        image.Should().Equal(137, 80, 78, 71);
    }

    [Fact]
    public async Task ByDefault_Diffusion_Should_BeOff_SoTheJobIsNotScheduled()
    {
        ISchedulerFactory schedulers = factory.Services.GetRequiredService<ISchedulerFactory>();
        IScheduler scheduler = await schedulers.GetScheduler();

        IJobDetail? job = await scheduler.GetJobDetail(new JobKey(ConfigurePublishQuestionOfTheDayJob.JobName));

        job.Should().BeNull("Diffusion:LinkedIn:Enabled is false by default");
    }

    private async Task<Result<PublishOutcome>> SendAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        return await sender.Send(new PublishQuestionOfTheDayCommand(_day, "fr", Site, DryRun: true));
    }

    private async Task<List<DiffusionPost>> RowsAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        DiffusionDbContext db = scope.ServiceProvider.GetRequiredService<DiffusionDbContext>();

        return await db.Posts.AsNoTracking().Where(p => p.QuestionDay == _day).ToListAsync();
    }
}
