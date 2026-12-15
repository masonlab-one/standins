# Getting started

_Step 1 of 7 in the [reading order](README.md#reading-order)._

Start here. This page walks through one app from install to a production start-up that refuses a missing provider,
and links each step to the page that explains it in depth. Read it top to bottom once; then use the flow pages as
reference.

## Requirements

- .NET 10 or .NET 11.
- An app on the generic host: ASP.NET Core, a worker service, or a console app using
  `Host.CreateApplicationBuilder`.

## The journey

```mermaid
flowchart LR
    S1["1. Install"] --> S2["2. Register a stand-in"]
    S2 --> S3["3. Run in Development"]
    S3 --> S4["4. Start in Production"]
    S4 --> S5["5. Allow or forbid on purpose"]
    S5 --> S6["6. Keep it visible"]
```

## 1. Install

```bash
dotnet add package MasonLab.StandIns
```

## 2. Register a stand-in where you pick the fallback

```csharp
var builder = WebApplication.CreateBuilder(args);

if (string.IsNullOrEmpty(builder.Configuration["Smtp:Host"]))
{
    builder.Services.AddSingleton<IEmailSender, LogOnlyEmailSender>();
    builder.AddStandIn(
        "email.log-only",
        "No SMTP host is configured, so email is only logged and never sent. Set Smtp:Host.",
        optOutKey: "Email:AllowStandIn");
}
else
{
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
```

Nothing is checked yet; the call only records the choice. Details: [Register a stand-in](flows/register-stand-in.md).

## 3. Run in Development

`dotnet run` uses the `Development` environment, which is permissive by default. The app starts and logs:

```text
info: MasonLab.StandIns.StandInReporter[1]
      Stand-in in effect (email.log-only): No SMTP host is configured, ...
```

Why Development is permissive, and how to name your own permissive environments:
[Decide strict mode](flows/decide-strict-mode.md).

## 4. Start in Production

Run with `ASPNETCORE_ENVIRONMENT=Production` and no `Smtp:Host`. The host refuses to start and lists every stand-in
to fix in one message. Details: [Start-up check](flows/startup-check.md).

## 5. Allow or forbid on purpose

- A staging server with no email on purpose: set `Email__AllowStandIn=true`. It starts and logs a warning.
- Something that must never run in production, such as a payment sandbox: use `ForbidStandIn`; no setting can allow
  it.

Both are covered in [Register a stand-in](flows/register-stand-in.md) and [Start-up check](flows/startup-check.md).

## 6. Keep it visible

```csharp
builder.Services.AddHealthChecks().AddStandIns();
```

The health check reports `Degraded` while an allowed stand-in serves a strict environment, and `IStandIns` feeds an
admin banner. Details: [Report stand-ins](flows/report-stand-ins.md).

## Where to go next

- Every public type in one place: [API reference](reference.md).

---

<!-- nav -->
- [Documentation home](README.md)
- Next: [Register a stand-in](flows/register-stand-in.md)
