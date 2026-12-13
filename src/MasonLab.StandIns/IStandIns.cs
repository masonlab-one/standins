namespace MasonLab.StandIns;

/// <summary>The stand-ins this app registered, for a status page, an admin banner or a test.</summary>
public interface IStandIns
{
    /// <summary>Every stand-in in effect, one per key, in registration order.</summary>
    IReadOnlyList<StandIn> All { get; }

    /// <summary>True when stand-ins that are not allowed fail start-up in this environment.</summary>
    bool IsStrict { get; }

    /// <summary>
    /// True when strict mode is off where it would normally apply (<c>StandIns:Required=false</c>, or a permissive
    /// <c>Production</c>). Stand-ins in effect are then logged as warnings and reported as degraded.
    /// </summary>
    bool IsLifted { get; }

    /// <summary>
    /// The stand-ins that fail start-up: every forbidden one, plus, in strict mode, those not allowed.
    /// </summary>
    IReadOnlyList<StandIn> Blocking { get; }
}
