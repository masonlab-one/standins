using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns.Tests;

public sealed class ForbiddenTests
{
    private const string SandboxKey = "payments.sandbox";
    private const string SandboxDescription = "Checkouts go to the sandbox and take no real payment.";

    [Fact]
    public async Task A_forbidden_stand_in_fails_start_even_with_required_false()
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.ForbidStandIn(SandboxKey, SandboxDescription),
            new Dictionary<string, string?> { ["StandIns:Required"] = "false" });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Contains(failure.Failures, f => f == $"{SandboxKey}: {SandboxDescription}");
        Assert.Contains(failure.Failures, f => f.Contains("forbidden in the 'Production' environment", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_forbidden_stand_in_fails_start_even_when_production_is_listed_as_permissive()
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.ForbidStandIn(SandboxKey, SandboxDescription),
            new Dictionary<string, string?> { ["StandIns:PermissiveEnvironments:0"] = "Production" });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Contains(failure.Failures, f => f.StartsWith(SandboxKey, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_forbidden_stand_in_fails_start_in_development_too()
    {
        // The caller decides where it is forbidden; once registered, no environment lets it through.
        var host = TestHost.Build(Environments.Development, b => b.ForbidStandIn(SandboxKey, SandboxDescription));

        Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task A_forbidden_stand_in_ignores_an_opt_out_registered_under_the_same_key()
    {
        var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.AddStandIn(SandboxKey, SandboxDescription, allowed: true);
                b.ForbidStandIn(SandboxKey, SandboxDescription);
            });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        var message = Assert.Single(failure.Failures, f => f.StartsWith(SandboxKey, StringComparison.Ordinal));
        Assert.DoesNotContain("To run with it anyway", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Forbidden_and_ordinary_failures_are_listed_together()
    {
        var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.ForbidStandIn(SandboxKey, SandboxDescription);
                b.AddStandIn("email.log-only", "Logged only.");
            });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Contains(failure.Failures, f => f.StartsWith(SandboxKey, StringComparison.Ordinal));
        Assert.Contains(failure.Failures, f => f.StartsWith("email.log-only", StringComparison.Ordinal));
        Assert.Contains(failure.Failures, f => f.Contains("Real providers are required", StringComparison.Ordinal));
    }

    [Fact]
    public void IStandIns_lists_a_forbidden_stand_in_as_blocking_whatever_the_options()
    {
        using var host = TestHost.Build(
            Environments.Production,
            b => b.ForbidStandIn(SandboxKey, SandboxDescription),
            new Dictionary<string, string?> { ["StandIns:Required"] = "false" });

        var standIns = host.Services.GetRequiredService<IStandIns>();

        Assert.False(standIns.IsStrict);
        var blocking = Assert.Single(standIns.Blocking);
        Assert.True(blocking.Forbidden);
        Assert.False(blocking.Allowed);
    }

    [Theory]
    [InlineData("StandIns:Required", "false")]
    [InlineData("StandIns:PermissiveEnvironments:0", "Production")]
    public async Task With_the_check_lifted_in_production_a_stand_in_logs_a_warning_and_degrades_health(string setting, string value)
    {
        var logs = new CapturingLoggerProvider();
        var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.Services.AddHealthChecks().AddStandIns();
                b.AddStandIn("email.log-only", "Logged only.");
            },
            new Dictionary<string, string?> { [setting] = value },
            logs);

        var standIns = host.Services.GetRequiredService<IStandIns>();
        Assert.False(standIns.IsStrict);
        Assert.True(standIns.IsLifted);
        var report = await host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(TestContext.Current.CancellationToken);

        Assert.Null(await TestHost.StartAsync(host));
        Assert.Equal(HealthStatus.Degraded, report.Entries["stand-ins"].Status);
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("email.log-only", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Required_false_lifts_the_check_in_any_environment_and_says_so()
    {
        var logs = new CapturingLoggerProvider();
        var host = TestHost.Build(
            "Staging",
            b => b.AddStandIn("email.log-only", "Logged only."),
            new Dictionary<string, string?> { ["StandIns:Required"] = "false" },
            logs);

        Assert.Null(await TestHost.StartAsync(host));
        Assert.Contains(logs.Entries, e => e.Level == LogLevel.Warning && e.Message.Contains("email.log-only", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Local")]
    public async Task A_permissive_environment_that_is_not_production_stays_quiet(string environment)
    {
        var logs = new CapturingLoggerProvider();
        var host = TestHost.Build(
            environment,
            b =>
            {
                b.Services.AddHealthChecks().AddStandIns();
                b.AddStandIn("email.log-only", "Logged only.");
            },
            new Dictionary<string, string?> { ["StandIns:PermissiveEnvironments:0"] = "Development", ["StandIns:PermissiveEnvironments:1"] = "Local" },
            logs);

        Assert.False(host.Services.GetRequiredService<IStandIns>().IsLifted);
        var report = await host.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(TestContext.Current.CancellationToken);

        Assert.Null(await TestHost.StartAsync(host));
        Assert.Equal(HealthStatus.Healthy, report.Entries["stand-ins"].Status);
        Assert.DoesNotContain(logs.Entries, e => e.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task Allowed_in_code_with_an_opt_out_label_names_the_setting()
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.AddStandIn("email.log-only", "Logged only.", allowed: false, optOutKey: "Email:AllowStandIn"));

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Contains(failure.Failures, f => f == "email.log-only: Logged only. To run with it anyway, set Email:AllowStandIn=true.");
    }

    [Theory]
    [InlineData(true, null, true)]
    [InlineData(false, "true", true)]
    [InlineData(false, null, false)]
    public async Task Allowed_in_code_or_by_the_labelled_setting(bool allowed, string? setting, bool starts)
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.AddStandIn("email.log-only", "Logged only.", allowed, "Email:AllowStandIn"),
            new Dictionary<string, string?> { ["Email:AllowStandIn"] = setting });

        Assert.Equal(starts, await TestHost.StartAsync(host) is null);
    }

    [Fact]
    public void A_key_registered_twice_keeps_every_description()
    {
        using var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.AddStandIn("email", "Messages go to the local mail catcher.");
                b.AddStandIn("email", "Messages go to the local mail catcher.");
                b.AddStandIn("email", "Bounces are not processed.");
            });

        var standIn = Assert.Single(host.Services.GetRequiredService<IStandIns>().All);

        Assert.Equal("Messages go to the local mail catcher. Bounces are not processed.", standIn.Description);
    }

    [Fact]
    public void Blank_forbidden_key_or_description_is_refused()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().ForbidStandIn(" ", "A description."));
        Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().ForbidStandIn("key", ""));
    }

    [Fact]
    public void Lifted_needs_strict_mode_to_be_off()
    {
        var options = new StandInOptions { Required = true };
        var environment = new TestEnvironment(Environments.Production);

        Assert.False(options.IsLifted(environment));
        Assert.True(new StandInOptions { Required = false }.IsLifted(new TestEnvironment("Staging")));
        Assert.False(new StandInOptions().IsLifted(new TestEnvironment(Environments.Development)));
    }

    private sealed class TestEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
