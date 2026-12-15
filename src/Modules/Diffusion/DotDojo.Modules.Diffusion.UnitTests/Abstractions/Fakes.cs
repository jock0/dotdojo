using System.Reflection;
using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.UnitTests.Abstractions;

internal sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; } = utcNow;
}

/// <summary>A clock a test moves forward.</summary>
internal sealed class MovableClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;
}

/// <summary>The LinkedIn connection in memory; saved by the unit of work of <see cref="InMemoryPosts"/>.</summary>
internal sealed class InMemoryConnections : ILinkedInConnectionRepository
{
    public LinkedInConnection? Connection { get; set; }

    public Task<LinkedInConnection?> GetAsync(string channel, CancellationToken cancellationToken = default) =>
        Task.FromResult(Connection?.Channel == channel ? Connection : null);

    public void Add(LinkedInConnection connection) => Connection = connection;
}

/// <summary>A reversible stand-in for Data Protection: never the clear text, and a value it did not write fails.</summary>
internal sealed class FakeProtector : IAccessTokenProtector
{
    private const string Prefix = "protected:";

    public static string Encrypt(string token) => Prefix + new string([.. token.Reverse()]);

    public string Protect(string accessToken) => Encrypt(accessToken);

    public string? Unprotect(string protectedAccessToken) =>
        protectedAccessToken.StartsWith(Prefix, StringComparison.Ordinal)
            ? new string([.. protectedAccessToken[Prefix.Length..].Reverse()])
            : null;
}

/// <summary>A LinkedIn that answers what the test says, and counts the calls.</summary>
internal sealed class FakeOAuthClient : ILinkedInOAuthClient
{
    public Result<LinkedInAccessGrant> Grant { get; set; } =
        new LinkedInAccessGrant("token-value", TimeSpan.FromDays(60), "openid,profile,w_member_social");

    public Result<string> Member { get; set; } = "member-sub";

    public List<string> ExchangedCodes { get; } = [];

    public Result<Uri> AuthorizationUrl(string state) =>
        new Uri($"https://www.linkedin.com/oauth/v2/authorization?state={state}");

    public Task<Result<LinkedInAccessGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        ExchangedCodes.Add(code);
        return Task.FromResult(Grant);
    }

    public Task<Result<string>> GetMemberIdAsync(string accessToken, CancellationToken cancellationToken = default) =>
        Task.FromResult(Member);
}

/// <summary>Keeps the messages sent; fails the next ones while <see cref="Failing"/> is true.</summary>
internal sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public bool Failing { get; set; }

    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (Failing)
        {
            return Task.FromResult(Result.Failure(Error.Failure("Email.Refused", "refused")));
        }

        Sent.Add(message);
        return Task.FromResult(Result.Success());
    }
}

/// <summary>The posts in memory, with the rule of the unique index (day, channel) checked on save.</summary>
internal sealed class InMemoryPosts : IDiffusionPostRepository, IUnitOfWork
{
    private readonly List<DiffusionPost> _pending = [];

    public List<DiffusionPost> Saved { get; } = [];

    public int Saves { get; private set; }

    /// <summary>Simulates a concurrent run that reserved the day between the read and the save.</summary>
    public bool ConflictOnNextSave { get; set; }

    public Task<DiffusionPost?> GetAsync(DateOnly questionDay, string channel, CancellationToken cancellationToken = default) =>
        Task.FromResult(Saved.SingleOrDefault(p => p.QuestionDay == questionDay && p.Channel == channel));

    public void Add(DiffusionPost post) => _pending.Add(post);

    /// <summary>Simulates a concurrent run that took the dry-run row over between the read and the update.</summary>
    public bool ResumeLostOnNextTry { get; set; }

    // As the conditional UPDATE: true only while the saved row is a dry run. The handler moves the entity itself.
    public Task<bool> TryResumeDryRunAsync(
        DateOnly questionDay,
        string channel,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        if (ResumeLostOnNextTry)
        {
            ResumeLostOnNextTry = false;
            return Task.FromResult(false);
        }

        return Task.FromResult(Saved.Any(p =>
            p.QuestionDay == questionDay && p.Channel == channel && p.Status == PostStatus.DryRun));
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Saves++;
        if (ConflictOnNextSave ||
            _pending.Any(p => Saved.Any(s => s.QuestionDay == p.QuestionDay && s.Channel == p.Channel)))
        {
            ConflictOnNextSave = false;
            _pending.Clear();
            throw new PostAlreadyExistsException("duplicate (day, channel)", new InvalidOperationException());
        }

        Saved.AddRange(_pending);
        int count = _pending.Count;
        _pending.Clear();
        return Task.FromResult(count);
    }
}

internal sealed class FakeCardSource(QuestionOfTheDayCard? card) : IQuestionOfTheDayCardSource
{
    public int Calls { get; private set; }

    public Task<QuestionOfTheDayCard?> GetAsync(DateOnly day, string language, CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(card);
    }
}

internal sealed class FakeDryRun : IDryRunPublisher
{
    public List<LinkedInPostDraft> Recorded { get; } = [];

    public Exception? Failure { get; set; }

    public Task RecordAsync(LinkedInPostDraft post, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        Recorded.Add(post);
        return Task.CompletedTask;
    }
}

/// <summary>LinkedIn as the handler sees it: answers what the test says, and keeps what it was asked to post.</summary>
internal sealed class FakeLinkedInPublisher : ILinkedInPublisher
{
    public Result<string> Answer { get; set; } = "urn:li:share:7000000000000000001";

    public List<(string AccessToken, string Author, LinkedInPostDraft Post)> Published { get; } = [];

    public Task<Result<string>> PublishAsync(
        string accessToken,
        string author,
        LinkedInPostDraft post,
        CancellationToken cancellationToken = default)
    {
        Published.Add((accessToken, author, post));
        return Task.FromResult(Answer);
    }
}

/// <summary>Records the requests sent; answers each with the response given.</summary>
internal sealed class RecordingSender(object response) : ISender
{
    public List<object> Requests { get; } = [];

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult((TResponse)response);
    }

    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        Requests.Add(request);
        return Task.CompletedTask;
    }

    public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult<object?>(response);
    }

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(
        IStreamRequest<TResponse> request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

/// <summary>Any interface whose members all return their default value (a zero for a value type).</summary>
#pragma warning disable CA1852 // DispatchProxy needs a class it can derive from.
internal class DefaultProxy : DispatchProxy
#pragma warning restore CA1852
{
    public static T Create<T>()
        where T : class =>
        Create<T, DefaultProxy>();

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        targetMethod is { ReturnType.IsValueType: true } method && method.ReturnType != typeof(void)
            ? Activator.CreateInstance(method.ReturnType)
            : null;
}

/// <summary>Keeps every log line, rendered, so that a test can look for what must never be written.</summary>
internal sealed class ListLogger<T> : ILogger<T>
{
    public List<string> Lines { get; } = [];

    /// <summary>Each line with its level and its structured values.</summary>
    public List<(LogLevel Level, string Line, IReadOnlyDictionary<string, object?> Values)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull =>
        null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        string line = formatter(state, exception);
        Lines.Add(line);
        Entries.Add((
            logLevel,
            line,
            state as IEnumerable<KeyValuePair<string, object?>> is { } values
                ? values.ToDictionary(v => v.Key, v => v.Value)
                : new Dictionary<string, object?>()));
    }
}
