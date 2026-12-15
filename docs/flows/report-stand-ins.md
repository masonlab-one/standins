# Report stand-ins

_Step 5 of 7 in the [reading order](../README.md#reading-order)._

Stand-ins that are allowed to run should stay visible. Three outputs show them: a log line per stand-in at start, an
optional health check, and the `IStandIns` service for your own UI.

## Example

A health check plus an admin endpoint that lists what is in effect, using `IStandIns`.

```csharp
using MasonLab.StandIns;

var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.AddStandIn(
        "email.log-only",
        "No SMTP host is configured, so email is only logged. Set Smtp:Host.",
        optOutKey: "Email:AllowStandIn");
}

// Degraded (the default failure status) while a stand-in serves a strict environment.
builder.Services.AddHealthChecks().AddStandIns(tags: ["ready"]);

var app = builder.Build();

app.MapHealthChecks("/health");

// Feed an admin banner or status page.
app.MapGet("/admin/stand-ins", (IStandIns standIns) => new
{
    standIns.IsStrict,
    standIns.IsLifted,
    InEffect = standIns.All.Select(s => new { s.Key, s.Description, s.Allowed, s.Forbidden }),
    WouldBlockStart = standIns.Blocking.Select(s => s.Key),
});

app.Run();
```

In a test, assert that a production-like configuration has no stand-ins:

```csharp
using MasonLab.StandIns;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Production" });
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Smtp:Host"] = "smtp.example.com" });
builder.Services.AddStandInStrictMode(); // registers IStandIns even when no stand-in is added

if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.AddStandIn("email.log-only", "No SMTP host is configured.");
}

using var host = builder.Build();
var standIns = host.Services.GetRequiredService<IStandIns>();

if (standIns.All.Count != 0)
{
    throw new InvalidOperationException("Expected no stand-ins: " + string.Join(", ", standIns.All.Select(s => s.Key)));
}
```

## Start-up log

The package logs through a hosted service. Hosted services start after options validation, so it only runs once the
[start-up check](startup-check.md) has passed.

```mermaid
sequenceDiagram
    autonumber
    participant Host as Generic host
    participant Rep as Start-up log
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

`AddHealthChecks().AddStandIns(name = "stand-ins", failureStatus = Degraded, tags)` adds the stand-ins health check.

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

`IStandIns` is a singleton. The stand-in list is resolved once, on first use, and cached.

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
- Next: [API reference](../reference.md)
