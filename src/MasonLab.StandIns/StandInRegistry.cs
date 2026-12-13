using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns;

internal sealed class StandInRegistry(IServiceProvider services, IHostEnvironment environment, IOptions<StandInOptions> options)
    : IStandIns
{
    private readonly Lazy<IReadOnlyList<StandIn>> all = new(() => Resolve(services));

    public IReadOnlyList<StandIn> All => all.Value;

    public bool IsStrict => options.Value.IsStrict(environment);

    public IReadOnlyList<StandIn> Blocking => IsStrict ? [.. All.Where(standIn => !standIn.Allowed)] : [];

    // A key registered twice stays one stand-in, allowed only when every registration allows it.
    internal static IReadOnlyList<StandIn> Resolve(IServiceProvider services)
    {
        var configuration = services.GetService<IConfiguration>();
        return
        [
            .. services.GetServices<StandInRegistration>()
                .Select(registration => new StandIn(
                    registration.Key,
                    registration.Description,
                    registration.Allowed || IsTrue(configuration, registration.OptOutKey),
                    registration.OptOutKey))
                .GroupBy(standIn => standIn.Key, StringComparer.Ordinal)
                .Select(group => group.First() with { Allowed = group.All(standIn => standIn.Allowed) }),
        ];
    }

    private static bool IsTrue(IConfiguration? configuration, string? key) =>
        key is not null && bool.TryParse(configuration?[key], out var value) && value;
}
