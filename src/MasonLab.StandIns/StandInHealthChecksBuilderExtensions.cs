using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MasonLab.StandIns;

namespace Microsoft.Extensions.DependencyInjection;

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
