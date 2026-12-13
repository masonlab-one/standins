using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MasonLab.StandIns;

// The options type ValidateOnStart checks. It holds nothing; keeping it apart from StandInOptions lets IStandIns read the
// options in a strict environment without tripping the check.
#pragma warning disable S2094 // Deliberately empty: it only gives ValidateOnStart a type of its own.
internal sealed class StandInStartupCheck;
#pragma warning restore S2094

// Runs at start, after composition registered every stand-in, and names them all in one failure.
internal sealed class StandInGuard(IServiceProvider services, IHostEnvironment environment, IOptions<StandInOptions> options)
    : IValidateOptions<StandInStartupCheck>
{
    public ValidateOptionsResult Validate(string? name, StandInStartupCheck check)
    {
        if (!options.Value.IsStrict(environment))
        {
            return ValidateOptionsResult.Skip;
        }

        var blocking = StandInRegistry.Resolve(services).Where(standIn => !standIn.Allowed).Select(standIn => standIn.Describe()).ToList();
        return blocking.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
            [
                .. blocking,
                $"Real providers are required in the '{environment.EnvironmentName}' environment (see the {StandInOptions.SectionName} section).",
            ]);
    }
}
