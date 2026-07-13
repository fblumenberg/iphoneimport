# Implementation Plan: Preserve iPhone Creation Date On Import

**Branch**: `master` | **Date**: 2026-07-13 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `kitty-specs/preserve-iphone-creation-date-on-import-01KXD34F/spec.md`

## Summary

`MediaFileEnumerator` already captures a per-file device-reported creation date (`MediaFile.CreatedAt`) via `IMediaDeviceAdapter.GetFileInfo`, but `FileImporter.Import()` never applies it to the copied file — the destination file keeps whatever Creation/Modified timestamp Windows assigns at copy time. The fix: immediately after a file is successfully downloaded in `FileImporter.Import()`, call `File.SetCreationTime` and `File.SetLastWriteTime` on the destination path using `file.CreatedAt`, when present. When `CreatedAt` is `null`, skip both calls and leave today's copy-time behavior for that file. No new abstraction is introduced — the change is a few lines in the existing `Import` loop, following the codebase's existing direct-`System.IO.File` style.

## Technical Context

**Language/Version**: C# 13 / .NET 10 (`net10.0-windows`)
**Primary Dependencies**: `MediaDevices` 1.10.1 (MTP device access), `System.CommandLine`, `Spectre.Console`; test stack: xUnit, FluentAssertions, Moq
**Storage**: Local file system only (destination output folder); no database
**Testing**: xUnit unit tests in `tests/IPhoneImporter.Tests/`, exercising `FileImporter` against real temp-directory files (no file-system mocking layer exists or is introduced)
**Target Platform**: Windows desktop (win-x64), self-contained published exe
**Project Type**: Single project (CLI + WinForms progress UI) — `src/IPhoneImporter/`
**Performance Goals**: No measurable slowdown of import; two additional `File.Set*Time` calls per copied file (≤10ms overhead per file, per NFR-001)
**Constraints**: Must not change behavior for files with no device-reported creation date (NFR/FR-003); must not touch files not copied in the current run (FR-004)
**Scale/Scope**: Single method change (`FileImporter.Import`) plus accompanying unit tests; no new files, no new public API surface

## Charter Check

*Skipped — no charter exists yet at `.kittify/charter/charter.md` in this repository.*

## Project Structure

### Documentation (this feature)

```
kitty-specs/preserve-iphone-creation-date-on-import-01KXD34F/
├── plan.md              # This file (/spec-kitty.plan command output)
├── research.md          # Phase 0 output (/spec-kitty.plan command)
├── data-model.md        # Phase 1 output (/spec-kitty.plan command)
├── quickstart.md        # Phase 1 output (/spec-kitty.plan command)
└── tasks.md             # Phase 2 output (/spec-kitty.tasks command - NOT created by /spec-kitty.plan)
```

No `contracts/` directory is generated for this feature — there are no API/wire contracts involved; the change is internal to `FileImporter.Import()`.

### Source Code (repository root)

```
src/IPhoneImporter/
├── Models/
│   └── MediaFile.cs            # unchanged — already exposes CreatedAt
└── Services/
    ├── FileImporter.cs         # MODIFIED — set destination timestamps after successful download
    └── IFileImporter.cs        # unchanged — public signature does not change

tests/IPhoneImporter.Tests/
└── FileImporterTests.cs        # MODIFIED — new test cases for timestamp behavior
```

**Structure Decision**: Single project (Option 1). This is a targeted fix inside the existing `Services/FileImporter.cs` file with matching test additions in `tests/IPhoneImporter.Tests/FileImporterTests.cs`. No new projects, folders, or public interfaces are introduced.

## Complexity Tracking

*No Charter Check violations — section not applicable.*
