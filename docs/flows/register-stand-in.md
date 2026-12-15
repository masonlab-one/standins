# Register a stand-in

_Step 2 of 7 in the [reading order](../README.md#reading-order)._

What happens when composition code calls `AddStandIn` or `ForbidStandIn`, and how several registrations with the same
key become one stand-in.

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
    Ext->>SC: AddSingleton(StandInRegistration)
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

2. Each call adds an immutable `StandInRegistration` singleton. Registrations are only read once the host has a
   service provider.
3. The `IHostApplicationBuilder` overloads forward to the `IServiceCollection` ones and return the builder.

## Resolving registrations into stand-ins

When the guard, the registry or the health check needs the list, `StandInRegistry.Resolve` turns registrations into
`StandIn` values:

```mermaid
flowchart TD
    R["All StandInRegistration singletons"] --> E{"For each registration"}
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
