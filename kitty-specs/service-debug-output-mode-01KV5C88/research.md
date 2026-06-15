# Research: Service Debug Output Mode

**Phase 0 — completed 2026-06-15**

No external research required. All decisions resolved from codebase inspection.

---

## Decision: Callback pattern for service diagnostics

**Decision**: Add `Action<string>? onDebug = null` to `IMediaFileEnumerator.EnumerateFiles`. The service fires the callback; the command layer owns rendering.

**Rationale**: The existing `FileImporter.Import` already uses `Action<MediaFile, int, int>? onProgress = null` for the same purpose. Matching that pattern keeps the codebase consistent and satisfies C-004 (service stays output-agnostic). The `null` default makes the change non-breaking.

**Alternatives considered**:
- Inject `IDebugLogger` into `MediaFileEnumerator` constructor — rejected; adds an interface and DI plumbing for a single string callback. Overhead not justified.
- Pass `bool debug` into the service and call console directly — rejected; violates C-004 and couples the service to Spectre.Console.

---

## Decision: `--debug` implies `--verbose` via a single assignment

**Decision**: In `ImportCommand.ExecuteAsync`, a single `if (debug) verbose = true;` before the scan branch reuses all existing verbose logic without modification.

**Rationale**: The verbose scan and import branches already exist and work correctly. No duplication needed.

**Alternatives considered**:
- Separate code paths for debug-only mode — rejected; unnecessary duplication of verbose output logic.

---

## Decision: Three callback sites in `MediaFileEnumerator`

**Decision**: Fire `onDebug` at (1) each known-root probe result, (2) dynamic discovery fallback start, (3) each directory walked, (4) each raw filepath before extension filter.

**Rationale**: These are exactly the four points where enumeration can silently fail or skip files. Root probe shows which path was selected; discovery walk shows the fallback tree; raw filepath output exposes files that exist but are excluded by the extension filter.

**Alternatives considered**:
- Only fire at the raw-filepath level — rejected; doesn't show root resolution or discovery walk, which are the most common failure points.

---

## Decision: `onDebug` threaded as a parameter through private helpers

**Decision**: `ResolveRoots` and `DiscoverDcim` each receive `Action<string>? onDebug` as an additional parameter.

**Rationale**: The simplest approach given the current structure. No state changes to the class are needed; `MediaFileEnumerator` remains stateless.

**Alternatives considered**:
- Store callback as an instance field — rejected; `MediaFileEnumerator` is currently stateless (`sealed class` with no fields). Adding state for a per-call callback would be a design regression.
