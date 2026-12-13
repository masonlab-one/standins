using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MasonLab.StandIns.Tests;

public sealed class StandInsTests
{
    [Fact]
    public void IStandIns_lists_stand_ins_and_the_blocking_ones()
    {
        using var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.AddStandIn("email.log-only", "Logged only.", "Email:AllowStandIn");
                b.AddStandIn("captcha.none", "No challenge.");
            },
            new Dictionary<string, string?> { ["Email:AllowStandIn"] = "true" });

        var standIns = host.Services.GetRequiredService<IStandIns>();

        Assert.True(standIns.IsStrict);
        Assert.Equal(["email.log-only", "captcha.none"], standIns.All.Select(s => s.Key));
        Assert.True(standIns.All[0].Allowed);
        Assert.Equal("captcha.none", Assert.Single(standIns.Blocking).Key);
    }

    [Fact]
    public void Nothing_blocks_outside_strict_mode()
    {
        using var host = TestHost.Build(Environments.Development, b => b.AddStandIn("captcha.none", "No challenge."));

        var standIns = host.Services.GetRequiredService<IStandIns>();

        Assert.False(standIns.IsStrict);
        Assert.Empty(standIns.Blocking);
        Assert.Single(standIns.All);
    }

    [Fact]
    public void Describe_names_the_opt_out_only_when_there_is_one()
    {
        Assert.Equal("a: A. To run with it anyway, set X:Allow=true.", new StandIn("a", "A.", false, "X:Allow").Describe());
        Assert.Equal("a: A.", new StandIn("a", "A.", false, null).ToString());
    }

    [Fact]
    public async Task Allowed_stand_ins_are_logged_as_warnings_in_strict_environments()
    {
        var logs = new CapturingLoggerProvider();
        var host = TestHost.Build(Environments.Production, b => b.AddStandIn("email.log-only", "Logged only.", allowed: true), logs: logs);

        Assert.Null(await TestHost.StartAsync(host));

        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message == "Stand-in in effect (email.log-only): Logged only.");
    }

    [Fact]
    public async Task Stand_ins_are_logged_as_information_in_development()
    {
        var logs = new CapturingLoggerProvider();
        var host = TestHost.Build(Environments.Development, b => b.AddStandIn("email.log-only", "Logged only."), logs: logs);

        Assert.Null(await TestHost.StartAsync(host));

        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Information && e.Message.Contains("email.log-only", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Production", true, HealthStatus.Degraded)]
    [InlineData("Development", true, HealthStatus.Healthy)]
    [InlineData("Production", false, HealthStatus.Healthy)]
    public async Task The_health_check_degrades_while_a_stand_in_serves_a_strict_environment(string environment, bool withStandIn, HealthStatus expected)
    {
        using var host = TestHost.Build(environment, b =>
        {
            b.Services.AddHealthChecks().AddStandIns();
            if (withStandIn)
            {
                b.AddStandIn("email.log-only", "Logged only.", allowed: true);
            }
        });

        var report = await host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(TestContext.Current.CancellationToken);

        var entry = report.Entries["stand-ins"];
        Assert.Equal(expected, entry.Status);
        Assert.Equal(withStandIn, entry.Data.ContainsKey("email.log-only"));
    }

    [Fact]
    public async Task The_health_check_uses_the_failure_status_given()
    {
        using var host = TestHost.Build(Environments.Production, b =>
        {
            b.Services.AddHealthChecks().AddStandIns(failureStatus: HealthStatus.Unhealthy);
            b.AddStandIn("email.log-only", "Logged only.", allowed: true);
        });

        var report = await host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, report.Entries["stand-ins"].Status);
    }
}
