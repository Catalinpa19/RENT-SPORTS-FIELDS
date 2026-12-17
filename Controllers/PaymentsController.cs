using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Data;
using SportBook.Api.Models;
using SportBook.Api.Services;
using Stripe;
using Stripe.Checkout;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController(AppDbContext db, ICurrentUserService user, IConfiguration config) : ControllerBase
{
    [Authorize(Roles = "Customer")]
    [HttpPost("{id:int}")]
    public async Task<IActionResult> Checkout(int id, CancellationToken ct)
    {
        var key = config["Stripe:SecretKey"];
        var origin = config["FrontendOrigin"]?.TrimEnd('/');
        var cli = config["Stripe:SandboxCli"];
        var sandbox = !string.IsNullOrWhiteSpace(cli) && HttpContext.Connection.RemoteIpAddress is { } ip
            && System.Net.IPAddress.IsLoopback(ip) ? new StripeSandbox(cli) : null;
        if ((sandbox == null && string.IsNullOrWhiteSpace(key)) || !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            || (uri.Scheme != "https" && !uri.IsLoopback))
            return StatusCode(503, new { message = "Plățile online nu sunt configurate." });

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({-1}, {id})", ct);
        var booking = await db.Bookings.Include(b => b.Field)
            .SingleOrDefaultAsync(b => b.Id == id && b.CustomerId == user.UserId, ct);
        if (booking == null) return NotFound();
        if (booking.Status != BookingStatus.Confirmed) return Conflict();
        var sessions = sandbox == null ? new SessionService(new StripeClient(key)) : null;
        if (booking.PaidAt != null) return Ok(new { paid = true });

        if (booking.CheckoutId != null)
        {
            var current = sandbox != null ? await sandbox.GetAsync(booking.CheckoutId, ct)
                : await sessions!.GetAsync(booking.CheckoutId, cancellationToken: ct);
            if (current.Status == "open") return Ok(new { url = current.Url });
            if (PaymentRules.Matches(booking, current))
                booking.PaidAt = DateTime.UtcNow;
            else if (current.Status == "expired" && current.PaymentStatus == "unpaid")
                booking.CheckoutId = null;
            else return Conflict(new { message = "Plata este în curs de verificare." });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return Ok(new { paid = booking.PaidAt != null });
        }

        if (booking.StartsAt <= DateTime.UtcNow) return Conflict();
        booking.AmountBani ??= PaymentRules.Price(booking);
        if (booking.AmountBani is < 300 or > 99999999)
            return BadRequest(new { message = "Suma este în afara intervalului acceptat pentru plata online." });
        var options = new SessionCreateOptions
        {
            ClientReferenceId = id.ToString(),
            Mode = "payment",
            SuccessUrl = $"{origin}/bookings?verify={id}",
            CancelUrl = $"{origin}/bookings",
            LineItems = [new SessionLineItemOptions
            {
                Quantity = 1,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "ron", UnitAmount = booking.AmountBani,
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = $"SportBook #{id} · {booking.Field.Name}"
                    }
                }
            }]
        };
        var checkout = sandbox != null ? await sandbox.CreateAsync(options, ct)
            : await sessions!.CreateAsync(options, cancellationToken: ct);
        booking.CheckoutId = checkout.Id;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { url = checkout.Url });
    }

    [HttpPost("webhook")]
    [RequestSizeLimit(1024 * 1024)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        var secret = config["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret)) return StatusCode(503);
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        Event notification;
        try
        {
            notification = EventUtility.ConstructEvent(payload, Request.Headers["Stripe-Signature"],
                secret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException) { return BadRequest(); }

        if (notification.Type is not ("checkout.session.completed" or "checkout.session.expired"
            or "checkout.session.async_payment_succeeded" or "checkout.session.async_payment_failed")
            || notification.Data.Object is not Stripe.Checkout.Session session) return Ok();
        var booking = await db.Bookings.SingleOrDefaultAsync(b => b.CheckoutId == session.Id, ct);
        if (booking == null || booking.PaidAt != null) return Ok();
        if (PaymentRules.Matches(booking, session)) booking.PaidAt = DateTime.UtcNow;
        else if ((session.Status == "expired" || notification.Type == "checkout.session.async_payment_failed")
            && session.PaymentStatus == "unpaid") booking.CheckoutId = null;
        else if (notification.Type == "checkout.session.completed" && session.PaymentStatus == "unpaid")
            return Ok();
        else return BadRequest();
        await db.SaveChangesAsync(ct);
        return Ok();
    }
}
