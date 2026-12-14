using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace Reconciler.Tests;

public class HealthTests
{
    [Fact]
    public async Task RepeatedPlatformProbesNeverRunTheDatabaseCheck()
    {
        await using var factory = new HealthFactory();
        using var client = factory.CreateClient();
        for (var i = 0; i < 12; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        }
        Assert.Equal(0, factory.Probe.Calls);
    }

    [Fact]
    public async Task UnauthenticatedDiagnosticsDoNotTouchDatabase()
    {
        await using var factory = new HealthFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/diagnostics/database")).StatusCode);
        client.DefaultRequestHeaders.Add("X-Access-Key", "wrong");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/diagnostics/database")).StatusCode);
        Assert.Equal(0, factory.Probe.Calls);
    }

    [Fact]
    public async Task AuthorizedDiagnosticReportsDependencyFailureWithoutAffectingProcessReadiness()
    {
        await using var factory = new HealthFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Access-Key", HealthFactory.TestKey);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/api/diagnostics/database")).StatusCode);
        Assert.Equal(1, factory.Probe.Calls);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        Assert.Equal(1, factory.Probe.Calls);
    }
}

internal sealed class HealthFactory : WebApplicationFactory<Program>
{
    internal const string TestKey = "test-only-header-key";
    public CountingProbe Probe { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AccessKey"] = TestKey,
            ["ConnectionStrings:Billing"] = "Server=127.0.0.1,1;Database=NeverUsed;Integrated Security=true;Connect Timeout=1"
        }));
        builder.ConfigureServices(services => services.PostConfigure<HealthCheckServiceOptions>(options =>
        {
            options.Registrations.Clear();
            options.Registrations.Add(new HealthCheckRegistration("sql", _ => Probe, null, ["database"]));
        }));
    }
}

internal sealed class CountingProbe : IHealthCheck
{
    public int Calls;
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref Calls);
        return Task.FromResult(HealthCheckResult.Unhealthy("Deliberate dependency outage"));
    }
}
