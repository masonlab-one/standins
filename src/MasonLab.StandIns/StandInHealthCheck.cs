using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MasonLab.StandIns;

/// <summary>
/// Degraded while a stand-in serves a strict environment or one where strict mode was lifted; healthy otherwise, listing
/// any stand-ins.
/// </summary>
internal sealed class StandInHealthCheck(IStandIns standIns) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var all = standIns.All;
        var data = all.ToDictionary(standIn => standIn.Key, object (standIn) => standIn.Description, StringComparer.Ordinal);
        if (all.Count == 0)
        {
            return Task.FromResult(HealthCheckResult.Healthy("No stand-ins.", data));
        }

        return Task.FromResult(standIns.IsStrict || standIns.IsLifted
            ? new HealthCheckResult(context.Registration.FailureStatus, $"{all.Count} stand-in(s) in effect: {string.Join(", ", all.Select(s => s.Key))}.", data: data)
            : HealthCheckResult.Healthy($"{all.Count} stand-in(s), expected in this environment.", data));
    }
}
