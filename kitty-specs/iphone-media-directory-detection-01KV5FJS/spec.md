# Spec: iPhone Media Directory Detection Fix

**Mission**: `iphone-media-directory-detection-01KV5FJS`
**Created**: 2026-06-15
**Status**: Draft

---

## Problem Statement

When a user connects an iPhone to a Windows PC and runs the import tool, no media files are found. The tool searches for a `DCIM` subdirectory under `\Internal Storage`, which is an Android file system convention. iPhones do not expose a `DCIM` folder via MTP; instead, they store all photos and videos directly under `\Internal Storage` in date-based subdirectories.

## Intent Summary

Fix the media file discovery logic so that the tool correctly enumerates photos and videos from an iPhone's `\Internal Storage` directory. The subdirectory naming convention on iPhone follows the pattern `yyyyMM_x` where `x` is `_` or a lowercase letter `a–z`, allowing multiple directories per calendar month (e.g., `202606_a`, `202606_b`, `202605__`).

---

## Actors

| Actor | Description |
|-------|-------------|
| User | Person connecting an iPhone to a Windows PC and running the import tool |

---

## User Scenarios

### Scenario 1 — Successful detection on iPhone (primary flow)

1. User connects iPhone via USB and trusts the computer.
2. User runs `iphoneimport --output <folder>`.
3. Tool finds `\Internal Storage` on the device.
4. Tool enumerates media files from all `yyyyMM_x` subdirectories under `\Internal Storage`.
5. Tool reports the number of new files found and proceeds to import.

### Scenario 2 — Multiple month directories

1. Device has directories `\Internal Storage\202604_a`, `\Internal Storage\202605_a`, `\Internal Storage\202605_b`, `\Internal Storage\202606_a`.
2. Tool enumerates all four directories and imports all media found within.

### Scenario 3 — `\Internal Storage` not found (fallback)

1. Device does not expose `\Internal Storage` at the root level.
2. Tool falls back to dynamic discovery, walking the device tree up to 3 levels.
3. Discovery finds `\Internal Storage` (e.g., nested under a device label) and uses it.
4. If no media storage path is found, tool reports a clear "no media storage found" error.

### Scenario 4 — Debug output confirms correct paths

1. User runs with `--debug`.
2. Tool prints `DEBUG ROOT  \Internal Storage  [found]`.
3. Tool prints `DEBUG FILE` lines for files in `yyyyMM_x` subdirectories.
4. No `DCIM`-related path appears in debug output unless the device actually has a DCIM folder.

---

## Functional Requirements

| ID | Requirement | Priority | Status |
|----|-------------|----------|--------|
| FR-001 | When `\Internal Storage` exists on the device, the tool uses it as the media root and enumerates all files recursively within it. | Must | Proposed |
| FR-002 | The tool does not require a `DCIM` subdirectory to be present on the device in order to find media files. | Must | Proposed |
| FR-003 | The tool successfully enumerates media files from subdirectories matching the iPhone naming pattern `yyyyMM_x` (where `x` is `_` or `a–z`), e.g., `202606_a`. | Must | Proposed |
| FR-004 | The tool correctly handles multiple month directories in the same calendar month (e.g., both `202606_a` and `202606_b` are scanned). | Must | Proposed |
| FR-005 | When `\Internal Storage` is not found via the known-path list, the dynamic discovery fallback is able to locate it by walking the device tree, not by searching for a `DCIM` subfolder. | Should | Proposed |
| FR-006 | When no recognisable media storage path is found on the connected device, the tool outputs a human-readable error message and exits with a non-zero status. | Should | Proposed |

---

## Non-Functional Requirements

| ID | Requirement | Threshold | Priority | Status |
|----|-------------|-----------|----------|--------|
| NFR-001 | Enumeration latency overhead from the updated directory logic compared to the previous implementation is negligible. | < 100 ms per scan for a device with ≤ 50 subdirectories | Should | Proposed |

---

## Constraints

| ID | Constraint | Status |
|----|-----------|--------|
| C-001 | The media file enumeration service must not call the console or produce output directly; all diagnostic output is handled by callback (existing `onDebug` pattern). | Active |
| C-002 | No changes to `IMediaDeviceAdapter` interface — all device access goes through the existing adapter methods. | Active |
| C-003 | The fix applies only to `MediaFileEnumerator`; no other services require changes. | Active |

---

## Out of Scope

- Supporting Android-style `DCIM` paths (these continue to work via `\Phone\DCIM` in `KnownRootFolders`).
- Validating that a subdirectory name matches `yyyyMM_x` before scanning it — all subdirectories under `\Internal Storage` are scanned regardless of name.
- Changes to import logic, history tracking, or output formatting.

---

## Success Criteria

1. Running `iphoneimport --output <folder>` with a connected iPhone finds at least as many media files as are visible in Windows Explorer under `\Internal Storage`.
2. No `DCIM`-related path appears in `--debug` output unless the device actually exposes a directory named `DCIM`.
3. Files stored across multiple `yyyyMM_x` directories are all discovered in a single scan run.
4. The `dotnet build` passes with 0 errors and 0 warnings after the fix.

---

## Key Entities

| Entity | Description |
|--------|-------------|
| `KnownRootFolders` | Static list of candidate root paths tried before falling back to dynamic discovery. Must contain `\Internal Storage`. Must not contain `\Internal Storage\DCIM` or `\Internal Storage\Videos`. |
| `DiscoverDcim` | Dynamic fallback that walks the device tree. Must be generalised to find `\Internal Storage` (or any path containing photo/video files), not exclusively directories named `DCIM`. |

---

## Assumptions

- The iPhone exposes `\Internal Storage` as a top-level directory under the MTP device root when connected and trusted.
- Subdirectory names under `\Internal Storage` follow the `yyyyMM_x` convention but the tool does not need to validate this pattern — it scans all subdirectories.
- The existing `AllDirectories` recursion in `EnumerateFiles` is sufficient to reach files in `yyyyMM_x` directories once the correct root is identified.
- The partial fix already committed (`3ac2b38`, changing `KnownRootFolders` to `\Internal Storage`) may be sufficient for the primary path (FR-001–FR-004). FR-005 addresses the fallback discovery path.
