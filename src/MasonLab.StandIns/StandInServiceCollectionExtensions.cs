using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MasonLab.StandIns;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers stand-ins and the start-up check that refuses them outside the permissive environments.</summary>
public static class StandInServiceCollectionExtensions
{
    /// <summary>
    /// Records that <paramref name="key"/> is served by a stand-in that is never allowed in a strict environment. Call
    /// it on the branch that picks the fallback.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="key">A stable, unique id, such as <c>payments.sandbox</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddStandIn(this IServiceCollection services, string key, string description) =>
        services.AddStandIn(key, description, allowed: false);

    /// <summary>
    /// Records that <paramref name="key"/> is served by a stand-in. Call it on the branch that picks the fallback.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="allowed">True to run with it in strict environments too.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddStandIn(this IServiceCollection services, string key, string description, bool allowed)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return services.Register(new StandInRegistration(key, description, allowed, null));
    }

    /// <summary>
    /// Records that <paramref name="key"/> is served by a stand-in, allowed when the boolean setting
    /// <paramref name="optOutKey"/> is true (read at start, so any configuration source works).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="optOutKey">The configuration key that allows it, such as <c>Email:AllowStandIn</c>.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddStandIn(this IServiceCollection services, string key, string description, string optOutKey)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(optOutKey);
        return services.Register(new StandInRegistration(key, description, false, optOutKey));
    }

    /// <summary>
    /// Records that <paramref name="key"/> is served by a stand-in, allowed when <paramref name="allowed"/> is true or the
    /// boolean setting <paramref name="optOutKey"/> is (read at start). Use it when the app reads its opt-out itself
    /// but <see cref="IStandIns"/> and the failure should still name the setting.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="allowed">True to run with it in strict environments too.</param>
    /// <param name="optOutKey">The configuration key that allows it, such as <c>Email:AllowStandIn</c>.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddStandIn(this IServiceCollection services, string key, string description, bool allowed, string optOutKey)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(optOutKey);
        return services.Register(new StandInRegistration(key, description, allowed, optOutKey));
    }

    /// <summary>
    /// Records that <paramref name="key"/> is served by a stand-in the app must never run with, such as a payment
    /// sandbox in production: once registered, the host does not start, whatever the <see cref="StandInOptions"/> say
    /// (<c>Required=false</c> and <c>PermissiveEnvironments</c> cannot lift it). Call it only on the branch where the
    /// stand-in is forbidden, for example inside an <c>IsProduction()</c> check.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="key">A stable, unique id, such as <c>payments.sandbox</c>.</param>
    /// <param name="description">What happens instead and what to change.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection ForbidStandIn(this IServiceCollection services, string key, string description)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return services.Register(new StandInRegistration(key, description, false, null, Forbidden: true));
    }

    /// <summary>
    /// Registers the start-up check, the start-up log and <see cref="IStandIns"/>. <c>AddStandIn</c> calls it; call it
    /// yourself to configure the options in code. Safe to call more than once.
    /// </summary>
    public static IServiceCollection AddStandInStrictMode(this IServiceCollection services, Action<StandInOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var alreadyAdded = services.Any(descriptor => descriptor.ImplementationType == typeof(StandInGuard));
        if (!alreadyAdded)
        {
            // Configuration first, so code passed to any call can override it.
            services.AddSingleton<IConfigureOptions<StandInOptions>, StandInOptionsSetup>();
        }

        var options = services.AddOptions<StandInOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        if (alreadyAdded)
        {
            return services;
        }

        services.AddOptions<StandInStartupCheck>().ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<StandInStartupCheck>, StandInGuard>());
        services.TryAddSingleton<IStandIns, StandInRegistry>();
        services.AddHostedService<StandInReporter>();
        return services;
    }

    private static IServiceCollection Register(this IServiceCollection services, StandInRegistration registration)
    {
        services.AddStandInStrictMode();
        services.AddSingleton(registration);
        return services;
    }
}

/// <summary>The same registrations on a host builder.</summary>
public static class StandInHostApplicationBuilderExtensions
{
    /// <inheritdoc cref="StandInServiceCollectionExtensions.AddStandIn(IServiceCollection, string, string)"/>
    /// <param name="builder">The host builder.</param>
    /// <param name="key">A stable, unique id, such as <c>payments.sandbox</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <returns>The host builder.</returns>
    public static IHostApplicationBuilder AddStandIn(this IHostApplicationBuilder builder, string key, string description)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddStandIn(key, description);
        return builder;
    }

    /// <inheritdoc cref="StandInServiceCollectionExtensions.AddStandIn(IServiceCollection, string, string, bool)"/>
    /// <param name="builder">The host builder.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="allowed">True to run with it in strict environments too.</param>
    /// <returns>The host builder.</returns>
    public static IHostApplicationBuilder AddStandIn(this IHostApplicationBuilder builder, string key, string description, bool allowed)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddStandIn(key, description, allowed);
        return builder;
    }

    /// <inheritdoc cref="StandInServiceCollectionExtensions.AddStandIn(IServiceCollection, string, string, string)"/>
    /// <param name="builder">The host builder.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="optOutKey">The configuration key that allows it, such as <c>Email:AllowStandIn</c>.</param>
    /// <returns>The host builder.</returns>
    public static IHostApplicationBuilder AddStandIn(this IHostApplicationBuilder builder, string key, string description, string optOutKey)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddStandIn(key, description, optOutKey);
        return builder;
    }

    /// <inheritdoc cref="StandInServiceCollectionExtensions.AddStandIn(IServiceCollection, string, string, bool, string)"/>
    /// <param name="builder">The host builder.</param>
    /// <param name="key">A stable, unique id, such as <c>email.log-only</c>.</param>
    /// <param name="description">What happens instead and what to configure.</param>
    /// <param name="allowed">True to run with it in strict environments too.</param>
    /// <param name="optOutKey">The configuration key that allows it, such as <c>Email:AllowStandIn</c>.</param>
    /// <returns>The host builder.</returns>
    public static IHostApplicationBuilder AddStandIn(this IHostApplicationBuilder builder, string key, string description, bool allowed, string optOutKey)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddStandIn(key, description, allowed, optOutKey);
        return builder;
    }

    /// <inheritdoc cref="StandInServiceCollectionExtensions.ForbidStandIn(IServiceCollection, string, string)"/>
    /// <param name="builder">The host builder.</param>
    /// <param name="key">A stable, unique id, such as <c>payments.sandbox</c>.</param>
    /// <param name="description">What happens instead and what to change.</param>
    /// <returns>The host builder.</returns>
    public static IHostApplicationBuilder ForbidStandIn(this IHostApplicationBuilder builder, string key, string description)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.ForbidStandIn(key, description);
        return builder;
    }
}

/// <summary>Adds the stand-in health check.</summary>
public static class StandInHealthChecksBuilderExtensions
{
    /// <summary>
    /// Adds a check that is degraded (or <paramref name="failureStatus"/>) while a stand-in serves a strict environment
    /// or one where strict mode was lifted.
    /// </summary>
    public static IHealthChecksBuilder AddStandIns(
        this IHealthChecksBuilder builder,
        string name = "stand-ins",
        Diagnostics.HealthChecks.HealthStatus failureStatus = Diagnostics.HealthChecks.HealthStatus.Degraded,
        IEnumerable<string>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddStandInStrictMode();
        return builder.AddCheck<StandInHealthCheck>(name, failureStatus, tags ?? []);
    }
}
