# API reference

_Step 6 of 7 in the [reading order](README.md#reading-order)._

Every public type in the package, the settings it reads, and the behaviour you can rely on. For how each piece works
step by step, follow the links to the flow pages.

## Calls you make

| Call | On | What it does |
| --- | --- | --- |
| `AddStandIn(key, description, [allowed], [optOutKey])` | `IServiceCollection`, `IHostApplicationBuilder` | Records that a fallback is in use. See [Register a stand-in](flows/register-stand-in.md). |
| `ForbidStandIn(key, description)` | `IServiceCollection`, `IHostApplicationBuilder` | Records a fallback that must never run, in any environment. |
| `AddStandInStrictMode([configure])` | `IServiceCollection` | Adds the start-up check, the start-up log and `IStandIns`. Called for you by `AddStandIn`; call it yourself to set options in code. |
| `AddStandIns([name], [failureStatus], [tags])` | `IHealthChecksBuilder` | Adds the stand-ins health check. See [Report stand-ins](flows/report-stand-ins.md#health-check). |

## Types you use

| Type | What it is |
| --- | --- |
| `StandInOptions` | `Required`, `PermissiveEnvironments` and `IsPermissive`, plus `IsStrict(environment)` and `IsLifted(environment)`. See [Decide strict mode](flows/decide-strict-mode.md). |
| `IStandIns` | Inject it to read what is in effect: `All`, `Blocking`, `IsStrict`, `IsLifted`. |
| `StandIn` | One stand-in after merging: `Key`, `Description`, `Allowed`, `Forbidden`, `OptOutKey`, and `Describe()`. |

## Settings

All settings live in the `StandIns` configuration section and can come from any configuration source
(`appsettings.json`, environment variables such as `StandIns__Required`, command-line arguments). Options set in code
win over configuration.

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `StandIns:Required` | `true` / `false` | not set | `true` makes every environment strict; `false` switches the check off (lifted). |
| `StandIns:PermissiveEnvironments` | list of names | `[ "Development" ]` | Environments where stand-ins are expected. A trailing `*` matches a prefix. A list replaces the default. |
| your opt-out key, such as `Email:AllowStandIn` | `true` / `false` | not set | `true` allows that one stand-in in a strict environment. |

## Behaviour you can rely on

- **Nothing is decided at registration.** The check runs once when the host starts, after every registration, so one
  failed start lists every stand-in to fix.
- **Forbidden always wins.** No setting can allow a forbidden stand-in.
- **Repeated keys merge strictly.** A key registered twice is allowed only if every registration allows it, and
  forbidden if any registration forbids it.
- **Allowed is never silent.** An allowed stand-in in a strict environment still logs a warning and still shows in the
  health check.
- **Code wins over configuration.** A `configure` delegate passed to `AddStandInStrictMode` runs after the `StandIns`
  section is read.
- **Trim- and AOT-safe.** No reflection binding; the package works with Native AOT and without an `IConfiguration`.

---

<!-- nav -->
- Previous: [Report stand-ins](flows/report-stand-ins.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
