# Tasks: Verbose Import Output Mode

**Mission**: `verbose-import-output-mode-01KV57WS`
**Branch**: `master` → merges into `master`
**Generated**: 2026-06-15

---

## Subtask Index

| ID   | Description                                             | WP   | Parallel |
|------|---------------------------------------------------------|------|----------|
| T001 | Declare `--verbose`/`-v` option in `Program.cs`         | WP01 | —        | [D] |
| T002 | Add `bool verbose` parameter to `ImportCommand.ExecuteAsync` | WP01 | —    | [D] |
| T003 | Verbose scan phase: iterate + print per-file device path | WP01 | —       | [D] |
| T004 | Verbose import phase: bypass progress bar, print source → dest | WP01 | — | [D] |

---

## Work Packages

### WP01 — Verbose Flag and Output (~280 lines)

**Goal**: Implement the `--verbose`/`-v` flag end-to-end: wire the option through `Program.cs` into `ImportCommand`, replace the scan's silent `.ToList()` with a printing loop when verbose, and replace the progress bar with per-file lines when verbose.

**Priority**: P1 (this is the entire feature)
**Dependencies**: none
**Estimated prompt size**: ~280 lines

**Included subtasks**:
- [x] T001 Declare `--verbose`/`-v` option in `Program.cs` (WP01)
- [x] T002 Add `bool verbose` parameter to `ImportCommand.ExecuteAsync` (WP01)
- [x] T003 Verbose scan phase: iterate enumerator with `foreach`, print `SCAN  {devicePath}` when verbose (WP01)
- [x] T004 Verbose import phase: when verbose, bypass `AnsiConsole.Progress()` and print `{devicePath} → {destPath}` via `onProgress`; use `Markup.Escape` on paths (WP01)

**Implementation sketch**:
1. `Program.cs`: define `verboseOption`, add to `rootCommand`, bind in `SetHandler`, pass to `ExecuteAsync`
2. `ImportCommand.cs`: add `verbose` parameter, branch scan enumeration, branch import output
3. Build and verify with `dotnet build`

**Parallel opportunities**: none — subtasks are sequential within a single file pair

**Risks**:
- Spectre.Console markup exceptions if paths contain `[` or `]` — mitigated by `Markup.Escape`
- Dry-run + verbose: `FileImporter` already calls `onProgress` in the dry-run path, so verbose lines appear correctly with a `DRY RUN` prefix

**Prompt file**: [tasks/WP01-verbose-flag-and-output.md](tasks/WP01-verbose-flag-and-output.md)
