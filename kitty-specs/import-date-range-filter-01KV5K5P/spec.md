# Specification: Import Date Range Filter

**Mission**: `import-date-range-filter-01KV5K5P`
**Created**: 2026-06-15
**Status**: Draft

---

## Overview

Users who perform incremental imports (e.g., importing monthly) need a way to tell the importer to skip media directories that were already handled in a previous run. Because iPhone media is organised into subdirectories named `yyyyMM_x` (e.g., `202606_a`), a simple month-based filter is sufficient.

Two new CLI options — `--from yyyyMM` (lower bound, inclusive) and `--to yyyyMM` (upper bound, inclusive) — allow the user to restrict the scan to a specific date window. Both are optional and independent; either or both can be supplied.

---

## Actors

| Actor | Description |
|-------|-------------|
| User | Person running the CLI importer on a Windows machine with a connected iPhone or Android device |

---

## User Scenarios

### Scenario 1 — Skip already-imported months (primary use case)

The user last imported on 31 May 2026. They want to re-run the importer and pick up only June 2026 onwards without re-scanning or re-importing thousands of existing files.

```
importer.exe --output D:\Photos --from 202606
```

Only directories whose name starts with `202606` or later are scanned. Directories such as `202505_a` or `202604_b` are silently skipped.

### Scenario 2 — Import a specific month only

The user wants to retrieve only photos from April 2026 (e.g., holiday photos).

```
importer.exe --output D:\Photos --from 202604 --to 202604
```

Only directories starting with `202604` are scanned.

### Scenario 3 — Import a bounded range

The user wants everything from February through May 2026.

```
importer.exe --output D:\Photos --from 202602 --to 202605
```

### Scenario 4 — No filter (existing behaviour)

Neither `--from` nor `--to` is supplied. All discovered directories are scanned, unchanged from current behaviour.

### Scenario 5 — Invalid input

The user misformats the argument.

```
importer.exe --output D:\Photos --from 2026-06
```

The program exits immediately with a clear error message explaining the required `yyyyMM` format. No import is attempted.

### Scenario 6 — From later than To (invalid range)

```
importer.exe --output D:\Photos --from 202606 --to 202601
```

The program exits with a clear error message: `--from` must not be later than `--to`.

### Scenario 7 — Directories that do not follow yyyyMM naming

On Android, directories under `DCIM` typically use names like `Camera`. These do not match the `yyyyMM` prefix pattern. Such directories are always included regardless of `--from`/`--to` values, since their date cannot be determined from the name.

---

## Functional Requirements

| ID | Requirement | Priority | Status |
|----|-------------|----------|--------|
| FR-001 | The importer accepts a `--from yyyyMM` option that sets an inclusive lower bound on which subdirectories are scanned | P1 | Proposed |
| FR-002 | The importer accepts a `--to yyyyMM` option that sets an inclusive upper bound on which subdirectories are scanned | P1 | Proposed |
| FR-003 | `--from` and `--to` may be used independently or together | P1 | Proposed |
| FR-004 | When neither option is provided, all discovered directories are scanned (no change to existing behaviour) | P1 | Proposed |
| FR-005 | The date filter is applied to the directory name prefix: a directory is in-range if its name starts with a `yyyyMM` token that falls within `[from, to]` using lexicographic/numeric comparison | P1 | Proposed |
| FR-006 | Directories whose names do not start with a 6-digit `yyyyMM` prefix are always included (not filtered out) | P2 | Proposed |
| FR-007 | When `--debug` is active, a `DEBUG SKIP` line is emitted for each directory that is excluded by the date filter | P2 | Proposed |
| FR-008 | Both `--from` and `--to` values are validated to be exactly 6 digits in the form `yyyyMM`; invalid input produces a clear error message and exits before any import | P1 | Proposed |
| FR-009 | If `--from` is later than `--to`, the program exits with a clear error message before any import | P1 | Proposed |

---

## Non-Functional Requirements

| ID | Requirement | Threshold | Status |
|----|-------------|-----------|--------|
| NFR-001 | The filter adds negligible overhead — directory name comparisons are string prefix checks and must not noticeably increase scan time for ≤ 500 directories | < 5 ms total overhead | Proposed |
| NFR-002 | Error messages for invalid `--from`/`--to` input are human-readable and include the expected format | Users understand the error without consulting documentation | Proposed |

---

## Constraints

| ID | Constraint | Status |
|----|-----------|--------|
| C-001 | The filter operates on directory names only — it does not inspect file metadata, EXIF data, or file timestamps | Proposed |
| C-002 | Both `--from` and `--to` are optional with no default values; omitting them must not change existing scan behaviour | Proposed |
| C-003 | The filter is applied at the directory level (before file enumeration), not at the file level | Proposed |
| C-004 | No short-form aliases (e.g., `-f`, `-t`) are required for the new options | Proposed |

---

## Success Criteria

1. A user who specifies `--from 202606` observes no scan lines for directories with a month prefix earlier than `202606`.
2. A user who specifies `--from 202604 --to 202604` observes scan lines only for files in directories with the `202604` prefix.
3. A user who provides a malformed value (e.g., `--from 2026-06`) receives a clear error and exits immediately — no files are imported.
4. A user who provides `--from 202606 --to 202601` (inverted range) receives a clear error and exits immediately.
5. A user who provides no `--from`/`--to` options sees identical behaviour to the current version.
6. When `--debug` is active and a directory is skipped due to the filter, a `DEBUG SKIP` line appears in the output for that directory.

---

## Key Entities

| Entity | Description |
|--------|-------------|
| `yyyyMM` value | A 6-digit string representing year and month (e.g., `202606`). Used as a lexicographic bound for directory name prefix comparison. |
| Date-named directory | A subdirectory whose name starts with a 6-digit `yyyyMM` prefix followed by `_` and an optional letter (iPhone format, e.g., `202606_a`). |
| Non-date directory | A subdirectory whose name does not start with a 6-digit prefix (e.g., Android `Camera` folder). Always included when a filter is active. |

---

## Assumptions

1. Month comparison is done lexicographically on the 6-digit `yyyyMM` prefix — this is equivalent to numeric order and requires no date parsing library.
2. The `--from` and `--to` bounds are inclusive on both ends.
3. The filter is applied per-directory during the root discovery phase, not as a post-enumeration file-level filter.
4. Android devices connected alongside an iPhone are uncommon in the target use case; FR-006 (pass-through for non-date directories) handles cross-device correctness without requiring device-type detection.

---

## Out of Scope

- Filtering by exact date (day-level granularity) — month precision is sufficient for the stated use case.
- Persisting the last-import date automatically for use as a `--from` default — this would require a separate state-management feature.
- Filtering by file timestamps or EXIF metadata.
