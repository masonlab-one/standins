namespace MasonLab.StandIns;

/// <summary>
/// A capability served by a stand-in instead of its real provider, such as email that is only logged.
/// </summary>
/// <param name="Key">A stable, unique id, such as <c>email.log-only</c>.</param>
/// <param name="Description">What happens instead and what to configure, shown in the start-up failure and the log.</param>
/// <param name="Allowed">True when the app was told to run with this stand-in outside the permissive environments.</param>
/// <param name="OptOutKey">The configuration key that allows it, such as <c>Email:AllowStandIn</c>; null when none can.</param>
public sealed record StandIn(string Key, string Description, bool Allowed, string? OptOutKey)
{
    /// <summary>
    /// True when the stand-in was registered with <c>ForbidStandIn</c>: it fails start-up in every environment, and no
    /// <see cref="StandInOptions"/> setting or opt-out can allow it.
    /// </summary>
    public bool Forbidden { get; init; }

    /// <summary>The description, followed by how to allow the stand-in when it can be allowed.</summary>
    public string Describe() => Forbidden || OptOutKey is null
        ? $"{Key}: {Description}"
        : $"{Key}: {Description} To run with it anyway, set {OptOutKey}=true.";

    /// <inheritdoc />
    public override string ToString() => Describe();
}
