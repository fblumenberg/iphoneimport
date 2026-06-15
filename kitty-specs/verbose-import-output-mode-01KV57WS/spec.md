# Spec: Verbose Import Output Mode

**Mission ID**: 01KV57WS9EFAJ8EST4ZHP4J93Q
**Mission slug**: verbose-import-output-mode-01KV57WS
**Target branch**: master
**Status**: Draft

---

## Overview

Users importing photos and videos from their iPhone have no visibility into which files are being discovered or where they are being written. This feature adds an opt-in verbose mode to the import command that prints each file's device path as it is found during scanning, and prints the source-to-destination mapping for each file as it is copied.

---

## Goals

- Give users real-time visibility into which files are discovered on the device.
- Give users real-time visibility into which files are being copied and where they land.
- Leave the default (non-verbose) experience unchanged.

## Non-Goals

- Changing the import logic or file selection behaviour.
- Structured or machine-readable output formats (e.g. JSON).
- Verbosity levels beyond a single on/off flag.

---

## User Scenarios & Testing

### Scenario 1 — Verbose scan and import

**Given** a user runs `iphoneimport import <output-folder> --verbose`
**And** the iPhone contains 3 new files
**When** scanning completes
**Then** 3 lines are printed, each showing the device path and filename of a discovered file, in the order they were found

**And when** import completes
**Then** 3 additional lines are printed, each showing `<device-path> → <destination-path>` for the copied file
**And** the final summary line is still printed

### Scenario 2 — Verbose + dry-run

**Given** a user runs `iphoneimport import <output-folder> --verbose --dry-run`
**When** scanning and the (simulated) import run
**Then** verbose lines for both phases are printed (destination paths shown even though no files are written)
**And** the "DRY RUN" header and summary still appear

### Scenario 3 — Non-verbose run (unchanged behaviour)

**Given** a user runs `iphoneimport import <output-folder>` without `--verbose`
**Then** no per-file lines are printed during scanning or import
**And** the progress bar and summary behave exactly as before

### Scenario 4 — Nothing to import

**Given** verbose mode is active
**And** all files have already been imported
**When** scanning completes
**Then** discovered files are still listed (they exist on the device)
**And** the "Nothing to import." message is printed as usual, with no import-phase lines

### Edge Cases

- If the device contains zero files matching supported extensions, no verbose scan lines are printed.
- If a file fails to copy, the import-phase verbose line is still printed (before the per-file warning), showing the intended destination.

---

## Requirements

### Functional Requirements

| ID     | Requirement                                                                                                                                 | Status   |
|--------|---------------------------------------------------------------------------------------------------------------------------------------------|----------|
| FR-001 | The import command shall accept a `--verbose` flag (long form) and a `-v` short alias.                                                      | Proposed |
| FR-002 | When `--verbose` is active, each file discovered during the scan phase shall be printed to standard output in real time, showing its device path and filename. | Proposed |
| FR-003 | When `--verbose` is active, each file processed during the import phase shall be printed to standard output in real time, showing the source device path and the full destination file path separated by ` → `. | Proposed |
| FR-004 | `--verbose` shall be combinable with `--dry-run`; import-phase lines shall include the intended destination path even when no file is written. | Proposed |
| FR-005 | When `--verbose` is not supplied, existing output behaviour (progress bar, summary, warnings) shall be fully preserved.                      | Proposed |
| FR-006 | Already-imported files (skipped during import) shall not produce import-phase verbose lines, reflecting that no copy action occurs.          | Proposed |

### Non-Functional Requirements

| ID      | Requirement                                                                                                         | Threshold              | Status   |
|---------|---------------------------------------------------------------------------------------------------------------------|------------------------|----------|
| NFR-001 | Verbose lines shall be emitted in real time as each file is processed, not buffered until phase completion.         | Zero buffering delay   | Proposed |
| NFR-002 | Enabling verbose mode shall not measurably increase the total import duration.                                      | < 1 % overhead         | Proposed |

### Constraints

| ID    | Constraint                                                                                                   | Status   |
|-------|--------------------------------------------------------------------------------------------------------------|----------|
| C-001 | The verbose flag must not alter import logic, file selection, deduplication, or error handling.              | Proposed |
| C-002 | The final summary line (copied / failed / skipped / elapsed) must appear regardless of verbose mode.         | Proposed |
| C-003 | Verbose output must be written to standard output, consistent with the rest of the command's output.         | Proposed |

---

## Success Criteria

1. A user running the command with `--verbose` can read every discovered file's device path and filename from the terminal output without inspecting the iPhone separately.
2. A user running the command with `--verbose` can confirm the exact destination path of every imported file from the terminal output.
3. A user running without `--verbose` observes no change in existing output.
4. `--verbose` and `--dry-run` can be combined without error, producing meaningful output for both phases.

---

## Assumptions

- The existing `--dry-run` flag already determines whether files are actually written; verbose mode reads that state rather than receiving its own.
- Standard output is an acceptable target; no separate log file is required.
- The destination path shown in verbose output is the fully-resolved path including filename and any date-based subdirectory the importer creates.

---

## Dependencies

- Existing `ImportCommand` option parsing (System.CommandLine).
- `IMediaFileEnumerator` for scan-phase events.
- `IFileImporter` / import loop for copy-phase events.
