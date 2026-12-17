
using Xunit;
using SportBook.Api.Services;

namespace SportBook.Api.Tests;

public class BookingRulesTests
{
    [Fact]
    public void HasValidInterval_ReturnsTrue_WhenEndIsAfterStart()
    {
        var start = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);

        Assert.True(BookingRules.HasValidInterval(start, end));
    }

    [Fact]
    public void HasValidInterval_ReturnsFalse_WhenStartEqualsEnd()
    {
        var date = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        Assert.False(BookingRules.HasValidInterval(date, date));
    }

    [Fact]
    public void HasValidInterval_ReturnsFalse_WhenEndIsBeforeStart()
    {
        var start = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        Assert.False(BookingRules.HasValidInterval(start, end));
    }

    [Fact]
    public void UsesUtc_ReturnsTrue_WhenBothDatesAreUtc()
    {
        var start = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);

        Assert.True(BookingRules.UsesUtc(start, end));
    }

    [Fact]
    public void UsesUtc_ReturnsFalse_WhenDateIsLocal()
    {
        var start = DateTime.SpecifyKind(
            new DateTime(2026, 12, 20, 10, 0, 0),
            DateTimeKind.Local);

        var end = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);

        Assert.False(BookingRules.UsesUtc(start, end));
    }

    [Fact]
    public void StartsInFuture_ReturnsFalse_WhenStartEqualsNow()
    {
        var now = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        Assert.False(BookingRules.StartsInFuture(now, now));
    }

    [Fact]
    public void Overlaps_ReturnsTrue_WhenIntervalsIntersect()
    {
        var firstStart = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        var firstEnd = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        var secondStart = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);
        var secondEnd = new DateTime(2026, 12, 20, 13, 0, 0, DateTimeKind.Utc);

        Assert.True(BookingRules.Overlaps(
            firstStart, firstEnd, secondStart, secondEnd));
    }

    [Fact]
    public void Overlaps_ReturnsFalse_WhenIntervalsAreAdjacent()
    {
        var firstStart = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
        var firstEnd = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);
        var secondStart = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc);
        var secondEnd = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

        Assert.False(BookingRules.Overlaps(
            firstStart, firstEnd, secondStart, secondEnd));
    }
}
