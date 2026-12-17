using System.Diagnostics;
using Stripe;
using Stripe.Checkout;

namespace SportBook.Api.Services;

// Local sandbox only. The CLI handles sign-in without exporting an API key.
internal sealed class StripeSandbox(string executable)
{
    public Task<Session> CreateAsync(SessionCreateOptions options, CancellationToken ct)
    {
        var price = options.LineItems.Single().PriceData;
        return RunAsync(["post", "/v1/checkout/sessions", "--confirm",
            "-d", "mode=payment",
            "-d", $"client_reference_id={options.ClientReferenceId}",
            "-d", $"success_url={options.SuccessUrl}", "-d", $"cancel_url={options.CancelUrl}",
            "-d", "line_items[0][quantity]=1",
            "-d", $"line_items[0][price_data][currency]={price.Currency}",
            "-d", $"line_items[0][price_data][unit_amount]={price.UnitAmount}",
            "-d", $"line_items[0][price_data][product_data][name]={price.ProductData.Name}"], ct);
    }

    public Task<Session> GetAsync(string id, CancellationToken ct) =>
        id.StartsWith("cs_test_", StringComparison.Ordinal)
            ? RunAsync(["get", $"/v1/checkout/sessions/{id}"], ct)
            : throw new InvalidOperationException("Expected a test Checkout session.");

    private async Task<Session> RunAsync(string[] args, CancellationToken ct)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.Environment.Remove("STRIPE_API_KEY");
        foreach (var arg in args) start.ArgumentList.Add(arg);
        start.ArgumentList.Add("--project-name");
        start.ArgumentList.Add("sportbook");
        using var process = Process.Start(start)!;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        using var cancel = timeout.Token.Register(() => { if (!process.HasExited) process.Kill(); });
        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var diagnostics = process.StandardError.ReadToEndAsync(timeout.Token);
        await process.WaitForExitAsync(timeout.Token);
        await diagnostics;
        if (process.ExitCode != 0) throw new InvalidOperationException("Check the sportbook CLI login.");
        var json = await output;
        using var response = System.Text.Json.JsonDocument.Parse(json);
        if (response.RootElement.TryGetProperty("error", out var error))
            throw new InvalidOperationException($"Stripe sandbox request rejected: {error.GetProperty("message").GetString()}");
        var session = StripeEntity.FromJson<Session>(json);
        if (session.Livemode || session.Id?.StartsWith("cs_test_", StringComparison.Ordinal) != true)
            throw new InvalidOperationException("Expected a sandbox session.");
        return session;
    }
}
