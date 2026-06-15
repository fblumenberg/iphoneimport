# Spec: Service Debug Output Mode

**Mission ID**: 01KV5C88M1MB64XFAJB42G0DZF
**Mission slug**: service-debug-output-mode-01KV5C88
**Target branch**: master
**Status**: Draft

---

## Overview

When the iPhone importer fails to find files, or returns fewer files than expected, there is no way to see what the service layer is actually doing internally. This feature adds a `--debug` flag that exposes service-level diagnostics — specifically which root paths are being probed, which directories are walked during dynamic discovery, and every raw file path the device returns before any filtering is applied. `--debug` is a strict superset of `--verbose`: enabling it automatically enables all verbose output as well.

---

## Goals

- Allow users to see exactly which root paths the file enumerator tries on the device, and whether each one exists.
- Allow users to see the directory walk performed during dynamic DCIM discovery (when known paths are absent).
- Allow users to see every raw filepath returned by the device before extension filtering, making it possible to diagnose why expected files are not appearing.
- Preserve the existing `--verbose` and default (silent) behaviour unchanged when `--debug` is not supplied.

## Non-Goals

- Debug output for services other than the media file enumerator (out of scope for this feature).
- Persistent log files — output goes to the terminal only.
- Machine-readable structured output formats.

---

## User Scenarios & Testing

### Scenario 1 — Debug run with iPhone connected

**Given** a user runs `iphoneimport import <output-folder> --debug`
**When** the enumerator probes root paths
**Then** for each candidate root path, a debug line is printed indicating the path and whether it was found on the device

**And when** a root path is not found and dynamic DCIM discovery begins
**Then** each directory visited during the walk is printed as it is entered

**And when** file enumeration runs over a discovered root
**Then** every raw filepath returned by the device is printed before extension filtering

**And** all verbose per-file lines (scan phase and import phase) are also printed, exactly as if `--verbose` were active

### Scenario 2 — Debug + dry-run

**Given** a user runs `iphoneimport import <output-folder> --debug --dry-run`
**Then** all debug diagnostics appear, all verbose output appears with the `DRY RUN` prefix, and no files are written

### Scenario 3 — Debug reveals filtered-out files

**Given** the device contains files with unsupported extensions (e.g. `.aae`, `.livp`)
**When** `--debug` is active
**Then** those filepaths appear in the raw device output lines, making it clear they exist but are being skipped by the extension filter

### Scenario 4 — Non-debug run (unchanged behaviour)

**Given** a user runs without `--debug`
**Then** no debug lines appear; `--verbose` behaviour and default behaviour are fully preserved

### Edge Cases

- If all known root paths exist, the dynamic discovery walk is not performed; no walk lines are printed.
- If the device returns zero files from a valid root, debug output shows the root was found and enumeration started, then no raw file lines follow.
- `--debug` and `--verbose` supplied together behave identically to `--debug` alone (no duplication of output).

---

## Requirements

### Functional Requirements

| ID     | Requirement                                                                                                                                                        | Status   |
|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------|
| FR-001 | The import command shall accept a `--debug` flag.                                                                                                                  | Proposed |
| FR-002 | When `--debug` is active, all output that `--verbose` produces shall also appear (debug implies verbose).                                                          | Proposed |
| FR-003 | When `--debug` is active, each candidate root path tested during root resolution shall be printed, along with whether it was found on the device.                  | Proposed |
| FR-004 | When `--debug` is active and dynamic DCIM discovery is triggered, each directory entered during the walk shall be printed as it is visited.                        | Proposed |
| FR-005 | When `--debug` is active, every raw filepath returned by the device during file enumeration shall be printed before any extension filtering is applied.            | Proposed |
| FR-006 | When `--debug` is active and `--dry-run` is also active, all debug output shall appear and the `DRY RUN` prefix shall be present on import-phase verbose lines.    | Proposed |
| FR-007 | When `--debug` is not supplied, no debug lines shall appear and all existing output behaviour shall be fully preserved.                                             | Proposed |
| FR-008 | Supplying both `--debug` and `--verbose` together shall produce identical output to supplying `--debug` alone (no duplicate lines).                                | Proposed |

### Non-Functional Requirements

| ID      | Requirement                                                                                            | Threshold            | Status   |
|---------|--------------------------------------------------------------------------------------------------------|----------------------|----------|
| NFR-001 | Debug lines shall be emitted in real time as each event occurs, not buffered.                          | Zero buffering delay | Proposed |
| NFR-002 | Enabling `--debug` shall not measurably increase import duration beyond the cost of terminal output.   | < 2 % overhead       | Proposed |

### Constraints

| ID    | Constraint                                                                                                                                      | Status   |
|-------|-------------------------------------------------------------------------------------------------------------------------------------------------|----------|
| C-001 | Debug output must not alter import logic, file selection, or error handling.                                                                    | Proposed |
| C-002 | Debug output must go to standard output, consistent with all other command output.                                                              | Proposed |
| C-003 | The final summary line (copied / failed / skipped / elapsed) must appear regardless of debug mode.                                              | Proposed |
| C-004 | Debug diagnostics from the file enumerator must be decoupled from terminal-rendering concerns (no direct console calls inside the service layer). | Proposed |

---

## Success Criteria

1. A user running `--debug` can identify, from terminal output alone, which root path the enumerator ultimately used to find files on the device.
2. A user running `--debug` when no known root matches can follow the dynamic directory walk and see exactly which paths were visited.
3. A user running `--debug` can confirm whether a specific file exists on the device and why it was or was not included in the import (via the raw vs. filtered filepath lines).
4. Running without `--debug` produces no change to existing output.

---

## Assumptions

- Debug output is intended for developers and power users diagnosing connectivity or enumeration problems; readability for non-technical users is not a goal.
- No short alias (e.g. `-d`) is provided for `--debug` to reduce accidental activation.
- Debug diagnostics from the enumerator are delivered to the command layer via a callback mechanism so that the service itself remains output-agnostic (consistent with C-004).

---

## Dependencies

- Existing `--verbose` flag and its `ImportCommand` branching logic (already shipped).
- `IMediaFileEnumerator` / `MediaFileEnumerator` — the primary service emitting debug events.
- `ImportCommand` option parsing (System.CommandLine).
