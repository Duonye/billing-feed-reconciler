var builder = WebApplication.CreateBuilder(args); var app = builder.Build();
var failOnce = app.Configuration.GetValue<bool>("FailOnce"); var failed = 0;
app.MapGet("/payments", (int? page) =>
{
    if (failOnce && Interlocked.Exchange(ref failed, 1) == 0) return Results.StatusCode(503);
    object[] first = [new { paymentId = "PAY-1", invoiceId = "INV-1", currency = "CAD", amount = 100.00m }, new { paymentId = "PAY-2", invoiceId = "INV-2", currency = "CAD", amount = 40.00m }];
    object[] second = [new { paymentId = "PAY-3", invoiceId = "INV-2", currency = "CAD", amount = 40.00m }, new { paymentId = "PAY-4", invoiceId = "INV-4", currency = "CAD", amount = 75.00m }];
    return (page ?? 1) switch { 1 => Results.Ok(new { items = first, nextPage = (int?)2 }), 2 => Results.Ok(new { items = second, nextPage = (int?)null }), _ => Results.BadRequest() };
});
app.MapGet("/health", () => Results.Ok()); app.Run();
