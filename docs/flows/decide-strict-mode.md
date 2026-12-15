# Decide strict mode

_Step 3 of 7 in the [reading order](../README.md#reading-order)._

`StandInOptions.IsStrict(environment)` answers one question: may stand-ins that are not allowed run here? The
[start-up check](startup-check.md), the [reporter and health check](report-stand-ins.md) all use this answer.

## Where the options come from

```mermaid
sequenceDiagram
    autonumber
    participant Host as Options system
    participant Setup as StandInOptionsSetup
    participant Cfg as IConfiguration
    participant Code as configure delegates

    Host->>Setup: Configure(options)
    Setup->>Cfg: GetSection("StandIns")
    alt no IConfiguration registered
        Setup-->>Host: leave defaults
    else section present
        Setup->>Setup: Required = bool.TryParse(StandIns:Required)
        Setup->>Setup: PermissiveEnvironments = non-empty children
    end
    Host->>Code: each AddStandInStrictMode(configure), in order
    Note over Host,Code: Code runs after configuration, so it wins
```

## The decision

```mermaid
flowchart TD
    S([IsStrict]) --> R{"Required set?"}
    R -->|true| T1([strict])
    R -->|false| F1([not strict])
    R -->|not set| P{"IsPermissive delegate set?"}
    P -->|yes| D{"delegate(environment)"}
    D -->|true| F2([not strict])
    D -->|false| T2([strict])
    P -->|no| L{"PermissiveEnvironments set?"}
    L -->|yes| M{"environment name matches<br/>an entry?"}
    L -->|no| DEF{"name is 'Development'?"}
    M -->|yes| F3([not strict])
    M -->|no| T3([strict])
    DEF -->|yes| F4([not strict])
    DEF -->|no| T4([strict])
```

Matching rules for `PermissiveEnvironments`:

- Case is ignored.
- A trailing `*` matches a prefix: `Dev-*` matches `Dev-alice` and `DEV-ci`.
- A list **replaces** the default. `[ "Local" ]` makes `Development` strict; add `"Development"` to keep it permissive.

## Lifted

`IsLifted(environment)` is true when strict mode is off **and** either `Required` is `false` or the environment is
`Production`. It means someone switched the check off where it would normally apply. The host starts, but the
[reporter](report-stand-ins.md) still logs warnings and the health check still reports the failure status.

| Environment | Settings | Strict | Lifted |
| --- | --- | --- | --- |
| `Development` | none | no | no |
| `Staging` | none | yes | no |
| `Production` | none | yes | no |
| `Production` | `StandIns:Required=false` | no | yes |
| `Production` | `PermissiveEnvironments: [ "Production" ]` | no | yes |
| `Staging` | `StandIns:Required=false` | no | yes |
| `Development` | `StandIns:Required=true` | yes | no |

Forbidden stand-ins ignore all of this; see the [start-up check](startup-check.md).

---

<!-- nav -->
- Previous: [Register a stand-in](register-stand-in.md)
- [Documentation home](../README.md)
- Next: [Start-up check](startup-check.md)
