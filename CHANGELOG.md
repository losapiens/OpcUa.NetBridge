# Changelog

All notable changes to **OpcUa.NetBridge** will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com),
and this project adheres to [Semantic Versioning](https://semver.org).

---

## [Unreleased]

## [2.0.0-alpha.2] - 2026-12-16

### Changed
- **Target framework upgraded to `.NET 10.0` (`net10.0`):** Aligned with the `.NET 10` LTS lifecycle and `OPCFoundation.NetStandard.Opc.Ua.*` `v2.0.4` (for `.NET 8.0` compatibility, continue using the `1.x` release line).
- **Upgraded `OPCFoundation.NetStandard.Opc.Ua.*` dependencies to `v2.0.4`**, resolving transitive package vulnerabilities and adopting the latest SDK improvements.

### Fixed
- **`TagsAsync` relative address formatting:** Preserves relative node addresses (omitting the `ns=<index>;s=` / `ns=<index>;i=` prefix) when `TagsAsync` is called without an explicit `ns=` prefix and the discovered nodes belong to the configured default namespace, while still returning full canonical `NodeId` strings when `ns=` is specified.

## [2.0.0-alpha.1] - 2026-12-02

### Added
- **Batch strongly-typed read & write overloads:** Added `ReadAsync<T>(IEnumerable<string> addresses, ...)` and `WriteAsync<T>(IEnumerable<(string Address, T Value)> items, ...)` (along with generic `WriteAsync<T>(string address, T value, ...)`), enabling single-call batch operations with native .NET types and arrays.
- **Native .NET array unwrapping:** Automatically unwraps OPC Foundation 2.0 `ArrayOf<T>` values into standard .NET arrays (`T[]`) across both `Tag.Value` and generic `ReadAsync<T>` calls.
- **Customizable PKI certificate store path (`pkiBasePath`):** Added an optional `string? pkiBasePath = null` parameter to `UaClient`, allowing containerized (Docker/Linux) and Windows service deployments to specify a persistent root directory for client certificate stores.
- **Optional `ILoggerFactory` diagnostics:** Added an optional `ILoggerFactory? loggerFactory = null` parameter to `UaClient` (and updated `SilentTelemetry`), allowing consumers to capture internal OPC UA stack logs via standard `Microsoft.Extensions.Logging` providers (Serilog, NLog, Console, etc.).

### Changed
- **Upgraded underlying `OPCFoundation.NetStandard.Opc.Ua.*` dependencies to `v2.0.2`**, adopting the new zero-allocation architecture (`ArrayOf<T>`, strongly-typed `Variant`, `DateTimeUtc`, `CertificateManager`, and structured `ITelemetryContext`).
- **Zero-friction upgrade for consumers:** Because `OpcUa.NetBridge` completely decouples its public API (`Tag`, `Group`, `Device`, `TagEventArgs`) from `OPCFoundation` SDK types, consumer applications can upgrade from `1.x` to `2.x` without changing a single line of application code—avoiding the breaking changes required when migrating directly against the raw `OPCFoundation 2.0` SDK.
- Enabled C# 14 language features (`<LangVersion>14.0</LangVersion>`) while keeping `.NET 8.0` (`net8.0`) as the target runtime to leverage `ref struct` span enumerators in `async` methods.
- Removed the deprecated umbrella package `OPCFoundation.NetStandard.Opc.Ua` in favor of modular `Client`, `Configuration`, and `Core` `v2.0.2` packages.

---

## [1.0.0] - 2026-11-30

### Added
- First official stable release of **OpcUa.NetBridge** (`net8.0`), consolidating all features and fixes validated across the `1.0.0-beta.*` prereleases (no breaking or functional changes since `1.0.0-beta.4`).

## [1.0.0-beta.4] - 2026-11-27

### Added

- `ReadAsync(IEnumerable<Tag>)` overload to read previously discovered tags directly while preserving their `DisplayName` (`Tag.Name`).

### Fixed

- Improved `Tag.Name` fallback extraction in `NodeAddressHelper` to strip surrounding quotes from segmented NodeIds (such as Siemens S7-1200 / S7-1500 addresses like `ns=3;s="DB"."Tag"`).

---

## [1.0.0-beta.3] - 2026-11-27

### Fixed

- Set explicit `Directory` store type on `ApplicationCertificate` and fixed `ApplicationUri` formatting for encrypted connections (`security: true`).
- Improved PLC certificate validation compatibility (`BadCertificateUseNotAllowed`, `BadCertificateTimeInvalid`, `BadCertificateUntrusted`) when `untrusted: true` is enabled.

---

## [1.0.0-beta.2] - 2026-11-27

### Added

- Fully asynchronous API (`*Async`) with batch (`IEnumerable`) support across `ReadAsync`, `WriteAsync`, `MonitoringAsync`, `DevicesAsync`, `GroupsAsync`, and `TagsAsync`.
- Decoupled `TagEventArgs` subscription notifications carrying `Tag` objects instead of raw `OPCFoundation` SDK `MonitoredItemNotification` types.
- UTC `Timestamp` property (`SourceTimestamp` with fallback to `ServerTimestamp`) and automatic `DisplayName` resolution on `Tag`, `Group`, and `Device`.
- Support for mixed address formats (`string`, numeric, and raw `ns=...` NodeIds) in single and batch operations.
- Self-hosted in-memory OPC UA server integration test suite.

### Changed

- Marked all legacy synchronous methods as `[Obsolete]` in favor of `*Async` equivalents.

---

## [1.0.0-beta.1] - 2026-11-26

### Added

- Initial release of `OpcUa.NetBridge` targeting `.NET 8.0`.
- Upgraded underlying `OPCFoundation.NetStandard.Opc.Ua` dependencies to `v1.5.378+`.
- Automatic, permission-safe certificate store resolution for desktop applications, Windows services (with restricted Windows ACLs), and debug sessions.
- Isolated PKI folders per `ApplicationName`.

[Unreleased]: https://github.com/losapiens/OpcUa.NetBridge/compare/v2.0.0-alpha.1...HEAD
[2.0.0-alpha.1]: https://github.com/losapiens/OpcUa.NetBridge/compare/v1.0.0...v2.0.0-alpha
