using SkiaSharp;
using SportBook.Api.Models;
using SportBook.Api.Services;
using Xunit;

namespace SportBook.Api.Tests;

public class PaymentAndUploadTests
{
    private static Booking Example() => new()
    {
        Id = 7, Field = new Field { PricePerHour = 79.99m },
        StartsAt = DateTime.UnixEpoch, EndsAt = DateTime.UnixEpoch.AddMinutes(90),
        Status = BookingStatus.Confirmed, AmountBani = 11999, CheckoutId = "cs_example"
    };

    [Fact]
    public void RoundsHalfBaniUp() => Assert.Equal(11999, PaymentRules.Price(Example()));

    [Theory]
    [InlineData("cs_example", "7", 11999, "ron", "paid", true)]
    [InlineData("cs_other", "7", 11999, "ron", "paid", false)]
    [InlineData("cs_example", "8", 11999, "ron", "paid", false)]
    [InlineData("cs_example", "7", 1, "ron", "paid", false)]
    [InlineData("cs_example", "7", 11999, "usd", "paid", false)]
    [InlineData("cs_example", "7", 11999, "ron", "unpaid", false)]
    public void RequiresPaidMatchingSession(string session, string reference, long amount,
        string currency, string payment, bool expected)
    {
        Assert.Equal(expected, PaymentRules.Matches(Example(), new Stripe.Checkout.Session
        {
            Id = session, ClientReferenceId = reference, AmountTotal = amount, Currency = currency,
            PaymentStatus = payment, Status = "complete"
        }));
    }

    [Fact]
    public void RebuildsPngAndDiscardsTrailer()
    {
        using var bitmap = new SKBitmap(24, 24);
        bitmap.Erase(SKColors.Green);
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        byte[] source = [..png.ToArray(), .."discard this marker"u8];
        Assert.Null(ImageFilter.Clean(new MemoryStream(source), ".jpg"));
        var result = ImageFilter.Clean(new MemoryStream(source), ".PNG");
        Assert.NotNull(result);
        Assert.True(result.AsSpan().StartsWith(new byte[]{255, 216}));
        Assert.Equal(-1, result.AsSpan().IndexOf("discard this marker"u8));
    }

    [Fact]
    public void RejectsFakeSignature()
    {
        Assert.Null(ImageFilter.Clean(new MemoryStream([255, 216, 255]), ".jpg"));
        Assert.Null(ImageFilter.Clean(new MemoryStream([1]), ".exe"));
    }
}
