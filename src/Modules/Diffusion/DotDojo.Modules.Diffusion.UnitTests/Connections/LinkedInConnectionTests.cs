using DotDojo.Modules.Diffusion.Domain.Connections;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.Connections;

public class LinkedInConnectionTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);

    private static LinkedInConnection Connection(DateTime expiresOnUtc) =>
        LinkedInConnection.Connect("linkedin", "urn:li:person:member", "protected", "w_member_social", expiresOnUtc, Now);

    [Theory]
    [InlineData(60 * 24, 60)]
    [InlineData(7 * 24, 7)]
    [InlineData(7 * 24 - 1, 7)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    [InlineData(-5, 0)]
    public void DaysLeft_Should_RoundUp_AndStopAtZero(int hoursLeft, int expected)
    {
        Connection(Now.AddHours(hoursLeft)).DaysLeft(Now).Should().Be(expected);
    }

    [Fact]
    public void TheAlert_Should_BeDue_FromSevenDaysBefore_UntilItIsRecorded()
    {
        LinkedInConnection connection = Connection(Now.AddDays(60));

        connection.NeedsExpiryAlert(Now.AddDays(52)).Should().BeFalse();
        connection.NeedsExpiryAlert(Now.AddDays(53)).Should().BeTrue();
        connection.RecordExpiryAlert(Now.AddDays(53));
        connection.NeedsExpiryAlert(Now.AddDays(59)).Should().BeFalse();
    }

    [Fact]
    public void TheToken_Should_ExpireAtItsExpiry()
    {
        LinkedInConnection connection = Connection(Now.AddDays(60));

        connection.IsExpired(Now.AddDays(60).AddSeconds(-1)).Should().BeFalse();
        connection.IsExpired(Now.AddDays(60)).Should().BeTrue();
    }
}
