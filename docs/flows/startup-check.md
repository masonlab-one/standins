# Start-up check

_Step 4 of 7 in the [reading order](../README.md#reading-order)._

The check that stops a host from starting while stand-ins it must not run are in place.

## Example

Nothing extra is needed: the first `AddStandIn` or `ForbidStandIn` call adds the check. This program fails to start in
`Production` when `Smtp:Host` is empty, and shows how to catch the failure in a test or a custom host.

```csharp
using MasonLab.StandIns;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.AddStandIn(
        "email.log-only",
        "No SMTP host is configured, so email is only logged. Set Smtp:Host.",
        optOutKey: "Email:AllowStandIn");
}

var app = builder.Build();

try
{
    await app.StartAsync(); // the check runs here, before the app takes traffic
}
catch (OptionsValidationException ex)
{
    // One message per blocking stand-in, all at once.
    foreach (var failure in ex.Failures)
    {
        Console.Error.WriteLine(failure);
    }

    return 1;
}

await app.WaitForShutdownAsync();
return 0;
```

Run it with `ASPNETCORE_ENVIRONMENT=Production dotnet run` and it prints:

```text
email.log-only: No SMTP host is configured, so email is only logged. Set Smtp:Host. To run with it anyway, set Email:AllowStandIn=true.
Real providers are required in the 'Production' environment (see the StandIns section).
```

Add `Email__AllowStandIn=true` and it starts, logging the stand-in as a warning.

## When it runs

`AddStandInStrictMode` adds an options check with `ValidateOnStart()`. The host runs it during `StartAsync`, after the
service provider is built. That
is after every registration, so one failure lists every stand-in.

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant Host as Generic host
    participant Val as Options validation
    participant Guard as Start-up check
    participant Reg as Registrations
    participant O as StandInOptions

    Host->>Val: StartAsync: validate ValidateOnStart options
    Val->>Guard: validate
    Guard->>O: IsStrict(environment)
    Guard->>Reg: resolve
    Reg-->>Guard: merged stand-ins
    Guard->>Guard: Blocking = Forbidden, or (strict and not Allowed)
    alt nothing blocking
        Guard-->>Val: Success
        Val-->>Host: continue start-up
    else one or more blocking
        Guard-->>Val: Fail(one line per stand-in + summary)
        Val-->>Host: OptionsValidationException
        Host-->>Host: start-up fails, app exits
    end
```

## What blocks

```mermaid
flowchart TD
    X["Stand-in"] --> F{"Forbidden?"}
    F -->|yes| B([blocks, in every environment])
    F -->|no| S{"Strict environment?"}
    S -->|no| OK([runs])
    S -->|yes| A{"Allowed?"}
    A -->|yes| OK2([runs, logged as a warning])
    A -->|no| B2([blocks])
```

## The failure message

Each blocking stand-in contributes `StandIn.Describe()`:

- `key: description` for forbidden stand-ins and those with no opt-out key.
- `key: description To run with it anyway, set <optOutKey>=true.` when an opt-out key exists.

Then one summary line:

- All forbidden: `These stand-ins are forbidden in the '<env>' environment; no StandIns setting can allow them.`
- Otherwise: `Real providers are required in the '<env>' environment (see the StandIns section).`

The host wraps these in an `OptionsValidationException`, so they appear in the start-up log and in the exception
message.

## Fixing a failed start

| You want to | Do this |
| --- | --- |
| Use the real provider | Set the configuration the description names, such as `Smtp:Host`. |
| Run with this stand-in on purpose | Set its opt-out key to `true`, or pass `allowed: true` in code. |
| Treat this environment as a development one | Add its name to `StandIns:PermissiveEnvironments`. |
| Switch the check off everywhere | `StandIns:Required=false` (lifts it; stand-ins are still reported). |
| Run a forbidden stand-in | Not possible by configuration. Remove the condition in code, or the setting that triggers it. |

---

<!-- nav -->
- Previous: [Decide strict mode](decide-strict-mode.md)
- [Documentation home](../README.md)
- Next: [Report stand-ins](report-stand-ins.md)
