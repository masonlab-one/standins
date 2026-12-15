# Register a stand-in

_Step 2 of 7 in the [reading order](../README.md#reading-order)._

What happens when composition code calls `AddStandIn` or `ForbidStandIn`, and how several registrations with the same
key become one stand-in.

## Example

A complete `Program.cs` that registers every kind of stand-in. Each call sits in the branch that picks the fallback,
so the record only exists when the fallback is really in use.

```csharp
using MasonLab.StandIns;

var builder = WebApplication.CreateBuilder(args);

// 1. Not allowed: refused in every strict environment (Staging, Production, ...).
if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.Services.AddSingleton<IEmailSender, LogOnlyEmailSender>();
    builder.AddStandIn(
        "email.log-only",
        "No SMTP host is configured, so email is only logged. Set Smtp:Host.",
        optOutKey: "Email:AllowStandIn"); // 2. Allowed where Email:AllowStandIn=true
}
else
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}

// 3. Allowed in code: a known, accepted gap. Still logged and shown by the health check.
if (string.IsNullOrEmpty(builder.Configuration["Sms:ApiKey"]))
{
    builder.AddStandIn("sms.disabled", "SMS reminders are off until a provider is chosen.", allowed: true);
}

// 4. Forbidden: no setting can allow it; any strict environment refuses to start.
if (builder.Configuration["Payments:Mode"] == "Sandbox")
{
    builder.ForbidStandIn("payments.sandbox", "Payments go to the provider's sandbox. Set Payments:Mode=Live.");
}

var app = builder.Build();
app.MapGet("/", () => "Hello");
app.Run();

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}

public sealed class LogOnlyEmailSender(ILogger<LogOnlyEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body)
    {
        logger.LogInformation("Email to {To} not sent: {Subject}", to, subject);
        return Task.CompletedTask;
    }
}

public sealed class SmtpEmailSender : IEmailSender
{
    public Task SendAsync(string to, string subject, string body) => Task.CompletedTask; // your SMTP client here
}
```

Outside ASP.NET Core the same calls exist on `IServiceCollection`, for example
`services.AddStandIn("cache.memory", "No Redis connection string; using in-memory cache.")`.

## When it runs

During composition, before `Build()`. Nothing is checked here; the decision happens later, in the
[start-up check](startup-check.md).

## Flow

```mermaid
sequenceDiagram
    autonumber
    participant App as Composition code
    participant Ext as StandIn extensions
    participant SC as Service collection

    App->>Ext: AddStandIn(key, description, [allowed], [optOutKey])
    Ext->>Ext: Validate arguments (not null or blank)
    Ext->>Ext: AddStandInStrictMode()
    Note right of Ext: First call only: options setup, guard,<br/>registry and reporter are added
    Ext->>SC: record the registration
    Ext-->>App: same builder (chainable)
```

1. The overload you call decides the registration:

   | Call | Allowed | Opt-out key | Forbidden |
   | --- | --- | --- | --- |
   | `AddStandIn(key, description)` | no | none | no |
   | `AddStandIn(key, description, allowed)` | as passed | none | no |
   | `AddStandIn(key, description, optOutKey)` | no (until the setting is `true`) | as passed | no |
   | `AddStandIn(key, description, allowed, optOutKey)` | as passed | as passed | no |
   | `ForbidStandIn(key, description)` | never | none | yes |

2. Each call records one registration in the service collection. Registrations are only read once the host has a
   service provider.
3. The `IHostApplicationBuilder` overloads forward to the `IServiceCollection` ones and return the builder.

## Resolving registrations into stand-ins

When the start-up check, `IStandIns` or the health check needs the list, the registrations are turned into
`StandIn` values:

```mermaid
flowchart TD
    R["All registrations"] --> E{"For each registration"}
    E --> F{"Forbidden?"}
    F -->|yes| NA["Allowed = false"]
    F -->|no| AL{"allowed: true, or optOutKey<br/>reads 'true' from configuration?"}
    AL -->|yes| A1["Allowed = true"]
    AL -->|no| A0["Allowed = false"]
    NA --> G["Group by key (ordinal)"]
    A1 --> G
    A0 --> G
    G --> M["Merge each group"]
```

A key registered more than once stays one stand-in:

- **Allowed** only when every registration allows it.
- **Forbidden** when any registration forbids it.
- **Description** joins every distinct description with a space.
- **Opt-out key** is the first one that was given.

The opt-out setting is read with `bool.TryParse`, so only `true` (any case) allows it. Any configuration source works,
such as `Email__AllowStandIn=true` in the environment.

## Failure modes

- A null or blank key, description or opt-out key throws `ArgumentException` at the call site.
- Registering the same key with different meanings is not an error; the merge rules above decide.

---

<!-- nav -->
- Previous: [Getting started](../getting-started.md)
- [Documentation home](../README.md)
- Next: [Decide strict mode](decide-strict-mode.md)
