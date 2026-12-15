# Troubleshooting and FAQ

_Step 7 of 7 in the [reading order](README.md#reading-order)._

Answers to the problems people hit first. Each links to the page with the full detail.

## The app will not start: "Real providers are required in the 'Production' environment"

A stand-in is registered and the environment is strict. The lines above the summary name each stand-in and what to
set. Pick one:

- Configure the real provider the description names, such as `Smtp:Host`.
- Set the stand-in's opt-out key to `true`, if it has one, to run with it on purpose.
- Add the environment to `StandIns:PermissiveEnvironments` if it is really a development environment.

Full list of fixes: [Start-up check](flows/startup-check.md#fixing-a-failed-start).

## The app will not start: "These stand-ins are forbidden"

`ForbidStandIn` was called for that key. No setting can allow it; remove the condition in code that registers it, or
fix the setting that makes the app pick it.

## My `Staging` environment is strict, but I want it permissive

Only `Development` is permissive by default. Set `StandIns:PermissiveEnvironments` to `[ "Development", "Staging" ]`.
The list replaces the default, so keep `Development` in it. See [Decide strict mode](flows/decide-strict-mode.md).

## I set the opt-out key, but start-up still fails

- The value must read as `true` (case is ignored). `1` or `yes` are not `true`.
- Check the key path matches exactly, including the section, such as `Email:AllowStandIn`. In environment variables,
  use `__` for `:`: `Email__AllowStandIn=true`.
- If the same key is registered twice, it is forbidden if any registration forbids it.
  See [merging repeated keys](flows/register-stand-in.md#resolving-registrations-into-stand-ins).

## Nothing is logged at start-up

The start-up log only runs after the check passes, and only when at least one stand-in is registered. Check that the
log level for `MasonLab.StandIns` is `Information` or lower. See [Report stand-ins](flows/report-stand-ins.md).

## The health check says Degraded

That is by design: stand-ins are in effect in a strict environment (allowed ones included) or the check was lifted.
Pass `failureStatus: HealthStatus.Healthy` to `AddStandIns` if you only want the data, not the status.

## Does it slow down start-up or requests?

No. The list is resolved once, on first use, and cached. Requests are not touched.

## Can I use it without ASP.NET Core?

Yes. It works with any generic host (worker services, console apps using `Host.CreateApplicationBuilder`).

---

<!-- nav -->
- Previous: [API reference](reference.md)
- [Documentation home](README.md)
