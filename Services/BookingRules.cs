
namespace SportBook.Api.Services;

public static class BookingRules
{
    public static bool HasValidInterval(DateTime startsAt, DateTime endsAt)
    {
        return startsAt < endsAt;
    }

    public static bool UsesUtc(DateTime startsAt, DateTime endsAt)
    {
        return startsAt.Kind == DateTimeKind.Utc &&
               endsAt.Kind == DateTimeKind.Utc;
    }

    public static bool StartsInFuture(DateTime startsAt, DateTime utcNow)
    {
        return startsAt > utcNow;
    }

    public static bool Overlaps(
        DateTime firstStart,
        DateTime firstEnd,
        DateTime secondStart,
        DateTime secondEnd)
    {
        return firstStart < secondEnd && firstEnd > secondStart;
    }
}
