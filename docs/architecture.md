# Architecture

_Step 6 of 7 in the [reading order](README.md#reading-order)._

The package is a single project with no folders. It plugs into the generic host through three standard extension
points: options validation (to fail start-up), a hosted service (to log) and a health check (to report).

```mermaid
flowchart LR
    subgraph App["Your composition code"]
        A["AddStandIn / ForbidStandIn"]
        S["AddStandInStrictMode"]
        H["AddHealthChecks().AddStandIns()"]
    end

    A -->|"adds a StandInRegistration singleton"| DI[(Service collection)]
    A -->|"calls once"| S
    H -->|"calls once"| S
    S --> O["StandInOptions<br/>(StandInOptionsSetup reads the StandIns section)"]
    S --> G["StandInGuard<br/>IValidateOptions, ValidateOnStart"]
    S --> R["StandInRegistry<br/>(IStandIns)"]
    S --> P["StandInReporter<br/>(hosted service)"]
    H --> C["StandInHealthCheck"]

    G -->|reads| DI
    R -->|reads| DI
    G --> O
    R --> O
    P --> R
    C --> R
```

## Types

| Type | Visibility | Role |
| --- | --- | --- |
| `StandInServiceCollectionExtensions` | public | `AddStandIn`, `ForbidStandIn`, `AddStandInStrictMode` on `IServiceCollection`. |
| `StandInHostApplicationBuilderExtensions` | public | The same calls on `IHostApplicationBuilder`. |
| `StandInHealthChecksBuilderExtensions` | public | `AddStandIns()` on `IHealthChecksBuilder`. |
| `StandInOptions` | public | `Required`, `PermissiveEnvironments`, `IsPermissive`; answers `IsStrict` and `IsLifted`. |
| `StandIn` | public | One resolved stand-in: key, description, allowed, forbidden, opt-out key. |
| `IStandIns` | public | Read model for apps: `All`, `Blocking`, `IsStrict`, `IsLifted`. |
| `StandInRegistration` | internal | What one `AddStandIn` or `ForbidStandIn` call recorded. |
| `StandInRegistry` | internal | Implements `IStandIns`; merges registrations into `StandIn` values. |
| `StandInOptionsSetup` | internal | Reads the `StandIns` configuration section by hand (trim- and AOT-safe). |
| `StandInGuard` | internal | Fails `ValidateOnStart` with every blocking stand-in. |
| `StandInReporter` | internal | Hosted service that logs one line per stand-in at start. |
| `StandInHealthCheck` | internal | Reports `Degraded` (or your failure status) while stand-ins serve a strict or lifted environment. |

## Design rules

- **Record where the choice is made.** Registration happens on the branch of composition code that picks the fallback,
  so the package never guesses which services are stand-ins.
- **Judge late, judge once.** Nothing is decided at registration. The guard runs when the host starts, after every
  registration, so one failed start lists everything to fix.
- **Configuration first, code wins.** `StandInOptionsSetup` is registered before any code configuration, so options
  passed in code override the `StandIns` section.
- **No reflection binding.** The section is read key by key, so the package stays trim- and AOT-safe and works when
  no `IConfiguration` is registered.
- **Idempotent setup.** `AddStandInStrictMode` can be called any number of times; the services are added once and
  each extra `configure` delegate is layered on.

---

<!-- nav -->
- Previous: [Report stand-ins](flows/report-stand-ins.md)
- [Documentation home](README.md)
- Next: [Release a version](flows/release.md)
