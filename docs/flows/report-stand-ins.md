# Report stand-ins

_Step 5 of 7 in the [reading order](../README.md#reading-order)._

Stand-ins that are allowed to run should stay visible. Three outputs show them: a log line per stand-in at start, an
optional health check, and the `IStandIns` service for your own UI.

## Start-up log

`StandInReporter` is a hosted service. Hosted services start after options validation, so it only runs once the
[start-up check](startup-check.md) has passed.

```mermaid
sequenceDiagram
    autonumber
    participant Host as Generic host
    participant Rep as StandInReporter
    participant SI as IStandIns
    participant Log as ILogger

    Host->>Rep: StartAsync
    Rep->>SI: IsStrict, IsLifted
    alt strict or lifted
        Rep->>Rep: level = Warning
    else permissive
        Rep->>Rep: level = Information
    end
    loop each stand-in in All
        Rep->>Log: "Stand-in in effect ({Key}): {Description}" (EventId 1)
    end
```

## Health check

`AddHealthChecks().AddStandIns(name = "stand-ins", failureStatus = Degraded, tags)` adds `StandInHealthCheck`.

```mermaid
flowchart TD
    C([CheckHealthAsync]) --> N{"Any stand-ins?"}
    N -->|no| H1(["Healthy: 'No stand-ins.'"])
    N -->|yes| S{"Strict or lifted?"}
    S -->|yes| D(["failureStatus: 'N stand-in(s) in effect: keys'"])
    S -->|no| H2(["Healthy: 'N stand-in(s), expected in this environment.'"])
```

In every case the result's data maps each key to its description, so a health UI shows what is in effect.

## IStandIns

`IStandIns` is a singleton backed by `StandInRegistry`. The stand-in list is resolved once, on first use, and cached.

| Member | Meaning |
| --- | --- |
| `All` | Every stand-in after merging repeated keys. |
| `Blocking` | Those that would fail start-up now: forbidden ones, plus those not allowed in a strict environment. |
| `IsStrict` | Result of [strict mode](decide-strict-mode.md) for the current environment. |
| `IsLifted` | Strict mode was switched off where it would apply. |

Typical uses: an admin banner ("email is log-only"), a status page, or a test that asserts a configuration has no
stand-ins.

---

<!-- nav -->
- Previous: [Start-up check](startup-check.md)
- [Documentation home](../README.md)
- Next: [Architecture](../architecture.md)
