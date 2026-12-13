using Microsoft.Extensions.Hosting;

namespace MasonLab.StandIns;

/// <summary>Which environments accept stand-ins. Bound from the <c>StandIns</c> configuration section.</summary>
public sealed class StandInOptions
{
    /// <summary>The configuration section the options bind from.</summary>
    public const string SectionName = "StandIns";

    /// <summary>
    /// Forces strict mode on (true) or off (false) in every environment, ahead of every other option. Turning it off
    /// never lifts a stand-in registered with <c>ForbidStandIn</c>, and the stand-ins it lets through are logged as
    /// warnings and reported as degraded.
    /// </summary>
    public bool? Required { get; set; }

    /// <summary>
    /// Names of the environments where stand-ins are expected and never fail start-up, such as <c>Local</c> or
    /// <c>Debug</c>. Matching ignores case, and a trailing <c>*</c> matches a prefix (<c>Dev-*</c>). Null means .NET's
    /// own <c>Development</c> alone.
    /// <para>
    /// A list <b>replaces</b> that default rather than adding to it: <c>["Local"]</c> makes <c>Development</c> strict.
    /// Include <c>Development</c> in the list to keep it permissive.
    /// </para>
    /// </summary>
    public IList<string>? PermissiveEnvironments { get; set; }

    /// <summary>
    /// Decides in code which environments are permissive, for rules a list of names cannot express. When set, it
    /// replaces <see cref="PermissiveEnvironments"/>; <see cref="Required"/> still wins over it.
    /// </summary>
    public Func<IHostEnvironment, bool>? IsPermissive { get; set; }

    /// <summary>Whether stand-ins that are not allowed fail start-up in <paramref name="environment"/>.</summary>
    public bool IsStrict(IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (Required is { } required)
        {
            return required;
        }

        if (IsPermissive is { } isPermissive)
        {
            return !isPermissive(environment);
        }

        var permissive = PermissiveEnvironments ?? [Environments.Development];
        return !permissive.Any(pattern => Matches(pattern, environment.EnvironmentName));
    }

    /// <summary>
    /// Whether strict mode is off where it would normally apply: <see cref="Required"/> is false, or the environment is
    /// <c>Production</c> and was made permissive. Stand-ins in effect are then warned about and reported as degraded.
    /// </summary>
    public bool IsLifted(IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        return !IsStrict(environment) && (Required == false || environment.IsProduction());
    }

    private static bool Matches(string pattern, string name) => pattern.EndsWith('*')
        ? name.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase)
        : string.Equals(pattern, name, StringComparison.OrdinalIgnoreCase);
}
