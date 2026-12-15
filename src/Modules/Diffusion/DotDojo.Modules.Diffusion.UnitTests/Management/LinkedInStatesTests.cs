using DotDojo.Modules.Diffusion.Presentation.Management;
using DotDojo.Modules.Diffusion.UnitTests.Abstractions;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Management;

public class LinkedInStatesTests
{
    private readonly MovableClock _clock = new(new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc));

    [Fact]
    public void AState_Should_BeRandom_AndLongEnough()
    {
        var states = new LinkedInStates(_clock);

        string[] drawn = [.. Enumerable.Range(0, 100).Select(_ => states.Issue("fr").State)];

        drawn.Should().OnlyHaveUniqueItems();
        drawn.Should().AllSatisfy(state => state.Length.Should().BeGreaterThanOrEqualTo(43, "256 bits in base64url"));
    }

    [Fact]
    public void AState_Should_BeValidOnce_ThenRefused()
    {
        var states = new LinkedInStates(_clock);
        PendingState pending = states.Issue("en");

        StateCheck first = states.Consume(pending.State);
        StateCheck reused = states.Consume(pending.State);

        first.Status.Should().Be(StateStatus.Valid);
        first.Pending!.Language.Should().Be("en");
        reused.Status.Should().Be(StateStatus.Unknown);
    }

    [Fact]
    public void AState_Should_ExpireAfterTenMinutes()
    {
        var states = new LinkedInStates(_clock);
        PendingState late = states.Issue("fr");
        PendingState inTime = states.Issue("fr");

        _clock.UtcNow += TimeSpan.FromMinutes(9);
        StateCheck valid = states.Consume(inTime.State);
        _clock.UtcNow += TimeSpan.FromMinutes(1);
        StateCheck expired = states.Consume(late.State);

        valid.Status.Should().Be(StateStatus.Valid);
        expired.Status.Should().Be(StateStatus.Expired);
        states.Consume(late.State).Status.Should().Be(StateStatus.Unknown, "an expired state is gone too");
    }

    [Fact]
    public void AStateNeverIssued_Should_BeRefused()
    {
        new LinkedInStates(_clock).Consume("forged").Status.Should().Be(StateStatus.Unknown);
    }
}
