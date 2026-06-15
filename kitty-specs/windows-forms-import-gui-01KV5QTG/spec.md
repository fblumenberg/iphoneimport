# Specification: Windows Forms Import GUI

**Mission**: `windows-forms-import-gui-01KV5QTG`
**Created**: 2026-06-15
**Status**: Draft
**Type**: software-dev

---

## Overview

Add a graphical user interface to the iPhone photo/video importer tool. When the
tool is launched without any command-line arguments, it opens a single resizable
window instead of printing usage. The window provides controls for the core
import workflow — choosing the output folder, optionally restricting the date
range, toggling dry-run mode — and shows live progress and a scrolling log
while the import runs. The command-line interface remains fully operational when
arguments are supplied.

---

## Problem Statement

The existing tool requires users to remember flag syntax and run it from a
terminal. A simple GUI lowers the barrier for occasional use: the user launches
the executable, fills in a folder path, and clicks Start — no command memorised.

---

## User Stories

| ID   | As a…         | I want to…                                         | So that…                                              |
|------|---------------|----------------------------------------------------|-------------------------------------------------------|
| US-1 | casual user   | launch the importer by double-clicking the exe     | I don't need to remember CLI syntax                   |
| US-2 | casual user   | browse to my output folder using a folder dialog   | I don't have to type a path manually                  |
| US-3 | casual user   | restrict the import to a specific date range       | I only copy photos I haven't imported yet             |
| US-4 | casual user   | tick "dry run" before committing                   | I can see what would be imported without copying      |
| US-5 | casual user   | watch a progress bar and scrolling log             | I know the import is working and can track completion |
| US-6 | casual user   | see a completion summary                           | I know how many files were copied, skipped, or failed |
| US-7 | power user    | continue using the CLI unchanged                   | my scripts and automation are unaffected              |

---

## Functional Requirements

| ID     | Requirement                                                                                                       | Priority | Status   |
|--------|-------------------------------------------------------------------------------------------------------------------|----------|----------|
| FR-001 | The tool opens a GUI window when launched with no command-line arguments                                          | P1       | Proposed |
| FR-002 | The window contains a text field pre-populated with the last-used output folder and a Browse button that opens a native OS folder-picker dialog | P1 | Proposed |
| FR-003 | The window contains an optional "From" text field accepting a month in yyyyMM format (e.g. 202606)               | P1       | Proposed |
| FR-004 | The window contains an optional "To" text field accepting a month in yyyyMM format                               | P1       | Proposed |
| FR-005 | The window contains a "Dry run" checkbox, unchecked by default                                                   | P1       | Proposed |
| FR-006 | The window contains a "Start" button that begins the import when clicked                                          | P1       | Proposed |
| FR-007 | The Start button is disabled and shows a "Running…" label while an import is in progress                         | P1       | Proposed |
| FR-008 | Import runs on a background thread so the UI remains responsive during the operation                             | P1       | Proposed |
| FR-009 | A progress bar in the window reflects the proportion of files processed during the import                        | P1       | Proposed |
| FR-010 | A scrolling log area in the window displays each file's status as it is processed                                 | P1       | Proposed |
| FR-011 | When the import completes, a summary line is appended to the log showing files copied, skipped, and failed        | P1       | Proposed |
| FR-012 | If the From or To field contains an invalid yyyyMM value, an inline error message is shown and the import does not start | P2  | Proposed |
| FR-013 | If From is later than To, an inline error message is shown and the import does not start                          | P2       | Proposed |
| FR-014 | If no output folder is entered, an inline error message is shown and the import does not start                    | P1       | Proposed |
| FR-015 | The CLI continues to accept all existing arguments and behaves exactly as before when any argument is present     | P1       | Proposed |

---

## Non-Functional Requirements

| ID      | Requirement                                                                                              | Threshold        | Priority | Status   |
|---------|----------------------------------------------------------------------------------------------------------|------------------|----------|----------|
| NFR-001 | The GUI window must be visible and interactive after launch                                              | ≤ 3 seconds      | P1       | Proposed |
| NFR-002 | Log lines must appear in the scroll area within a perceptible time of each file being processed          | ≤ 500 ms per line | P1      | Proposed |
| NFR-003 | The window must be resizable and must not clip controls when resized to typical laptop screen dimensions (1280×720 minimum) | Meets minimum at 1280×720 | P2 | Proposed |
| NFR-004 | The last-used output folder is remembered between sessions                                               | Persisted across restarts | P2 | Proposed |

---

## Constraints

| ID    | Constraint                                                                                                       | Status   |
|-------|------------------------------------------------------------------------------------------------------------------|----------|
| C-001 | The GUI must run on Windows only; no cross-platform GUI framework is required                                    | Accepted |
| C-002 | The existing service layer (ImportCommand and all downstream services) must be reused without modification       | Accepted |
| C-003 | The existing CLI entry point must remain fully functional; no existing CLI argument may be removed or changed    | Accepted |
| C-004 | Date range validation in the GUI must apply the same rules as the CLI (6 digits, month 01–12, from ≤ to)        | Accepted |
| C-005 | The GUI must not expose the --reset, --debug, or --verbose options                                              | Accepted |

---

## User Scenarios & Testing

### Scenario 1 — Happy path: first-time import

1. User double-clicks `IPhoneImporter.exe` (no arguments).
2. The GUI window opens with an empty output folder field.
3. User clicks Browse, selects `D:\Photos`, and the field populates.
4. User leaves From and To empty (no date filter).
5. User clicks Start.
6. The progress bar advances and log lines appear for each scanned file.
7. On completion, the log shows: "Done. 42 copied, 0 failed, 3 skipped."
8. The Start button re-enables.

### Scenario 2 — Dry run with date range

1. User launches the GUI.
2. Enters output folder `D:\Photos`.
3. Enters `202601` in From and `202606` in To.
4. Ticks "Dry run".
5. Clicks Start.
6. Log shows only files that would be copied from Jan–Jun 2026; nothing is written to disk.

### Scenario 3 — Validation: invalid From value

1. User enters `2026-06` in the From field.
2. Clicks Start.
3. An error message appears near the From field: "From: must be yyyyMM (e.g. 202606)".
4. Import does not begin.

### Scenario 4 — Validation: inverted range

1. User enters `202606` in From and `202601` in To.
2. Clicks Start.
3. An error message appears: "From must not be later than To."
4. Import does not begin.

### Scenario 5 — CLI unchanged

1. User runs `IPhoneImporter.exe --output D:\Photos --dry-run` from a terminal.
2. The tool behaves exactly as before: no GUI window opens, console output appears.

### Scenario 6 — Last-used folder remembered

1. User runs the GUI and imports to `D:\Photos`.
2. User closes the window.
3. User re-launches the GUI.
4. The output folder field is pre-filled with `D:\Photos`.

---

## Success Criteria

1. The GUI window opens within 3 seconds of launching the executable with no arguments on the target machine.
2. An import completes successfully via the GUI with the same files copied as the equivalent CLI invocation.
3. Invalid date inputs and missing output folder produce visible error messages before the import starts.
4. The progress bar and log update continuously during a real import — the window does not freeze.
5. All existing CLI acceptance scenarios pass without modification after the GUI code is added.

---

## Assumptions

- The tool runs as a Windows desktop application. No installer or elevation is required beyond what the existing CLI needs.
- A single connected iPhone is expected. Multi-device selection is out of scope.
- The last-used folder is stored in user application data (no roaming, no registry).
- The log area does not need to be saved to a file from within the GUI; users can copy text manually if needed.
- Icons, theming, and branding are out of scope; default system styling is acceptable.
