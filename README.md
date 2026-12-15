<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/standins/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.StandIns

[![CI](https://github.com/masonlab-one/standins/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/standins/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.StandIns?label=NuGet)](https://www.nuget.org/packages/MasonLab.StandIns)
[![NuGet downloads](https://img.shields.io/nuget/dt/MasonLab.StandIns?label=downloads)](https://www.nuget.org/packages/MasonLab.StandIns)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/standins#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/standins/)

Stop a .NET app from going to production with its development fallbacks still in place.

Most apps fall back to a stand-in when a provider is not configured: email that is only logged, a captcha that always
passes, payments that go to a sandbox. That is right on a laptop and silently wrong in production. Nobody notices until a
user asks why the password reset never arrived.

`MasonLab.StandIns` makes the code that picks a fallback say so. Outside your development environments, the host then
refuses to start and
lists every stand-in at once, with what to configure. Stand-ins you allow on purpose are logged at start and reported as a
degraded health check, so they stay visible.

```text
fail: Microsoft.Extensions.Hosting.Internal.Host[11]
      Hosting failed to start
      Microsoft.Extensions.Options.OptionsValidationException: email.log-only: No SMTP host is configured, so email is
      only logged and never sent. Set Smtp:Host. To run with it anyway, set Email:AllowStandIn=true.; Real providers are
      required in the 'Production' environment (see the StandIns section).
```

## Install

```bash
dotnet add package MasonLab.StandIns
```

Targets .NET 10 and 11 (works on any later version). Trim- and AOT-safe. Depends only on the `Microsoft.Extensions.*` abstractions.

## Use

Call `AddStandIn` on the branch that picks the fallback:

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

builder.Services.AddHealthChecks().AddStandIns();   // optional
```

That is all. The check runs when the host starts, after every registration, so one failed start shows everything to fix.

### Allowing a stand-in

Sometimes running without a provider is intended, such as a staging server with no email. Two ways:

- `optOutKey: "Email:AllowStandIn"` reads that boolean setting at start, from any configuration source
  (`Email__AllowStandIn=true` as an environment variable, for example).
- `allowed: true` decides it in code. Pass `optOutKey` as well (`AddStandIn(key, description, allowed, optOutKey)`)
  when your app reads its own opt-out but the failure and `IStandIns` should still name the setting.

Leave out both when the stand-in must not run in strict environments but is fine in permissive ones.

### Forbidding a stand-in

Some stand-ins must never run, whatever anyone configures: a payment sandbox in production, a store that accepts test
purchases. Register those with `ForbidStandIn`, on the branch where they are forbidden:

```csharp
if (polar.Sandbox && builder.Environment.IsProduction())
{
    builder.ForbidStandIn(
        "payments.sandbox",
        "Checkouts go to the payment sandbox and take no real payment. Turn the sandbox off.");
}
```

A forbidden stand-in fails start-up in every environment. `StandIns:Required=false`, `PermissiveEnvironments` and
opt-outs cannot lift it, so only removing the condition in code (or the configuration that triggers it) does.

### Where it is strict

Strict in every environment except the ones you mark as permissive. Name them for your own conventions, such as
`Local`, `Debug` or one per developer:

```json
{
  "StandIns": {
    "PermissiveEnvironments": [ "Local", "Debug", "Dev-*" ]
  }
}
```

Names ignore case, and a trailing `*` matches a prefix. With no list, the default is .NET's own `Development`, the name
`dotnet run` and the ASP.NET Core templates use.

> [!IMPORTANT]
> A list **replaces** that default; it does not add to it. `[ "Local" ]` makes `Development` strict. Add
> `"Development"` to the list to keep it permissive.

For a rule a list cannot express, decide it in code; this replaces the list:

```csharp
builder.Services.AddStandInStrictMode(options =>
    options.IsPermissive = env => env.EnvironmentName.EndsWith(".local", StringComparison.OrdinalIgnoreCase));
```

`StandIns:Required` (or `options.Required`) forces strict mode on (`true`) or off (`false`) everywhere and wins over
both. Code configuration wins over the `StandIns` section.

Turning strict mode off where it would apply, with `Required=false` or by listing `Production` as permissive, is
treated as **lifting** the check: the app starts, but each stand-in is still logged as a warning and the health check
still reports `Degraded`. Forbidden stand-ins stay blocked.

### Seeing what is in effect

- **Log:** one line per stand-in at start: a warning in strict environments and where the check was lifted,
  information in permissive ones.
- **Health check:** `AddHealthChecks().AddStandIns()` reports `Degraded` (or the `failureStatus` you pass) while any
  stand-in serves a strict environment or one where the check was lifted, with each one in the check's data.
- **`IStandIns`:** inject it for an admin banner or a status page. It lists every stand-in, whether strict mode is on or
  lifted, and which ones block start-up.

## Why not just validate options?

`ValidateOnStart` checks that settings are well formed. A stand-in is a different failure: the settings are valid, and
the app deliberately chose a fallback. This package records that choice where it is made, and judges it per environment.

## Contributing

Issues and pull requests are welcome. Run `dotnet test` before opening a pull request; the build treats warnings as
errors.

## Licence

Dual-licensed under [MIT](https://github.com/masonlab-one/standins/blob/main/LICENSE-MIT) or [Apache-2.0](https://github.com/masonlab-one/standins/blob/main/LICENSE-APACHE), at your option.
