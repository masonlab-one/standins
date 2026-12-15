# MasonLab.StandIns documentation

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/standins#readme)
has the short pitch and quick reference.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. It walks the whole journey and links each
step to its flow page; every page ends with links to the previous and next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Start here: install to first end-to-end use, one step at a time, with links to each flow. |
| 2 | [Register a stand-in](flows/register-stand-in.md) | `AddStandIn` and `ForbidStandIn`: what a call records, and how repeated keys merge. |
| 3 | [Decide strict mode](flows/decide-strict-mode.md) | How the environment, settings and code decide whether stand-ins are allowed. |
| 4 | [Start-up check](flows/startup-check.md) | The check that refuses to start the host and names every stand-in to fix. |
| 5 | [Report stand-ins](flows/report-stand-ins.md) | The start-up log lines, the health check and `IStandIns`. |
| 6 | [Architecture](architecture.md) | The types, who registers them and how they depend on each other. |
| 7 | [Release a version](flows/release.md) | How a tag on `main` becomes a package on nuget.org. |

How the package works, from first install to every flow inside it. New here? Go to
[Getting started](getting-started.md). The project [README](https://github.com/masonlab-one/standins#readme)
has the short pitch and quick reference.

- **Stand-in:** a fallback the app picks when a real provider is not configured (log-only email, a sandbox payment
  provider). Each has a key, such as `email.log-only`.
- **Strict environment:** one where stand-ins block start-up unless allowed.
- **Permissive environment:** one where stand-ins are expected (by default, `Development`).
- **Allowed:** a stand-in that may run in a strict environment, through `allowed: true` or its opt-out setting.
- **Forbidden:** a stand-in that blocks start-up everywhere, whatever is configured.
- **Lifted:** strict mode switched off where it would apply (`StandIns:Required=false`, or `Production` listed as
  permissive). The host starts, but stand-ins are still reported as warnings.
