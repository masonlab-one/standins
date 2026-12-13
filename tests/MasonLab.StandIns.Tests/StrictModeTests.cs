using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns.Tests;

public sealed class StrictModeTests
{
    private const string EmailKey = "email.log-only";
    private const string EmailDescription = "No email provider is configured, so messages are only logged.";

    [Fact]
    public async Task Production_with_a_stand_in_fails_start_naming_it()
    {
        var host = TestHost.Build(Environments.Production, b => b.AddStandIn(EmailKey, EmailDescription, "Email:AllowStandIn"));

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        var message = Assert.Single(failure.Failures, f => f.StartsWith(EmailKey, StringComparison.Ordinal));
        Assert.Contains(EmailDescription, message, StringComparison.Ordinal);
        Assert.Contains("set Email:AllowStandIn=true", message, StringComparison.Ordinal);
        Assert.Contains(failure.Failures, f => f.Contains("'Production' environment", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Every_blocking_stand_in_is_listed_in_one_failure()
    {
        var host = TestHost.Build(Environments.Staging, b =>
        {
            b.AddStandIn(EmailKey, EmailDescription);
            b.AddStandIn("captcha.none", "No bot challenge is configured.");
            b.AddStandIn("payments.sandbox", "Checkouts go to the sandbox.", allowed: true);
        });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Contains(failure.Failures, f => f.StartsWith(EmailKey, StringComparison.Ordinal));
        Assert.Contains(failure.Failures, f => f.StartsWith("captcha.none", StringComparison.Ordinal));
        Assert.DoesNotContain(failure.Failures, f => f.StartsWith("payments.sandbox", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Development_starts_with_stand_ins()
    {
        var host = TestHost.Build(Environments.Development, b => b.AddStandIn(EmailKey, EmailDescription));

        Assert.Null(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task A_stand_in_allowed_in_code_starts_in_production()
    {
        var host = TestHost.Build(Environments.Production, b => b.AddStandIn(EmailKey, EmailDescription, allowed: true));

        Assert.Null(await TestHost.StartAsync(host));
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("false", false)]
    [InlineData("yes", false)]
    [InlineData(null, false)]
    public async Task The_opt_out_setting_allows_a_stand_in(string? value, bool starts)
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.AddStandIn(EmailKey, EmailDescription, "Email:AllowStandIn"),
            new Dictionary<string, string?> { ["Email:AllowStandIn"] = value });

        Assert.Equal(starts, await TestHost.StartAsync(host) is null);
    }

    [Fact]
    public async Task Required_false_turns_strict_mode_off()
    {
        var host = TestHost.Build(
            Environments.Production,
            b => b.AddStandIn(EmailKey, EmailDescription),
            new Dictionary<string, string?> { ["StandIns:Required"] = "false" });

        Assert.Null(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task Required_true_turns_strict_mode_on_in_development()
    {
        var host = TestHost.Build(
            Environments.Development,
            b => b.AddStandIn(EmailKey, EmailDescription),
            new Dictionary<string, string?> { ["StandIns:Required"] = "true" });

        Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task Configured_permissive_environments_replace_the_default()
    {
        var settings = new Dictionary<string, string?> { ["StandIns:PermissiveEnvironments:0"] = "Testing" };

        Assert.Null(await TestHost.StartAsync(TestHost.Build("Testing", b => b.AddStandIn(EmailKey, EmailDescription), settings)));
        Assert.NotNull(await TestHost.StartAsync(TestHost.Build(Environments.Development, b => b.AddStandIn(EmailKey, EmailDescription), settings)));
    }

    [Theory]
    [InlineData("Local", true)]
    [InlineData("local", true)]
    [InlineData("Debug", true)]
    [InlineData("Dev-ahmer", true)]
    [InlineData("Development", false)]
    [InlineData("Production", false)]
    public async Task Permissive_environments_follow_the_app_conventions(string environment, bool starts)
    {
        var settings = new Dictionary<string, string?>
        {
            ["StandIns:PermissiveEnvironments:0"] = "Local",
            ["StandIns:PermissiveEnvironments:1"] = "Debug",
            ["StandIns:PermissiveEnvironments:2"] = "Dev-*",
        };

        var host = TestHost.Build(environment, b => b.AddStandIn(EmailKey, EmailDescription), settings);

        Assert.Equal(starts, await TestHost.StartAsync(host) is null);
    }

    [Theory]
    [InlineData("qa.local", true)]
    [InlineData("Development", false)]
    public async Task A_predicate_in_code_replaces_the_list(string environment, bool starts)
    {
        var host = TestHost.Build(
            environment,
            b =>
            {
                b.Services.AddStandInStrictMode(o => o.IsPermissive = env => env.EnvironmentName.EndsWith(".local", StringComparison.OrdinalIgnoreCase));
                b.AddStandIn(EmailKey, EmailDescription);
            },
            new Dictionary<string, string?> { ["StandIns:PermissiveEnvironments:0"] = "Development" });

        Assert.Equal(starts, await TestHost.StartAsync(host) is null);
    }

    [Fact]
    public async Task Required_wins_over_the_predicate()
    {
        var host = TestHost.Build(Environments.Production, b =>
        {
            b.Services.AddStandInStrictMode(o =>
            {
                o.IsPermissive = _ => true;
                o.Required = true;
            });
            b.AddStandIn(EmailKey, EmailDescription);
        });

        Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task Code_configuration_overrides_the_section()
    {
        var host = TestHost.Build(
            Environments.Production,
            b =>
            {
                b.Services.AddStandInStrictMode(options => options.Required = false);
                b.AddStandIn(EmailKey, EmailDescription);
            },
            new Dictionary<string, string?> { ["StandIns:Required"] = "true" });

        Assert.Null(await TestHost.StartAsync(host));
    }

    [Fact]
    public async Task A_key_registered_twice_is_allowed_only_when_every_registration_allows_it()
    {
        var host = TestHost.Build(Environments.Production, b =>
        {
            b.AddStandIn(EmailKey, EmailDescription, allowed: true);
            b.AddStandIn(EmailKey, "Second registration.");
        });

        var failure = Assert.IsType<OptionsValidationException>(await TestHost.StartAsync(host));

        Assert.Single(failure.Failures, f => f.StartsWith(EmailKey, StringComparison.Ordinal));
    }

    [Fact]
    public async Task No_stand_ins_starts_anywhere()
    {
        var host = TestHost.Build(Environments.Production, b => b.Services.AddStandInStrictMode());

        Assert.Null(await TestHost.StartAsync(host));
    }

    [Fact]
    public void Registering_many_times_adds_the_check_and_the_log_once()
    {
        var services = new ServiceCollection();
        services.AddStandIn("a", "A.");
        services.AddStandIn("b", "B.");
        services.AddStandInStrictMode();

        Assert.Single(services, d => d.ServiceType == typeof(IValidateOptions<StandInStartupCheck>));
        Assert.Single(services, d => d.ServiceType == typeof(IHostedService));
        Assert.Single(services, d => d.ServiceType == typeof(IConfigureOptions<StandInOptions>));
    }

    [Theory]
    [InlineData("", "A description.")]
    [InlineData(" ", "A description.")]
    [InlineData("key", "")]
    public void Blank_key_or_description_is_refused(string key, string description)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().AddStandIn(key, description));
    }

    [Fact]
    public void Blank_opt_out_key_is_refused()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().AddStandIn("key", "A description.", optOutKey: " "));
    }
}
