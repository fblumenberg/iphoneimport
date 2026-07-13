# Tasks: Preserve iPhone Creation Date On Import

**Input**: Design documents from `kitty-specs/preserve-iphone-creation-date-on-import-01KXD34F/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, quickstart.md

## Subtask Index

| ID | Description | WP | Parallel |
|------|--------------|----|----------|
| T001 | Set destination file timestamps from `MediaFile.CreatedAt` in `FileImporter.Import()` | WP01 | | [D] | [D] |
| T002 | Unit test: successful import sets Creation/LastWrite time to device `CreatedAt` | WP01 | | [D] |
| T003 | Unit test: file with no device `CreatedAt` keeps copy-time timestamps, still counted as Copied | WP01 | | [D] |
| T004 | Unit test: skipped (already-imported) and failed-download files are unaffected | WP01 | | [D] |
| T005 | Run full test suite + manual quickstart validation | WP01 | | [D] |

## Work Package Overview

This is a small, single-method bug fix with no natural split — all five subtasks touch the same file (`FileImporter.cs`) and its test file, so a single work package is used rather than splitting for splitting's sake.

### WP01 — Preserve iPhone Creation Date On Import

**Priority**: P1 (this is the entire scope of the mission)
**Independent test**: Run `dotnet test --filter Category=WP03` (existing `FileImporterTests` trait) plus the new timestamp tests; all pass. Manually run `iphoneimport` against a real device per `quickstart.md` and confirm imported file timestamps match the device's reported photo dates.
**Estimated prompt size**: ~300 lines
**Requirements covered**: FR-001, FR-002, FR-003, FR-004, FR-005, NFR-001, C-001, C-002

**Included subtasks**:
- [x] T001 Set destination file timestamps from `MediaFile.CreatedAt` in `FileImporter.Import()` (WP01)
- [x] T002 Unit test: successful import sets Creation/LastWrite time to device `CreatedAt` (WP01)
- [x] T003 Unit test: file with no device `CreatedAt` keeps copy-time timestamps, still counted as Copied (WP01)
- [x] T004 Unit test: skipped (already-imported) and failed-download files are unaffected (WP01)
- [x] T005 Run full test suite + manual quickstart validation (WP01)

**Implementation sketch**:
1. In `FileImporter.Import()`, after `device.DownloadFile(...)` returns successfully and the `using var stream` is disposed (end of its scope, before `_history.RecordImport(...)`), set `dest`'s Creation Time and Last Write Time from `file.CreatedAt` when it has a value.
2. Add/extend unit tests in `tests/IPhoneImporter.Tests/FileImporterTests.cs` covering the happy path, the null-`CreatedAt` fallback, and confirming skip/fail paths are unaffected.
3. Run `dotnet test`, then manually validate against a real iPhone per `quickstart.md`.

**Dependencies**: None (first and only work package).
**Risks**: None significant — isolated, single-method change with existing real-file-based test infrastructure. Main risk is forgetting to check `CreatedAt.HasValue` and throwing/crashing on `null` (mitigated by T003).

**Prompt file**: `tasks/WP01-preserve-iphone-creation-date.md`
