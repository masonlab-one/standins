# Changelog

All notable changes to this project are recorded here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html). From 1.0.0 on, a breaking change to the public API (tracked
in `PublicAPI.*.txt`) needs a new major version.

## [Unreleased]

## [0.1.0] - 2026-12-14

### Added
- `AddStandIn` on `IServiceCollection` and `IHostApplicationBuilder`: never allowed, allowed in code, or allowed by a
  configuration key read at start.
- Start-up check: in a strict environment every stand-in not allowed fails start, all listed in one
  `OptionsValidationException`.
- Permissive environments are yours to name: `StandIns:PermissiveEnvironments` (exact names or `Prefix*`), an
  `IsPermissive` predicate in code, or `StandIns:Required` to force strict mode either way. Default: .NET's
  `Development`.
- A start-up log line per stand-in, `IStandIns` for runtime inspection, and the `AddStandIns()` health check.
- Targets net8.0, net10.0 and net11.0; trim- and AOT-safe.
- Public API tracking (PublicApiAnalyzers), XML docs on every public member, Source Link, symbol packages (`.snupkg`),
  deterministic CI builds, package README and icon.

[Unreleased]: https://github.com/masonlab-one/standins/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/masonlab-one/standins/releases/tag/v0.1.0
