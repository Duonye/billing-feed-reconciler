using Billing;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders(); builder.Logging.AddJsonConsole();
builder.Services.AddDbContext<Store>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Billing") ?? throw new InvalidOperationException("ConnectionStrings__Billing required")));
builder.Services.AddHttpClient<PaymentClient>(c => { c.BaseAddress = new Uri(builder.Configuration["Payments:BaseUrl"] ?? "http://localhost:5081/"); c.Timeout = TimeSpan.FromSeconds(5); c.MaxResponseContentBufferSize = 2_000_000; }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<Importer>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetConcurrencyLimiter("instance", _ => new ConcurrencyLimiterOptions { PermitLimit = 8, QueueLimit = 0 }));
});
builder.Services.AddHealthChecks().AddCheck<DatabaseHealth>("sql", tags: ["database"]);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 1_000_000);
var app = builder.Build();
if (args.Contains("--migrate")) { using var scope = app.Services.CreateScope(); await scope.ServiceProvider.GetRequiredService<Store>().Database.MigrateAsync(); return; }
app.Use(async (ctx, next) =>
{
    var id = Guid.NewGuid().ToString("N"); ctx.TraceIdentifier = id; ctx.Response.Headers["X-Correlation-ID"] = id;
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; style-src 'self'; script-src 'self'; frame-ancestors 'none'";
    var key = app.Configuration["AccessKey"];
    if (!string.IsNullOrEmpty(key) && ctx.Request.Path.StartsWithSegments("/api") && ctx.Request.Headers["X-Access-Key"] != key) { ctx.Response.StatusCode = 401; return; }
    try { await next(ctx); }
    catch (Exception ex) when (ex is not OutOfMemoryException)
    { app.Logger.LogError("Request failed {ExceptionType} {CorrelationId}", ex.GetType().Name, id); if (!ctx.Response.HasStarted) { ctx.Response.StatusCode = 503; await ctx.Response.WriteAsJsonAsync(new { error = "Service unavailable", correlationId = id }); } }
});
app.UseDefaultFiles(); app.UseStaticFiles();
app.UseRateLimiter();
// Platform probes must not query SQL: doing so can prevent serverless auto-pause.
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = _ => false });
app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapHealthChecks("/api/diagnostics/database", new HealthCheckOptions { Predicate = check => check.Tags.Contains("database") });
app.MapPost("/api/batches", async (HttpRequest request, Importer importer, HttpContext ctx, CancellationToken ct) =>
{
    if (request.ContentType?.Split(';')[0] != "text/csv") return Results.BadRequest(new { error = "Content-Type must be text/csv" });
    using var reader = new StreamReader(request.Body, new System.Text.UTF8Encoding(false, true)); var csv = await reader.ReadToEndAsync(ct);
    if (System.Text.Encoding.UTF8.GetByteCount(csv) > 500_000) return Results.BadRequest(new { error = "Maximum CSV size is 500000 bytes" });
    var batch = await importer.GetOrCreate(csv, ct); var attempt = await importer.Run(batch.Id, ctx.TraceIdentifier, ct);
    return Results.Ok(new { batch.Id, attempt });
});
app.MapPost("/api/batches/{id:guid}/retry", async (Guid id, Store db, Importer importer, HttpContext ctx, CancellationToken ct) =>
    await db.Batches.AnyAsync(b => b.Id == id, ct) ? Results.Ok(await importer.Run(id, ctx.TraceIdentifier, ct)) : Results.NotFound());
app.MapGet("/api/batches", async (Store db) => await db.Batches.OrderByDescending(b => b.CreatedAt).Select(b => new { b.Id, b.Hash, b.CreatedAt }).Take(100).ToListAsync());
app.MapGet("/api/batches/{id:guid}", async (Guid id, Store db) => Results.Ok(new { attempts = await db.Attempts.Where(a => a.BatchId == id).OrderByDescending(a => a.StartedAt).ToListAsync(), findings = await db.Findings.Where(f => db.Attempts.Any(a => a.Id == f.AttemptId && a.BatchId == id)).ToListAsync() }));
app.MapGet("/api/ledger", async (Store db) => new { count = await db.Payments.CountAsync(), totals = await db.Payments.GroupBy(p => p.Currency).Select(g => new { currency = g.Key, amount = g.Sum(p => p.Amount) }).ToListAsync() });
await app.RunAsync();
public partial class Program;
public class DatabaseHealth(IServiceScopeFactory scopes) : Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck
{
    public async Task<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult> CheckHealthAsync(Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var scope = scopes.CreateScope();
        try { await scope.ServiceProvider.GetRequiredService<Store>().Batches.Take(1).CountAsync(cancellationToken); return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(); }
        catch { return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Database or schema unavailable"); }
    }
}
