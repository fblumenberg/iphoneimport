# iPhone Photo & Video Importer CLI

## Overview

A command-line tool for Windows that connects to an iPhone via USB, discovers all photos and videos on the device, copies new files to a user-specified output folder, and tracks which files have already been imported to avoid duplicates on subsequent runs.

## Goals

- Enable users to reliably transfer all photos and videos from an iPhone to a Windows PC via USB
- Ensure incremental imports: only new, not-yet-imported media is copied on each run
- Provide clear, actionable progress and status output in the terminal

## User Scenarios

### Primary Flow: First Import

1. User connects iPhone to Windows PC via USB cable
2. User unlocks iPhone and taps "Trust" when the device prompts to trust the computer
3. User runs the tool with a destination folder: `iphoneimport --output C:\Photos`
4. Tool detects the connected iPhone
5. Tool scans all photos and videos on the device
6. Tool copies all discovered files to the output folder
7. Tool records each imported file in the import history
8. User sees a summary: files found, files copied, elapsed time

### Secondary Flow: Incremental Import

1. User connects iPhone and runs the tool again with the same output folder
2. Tool detects previously imported files via the import history
3. Tool copies only new media (files absent from the history)
4. User sees a summary showing files found, files copied, and files skipped as already imported

### Error Flow: No iPhone Connected

1. User runs the tool without an iPhone connected
2. Tool prints a clear error: "No iPhone detected. Please connect your iPhone and unlock it."
3. Tool exits with a non-zero exit code

### Error Flow: iPhone Locked or Not Trusted

1. User runs the tool with iPhone connected but locked or not trusted
2. Tool prints: "iPhone found but access denied. Unlock your iPhone and tap 'Trust' if prompted."
3. Tool exits with a non-zero exit code

### Error Flow: Individual File Import Failure

1. During an import of 500 files, one file fails to copy (e.g. read error, corrupt file, or interrupted transfer)
2. Tool prints a warning for that file: "WARN: Failed to import IMG_0042.JPG — [reason]. Skipping."
3. Tool continues with the remaining 499 files
4. Completion summary shows files copied, files failed, and files skipped
5. Tool exits with a distinct exit code indicating partial success

## Functional Requirements

| ID | Requirement | Status |
|----|-------------|--------|
| FR-001 | The tool shall detect when a compatible iPhone is connected via USB | Proposed |
| FR-002 | The tool shall report a clear, actionable error if no iPhone is detected or if the device is locked or not trusted | Proposed |
| FR-003 | The tool shall discover all photos and videos stored on the connected iPhone, including the Camera Roll | Proposed |
| FR-004 | The tool shall accept a required `--output` (or `-o`) CLI argument specifying the destination folder | Proposed |
| FR-005 | The tool shall create the output folder if it does not already exist | Proposed |
| FR-006 | The tool shall copy discovered photos and videos to the specified output folder | Proposed |
| FR-007 | The tool shall maintain a persistent import history recording each successfully imported file | Proposed |
| FR-008 | On subsequent runs, the tool shall skip files already present in the import history | Proposed |
| FR-009 | The tool shall print progress to the terminal during import, including the current file name and a running count | Proposed |
| FR-010 | The tool shall print a completion summary showing total files found, files copied, files skipped, files failed, and elapsed time | Proposed |
| FR-011 | The tool shall exit with code 0 when all eligible files import successfully, code 1 on a fatal error (device not found, access denied), and code 2 when the import completes but one or more individual files failed | Proposed |
| FR-012 | The tool shall support a `--dry-run` flag that lists files that would be imported without copying them | Proposed |
| FR-013 | The tool shall support a `--reset` flag that clears the import history, causing all files to be treated as new on the next run | Proposed |
| FR-014 | When copying an individual file fails, the tool shall log a warning with the filename and reason, then continue importing the remaining files without stopping | Proposed |
| FR-015 | Files that failed to import shall not be added to the import history, so they are retried automatically on the next run | Proposed |

## Non-Functional Requirements

| ID | Requirement | Threshold | Status |
|----|-------------|-----------|--------|
| NFR-001 | Import throughput | A library of 1,000 photos averaging 4 MB each shall complete import in under 10 minutes on a USB 2.0 connection | Proposed |
| NFR-002 | Startup time | The tool shall be ready to begin scanning within 5 seconds of invocation on a Windows 10/11 PC | Proposed |
| NFR-003 | Import history durability | The import history shall not lose previously recorded entries when the tool is interrupted mid-import | Proposed |
| NFR-004 | Terminal output readability | All output shall be human-readable plain text; errors shall include enough context to diagnose the issue without additional tooling | Proposed |

## Constraints

| ID | Constraint | Status |
|----|------------|--------|
| C-001 | The tool runs on Windows 10 and Windows 11 only | Proposed |
| C-002 | The user must have unlocked the iPhone and accepted the "Trust This Computer" prompt before running the tool | Proposed |
| C-003 | The tool does not require iTunes to be installed, but Apple's USB drivers must be present on the host machine (installed automatically when Windows first detects the iPhone) | Proposed |
| C-004 | The import history is stored locally on the Windows machine, not on the iPhone | Proposed |
| C-005 | The tool is distributed as a single executable requiring no configuration files beyond the import history | Proposed |

## Success Criteria

- A user can import all photos and videos from a freshly connected iPhone with a single command in under 10 minutes for a 1,000-file library
- Running the tool a second time with no new photos taken copies zero files and exits with code 0
- The import history survives tool restarts and partial imports without losing previously recorded entries
- The tool produces a clearly documented exit code that enables scripted or scheduled automation
- A single file failure does not abort the import; the tool completes all remaining files and reports a non-zero exit code only to indicate partial failure

## Key Entities

| Entity | Description |
|--------|-------------|
| MediaFile | A photo or video file discovered on the iPhone, identified by its device-side unique identifier, original filename, file size, and creation date |
| ImportRecord | A record of a successfully imported file, including the unique file identifier, original filename, destination path, and import timestamp |
| ImportHistory | The persistent local store of all ImportRecords, consulted on each run to determine which files are new |

## Assumptions

- Files are identified for deduplication using the device-side file identifier combined with the original filename and file size — not a full content hash — to keep scanning fast
- Output files are placed flat in the output folder with no automatic sub-folder organization by date or album
- The import history file is stored in a standard user data location on the Windows machine (e.g., `%APPDATA%\iphoneimport\`)
- Apple's mobile device drivers — installed automatically when Windows first detects the iPhone — are sufficient; iTunes is not required

## Out of Scope

- Wireless or cloud-based import
- Automatic organization of output files by date, album, or metadata
- Deletion of photos from the iPhone after import
- Support for Android or other non-iPhone devices
- A graphical user interface
- Content-based deduplication (perceptual hash)
