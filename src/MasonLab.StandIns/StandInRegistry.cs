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

    public bool IsLifted => options.Value.IsLifted(environment);

    public IReadOnlyList<StandIn> Blocking => Block(All, IsStrict);

    internal static IReadOnlyList<StandIn> Block(IReadOnlyList<StandIn> all, bool strict) =>
        [.. all.Where(standIn => standIn.Forbidden || (strict && !standIn.Allowed))];

    // A key registered twice stays one stand-in: allowed only when every registration allows it, forbidden when any
    // forbids it, and described by every distinct description.
    internal static IReadOnlyList<StandIn> Resolve(IServiceProvider services)
    {
        var configuration = services.GetService<IConfiguration>();
        return
        [
            .. services.GetServices<StandInRegistration>()
                .Select(registration => new StandIn(
                    registration.Key,
                    registration.Description,
                    !registration.Forbidden && (registration.Allowed || IsTrue(configuration, registration.OptOutKey)),
                    registration.OptOutKey) { Forbidden = registration.Forbidden })
                .GroupBy(standIn => standIn.Key, StringComparer.Ordinal)
                .Select(group => group.First() with
                {
                    Description = string.Join(" ", group.Select(standIn => standIn.Description).Distinct(StringComparer.Ordinal)),
                    Allowed = group.All(standIn => standIn.Allowed),
                    Forbidden = group.Any(standIn => standIn.Forbidden),
                    OptOutKey = group.Select(standIn => standIn.OptOutKey).FirstOrDefault(optOutKey => optOutKey is not null),
                }),
        ];
    }

    private static bool IsTrue(IConfiguration? configuration, string? key) =>
        key is not null && bool.TryParse(configuration?[key], out var value) && value;
}
