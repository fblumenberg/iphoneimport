# Tasks: Import Date Range Filter

**Mission**: `import-date-range-filter-01KV5K5P`
**Branch**: `master` → merges into `master`
**Generated**: 2026-06-15

---

## Subtask Index

| ID   | Description                                                                                   | WP   | Parallel |
|------|-----------------------------------------------------------------------------------------------|------|----------|
| T001 | Create `DateRangeFilter.cs` record in `Models/` with `From`, `To`, `Includes()` method       | WP01 | —        | [D] |
| T002 | Update `IMediaFileEnumerator` interface: add `DateRangeFilter? filter = null` parameter       | WP01 | —        | [D] |
| T003 | Extract `ProcessFilePaths` private method in `MediaFileEnumerator.cs`                        | WP01 | —        | [D] |
| T004 | Add `GetYearMonthPrefix` helper; implement directory-level filter path in `EnumerateFiles`    | WP01 | —        | [D] |
| T005 | `dotnet build` — 0 errors, 0 warnings (WP01 verification)                                    | WP01 | —        | [D] |
| T006 | Update `ImportCommand.ExecuteAsync` to accept `DateRangeFilter? filter = null`; pass to both enumerator call sites | WP02 | [D] |
| T007 | Add `--from` and `--to` options to `Program.cs` with `IsValidYearMonth` static helper        | WP02 | [D] |
| T008 | Add validation logic in SetHandler lambda: bad format → error exit; inverted range → error exit | WP02 | —   | [D] |
| T009 | Construct `DateRangeFilter` from validated options; update SetHandler to 7-param form; pass filter to `ExecuteAsync` | WP02 | — | [D] |
| T010 | `dotnet build` — 0 errors, 0 warnings; `--help` shows `--from` and `--to` (WP02 verification) | WP02 | — | [D] |

---

## Work Packages

### WP01 — Service Layer: DateRangeFilter Model and Enumerator

**Goal**: Create the `DateRangeFilter` record, update the `IMediaFileEnumerator` interface, and implement directory-level filtering in `MediaFileEnumerator`. After this WP the service layer is complete and builds cleanly; the CLI wiring in WP02 can then reference `DateRangeFilter` without issues.

**Priority**: P1 (blocking for WP02)
**Dependencies**: none
**Estimated prompt size**: ~300 lines

**Included subtasks**:
- [x] T001 Create `DateRangeFilter.cs` in `src/IPhoneImporter/Models/` (WP01)
- [x] T002 Update `IMediaFileEnumerator.cs`: add `DateRangeFilter? filter = null` to signature (WP01)
- [x] T003 Extract `ProcessFilePaths` private method in `MediaFileEnumerator.cs` (WP01)
- [x] T004 Add `GetYearMonthPrefix`; implement the `filter != null` directory-level path in `EnumerateFiles` (WP01)
- [x] T005 Run `dotnet build` — confirm 0 errors, 0 warnings (WP01)

**Implementation sketch**:
1. Create `Models/DateRangeFilter.cs`
2. Update `IMediaFileEnumerator` (one-line interface change)
3. In `MediaFileEnumerator`: extract file loop into `ProcessFilePaths`; add `GetYearMonthPrefix`; add `filter != null` branch in `EnumerateFiles`
4. Verify build

**Parallel opportunities**: None — all subtasks touch the same file or depend on the model.

**Dependencies**: None

**Risks**:
- `IMediaFileEnumerator` is an interface; the optional parameter `= null` only applies at the call site when the call site knows the concrete type. Both call sites in `ImportCommand` pass the adapter directly — `filter` will be passed explicitly in WP02, so the default only matters for any other callers. There are no other callers in this codebase, so this is safe.
- `ProcessFilePaths` must be a private `IEnumerable<MediaFile>` method (not void) — it uses `yield return`. The outer `EnumerateFiles` uses `foreach … yield return` to chain them. This is standard C# and compiles correctly.
- `EnumerateDirectories` on the device may throw — wrap in `try { } catch { subdirs = []; }` as in the existing `DiscoverMediaRoots`.

**Prompt file**: [tasks/WP01-service-layer-date-range-filter.md](tasks/WP01-service-layer-date-range-filter.md)

---

### WP02 — CLI Layer: Options, Validation, and Wiring

**Goal**: Add `--from` and `--to` CLI options to `Program.cs`, validate their values before any import starts, and thread the resulting `DateRangeFilter` through `ImportCommand.ExecuteAsync` to the enumerator.

**Priority**: P1
**Dependencies**: WP01 (needs `DateRangeFilter` type and updated interface)
**Estimated prompt size**: ~300 lines

**Included subtasks**:
- [x] T006 Update `ImportCommand.ExecuteAsync`: add `DateRangeFilter? filter = null`; pass to both enumerator call sites (WP02)
- [x] T007 Add `--from` and `--to` `Option<string?>` definitions to `Program.cs`; add `IsValidYearMonth` static helper (WP02)
- [x] T008 Add validation block in SetHandler: bad format exits with error; inverted range exits with error (WP02)
- [x] T009 Construct `DateRangeFilter(from, to)` when at least one option is non-null; update `SetHandler` to 7-param form; pass `filter` to `ExecuteAsync` (WP02)
- [x] T010 Run `dotnet build` — 0 errors, 0 warnings; run `--help` and verify `--from`/`--to` appear (WP02)

**Implementation sketch**:
1. Update `ImportCommand.ExecuteAsync` signature and its two internal `EnumerateFiles` calls
2. Add option variables in `Program.cs`; add `IsValidYearMonth`
3. Add validation block in handler
4. Construct filter and update SetHandler arity
5. Build and check `--help`

**Parallel opportunities**: T006 (ImportCommand) and T007 (Program.cs option definitions) touch different files and can be done together before T008/T009.

**Dependencies**: WP01 — `DateRangeFilter` must exist before `ImportCommand` can reference it.

**Risks**:
- `SetHandler` currently takes 5 parameters (output, dryRun, reset, verbose, debug). Adding `fromOption` and `toOption` makes it 7. The lambda signature, the `SetHandler(…)` call, and the trailing option list must all be updated in lock-step or the build breaks with a cryptic type-inference error.
- `System.CommandLine` 2.0.0-beta4 supports `Option<string?>` with `getDefaultValue: () => null`. Confirm the overload compiles — if it doesn't, use `new Option<string?>(name, description)` without `getDefaultValue` (the default for reference types is null already).
- The `--reset` path in the handler exits early (before reaching the import logic). Validation of `--from`/`--to` should run before the `reset` early-exit block so bad arguments are always rejected.

**Prompt file**: [tasks/WP02-cli-layer-options-and-wiring.md](tasks/WP02-cli-layer-options-and-wiring.md)
