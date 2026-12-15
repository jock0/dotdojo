using System.Reflection;
using DotDojo.Common.Application.Clock;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Posts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.UnitTests.Abstractions;

internal sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; } = utcNow;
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
        Lines.Add(formatter(state, exception));
    }
}
