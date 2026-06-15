# Tasks: Service Debug Output Mode

**Mission**: `service-debug-output-mode-01KV5C88`
**Branch**: `master` → merges into `master`
**Generated**: 2026-06-15

---

## Subtask Index

| ID   | Description                                                                 | WP   | Parallel |
|------|-----------------------------------------------------------------------------|------|----------|
| T001 | Add `Action<string>? onDebug` to `IMediaFileEnumerator.EnumerateFiles`      | WP01 | —        | [D] |
| T002 | Thread `onDebug` through `MediaFileEnumerator.EnumerateFiles`; emit `DEBUG FILE` per raw path | WP01 | — | [D] |
| T003 | Thread `onDebug` through `ResolveRoots`; emit root probe and discovery fallback events | WP01 | — | [D] |
| T004 | Thread `onDebug` through `DiscoverDcim`; emit `DEBUG WALK` per directory    | WP01 | —        | [D] |
| T005 | Add `--debug` option to `Program.cs`; wire through `SetHandler`             | WP01 | [P] T001 | [D] |
| T006 | Add `bool debug` to `ImportCommand.ExecuteAsync`; force verbose; wire `debugCallback` | WP01 | — | [D] |

---

## Work Packages

### WP01 — Debug Flag and Service Callbacks (~380 lines)

**Goal**: Implement the `--debug` flag end-to-end: update the enumerator interface and service to accept and fire a diagnostic callback at four sites (root probe, discovery fallback, directory walk, raw filepath), wire the `--debug` option through `Program.cs`, and have `ImportCommand` construct and pass the callback while forcing verbose mode.

**Priority**: P1 (entire feature)
**Dependencies**: none
**Estimated prompt size**: ~380 lines

**Included subtasks**:
- [x] T001 Add `Action<string>? onDebug` to `IMediaFileEnumerator.EnumerateFiles` (WP01)
- [x] T002 Thread `onDebug` through `MediaFileEnumerator.EnumerateFiles`; emit `DEBUG FILE` per raw path before extension filter (WP01)
- [x] T003 Thread `onDebug` through `ResolveRoots`; emit root probe result and discovery fallback announcement (WP01)
- [x] T004 Thread `onDebug` through `DiscoverDcim`; emit `DEBUG WALK` per directory visited (WP01)
- [x] T005 Add `--debug` option to `Program.cs`; bind in `SetHandler`; pass to `ExecuteAsync` (WP01)
- [x] T006 Add `bool debug` to `ImportCommand.ExecuteAsync`; force `verbose = true` when debug; construct `debugCallback`; pass to enumerator (WP01)

**Implementation sketch**:
1. Update `IMediaFileEnumerator.cs` interface (T001)
2. Update `MediaFileEnumerator.cs` — `EnumerateFiles`, `ResolveRoots`, `DiscoverDcim` (T002–T004)
3. Update `Program.cs` (T005) — can be done in parallel with T002–T004
4. Update `ImportCommand.cs` (T006) — depends on T001–T005
5. `dotnet build` to verify

**Parallel opportunities**: T002–T004 and T005 can be drafted simultaneously; T006 must follow all others.

**Risks**:
- `Markup.Escape` required on all path strings passed to `AnsiConsole.MarkupLine` in `ImportCommand` (same requirement as verbose; the callback strings themselves are raw text — Spectre formatting is applied at render time in the command layer, not in the service)
- `DiscoverDcim` signature change is private; no external callers to update

**Prompt file**: [tasks/WP01-debug-flag-and-service-callbacks.md](tasks/WP01-debug-flag-and-service-callbacks.md)
