using SportBook.Api.Models;

namespace SportBook.Api.Services;

public static class PaymentRules
{
    public static long Price(Booking booking) =>
        checked((long)Math.Round(booking.Field.PricePerHour * 100 *
            (booking.EndsAt - booking.StartsAt).Ticks / TimeSpan.TicksPerHour,
            MidpointRounding.AwayFromZero));

    public static bool Matches(Booking booking, Stripe.Checkout.Session session) =>
        booking.Status == BookingStatus.Confirmed &&
        booking.CheckoutId != null && booking.CheckoutId == session.Id &&
        session.ClientReferenceId == booking.Id.ToString() &&
        session.Currency == "ron" && booking.AmountBani > 0 &&
        session.AmountTotal == booking.AmountBani &&
        session.PaymentStatus == "paid" && session.Status == "complete";
}
