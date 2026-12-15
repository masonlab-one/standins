using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MasonLab.StandIns;

namespace Microsoft.Extensions.DependencyInjection;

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
