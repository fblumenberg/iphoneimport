# Feature Specification: Preserve iPhone Creation Date On Import

**Feature Directory**: `preserve-iphone-creation-date-on-import-01KXD34F`
**Created**: 2026-07-13
**Status**: Draft
**Target Branch**: master

## User Scenarios & Testing

### Primary User Story

As a user importing photos and videos from an iPhone, I want each imported file on disk to carry the date the photo/video was actually created on the iPhone, so that when I browse or sort the imported files by date, they appear in the correct chronological order — regardless of the order or speed in which the import copied them.

### Why This Matters

Today, every file written during an import receives a file-system date equal to the moment it was copied to the destination folder (i.e., "now"). Because the import may copy files in an order that isn't guaranteed to match their original chronological order (e.g., due to enumeration order across device folders, filtering, or parallelism), sorting the destination folder by file date does not reliably reproduce the order the photos/videos were actually taken. This makes the imported library's date-based ordering non-deterministic and unreliable.

### Acceptance Scenarios

1. **Given** an iPhone with photos/videos that have distinct, known creation dates, **When** the user runs an import into an empty output folder, **Then** each resulting file on disk has both its "Date Created" and "Date Modified" file-system timestamps set to that photo/video's original iPhone creation date (not the time of the import).
2. **Given** an import of multiple files whose iPhone creation dates are out of copy-order (e.g., an older photo is copied after a newer one), **When** the import completes, **Then** sorting the destination folder by file date reflects the original iPhone chronological order, not the order files were copied.
3. **Given** a file on the device for which no creation date can be determined, **When** that file is imported, **Then** the import still succeeds for that file, and its destination file keeps the current copy-time timestamp behavior (it is not treated as a failure).
4. **Given** an output folder containing files from a previous import (imported before this feature existed), **When** a new import is run, **Then** only the newly copied files in this run get iPhone-dated timestamps; pre-existing files already on disk are left untouched.

### Edge Cases

- A file whose device-reported creation date is missing/unavailable: destination timestamp falls back to the current copy-time behavior for that file only; the rest of the import is unaffected.
- A file whose device-reported creation date is implausible (e.g., far future, or before the device/format could exist): out of scope for this feature — the date is applied as reported, with no additional validation.
- Files that are skipped because they were already imported in a previous run: unaffected by this change since no new file is written.
- Files that fail to download: unaffected by this change since no destination file is created.

## Requirements

### Functional Requirements

| ID | Requirement | Status |
|------|-------------|--------|
| FR-001 | When a file is successfully copied to the output folder during import, the system MUST set the destination file's file-system Creation Time to the file's device-reported creation date. | Draft |
| FR-002 | When a file is successfully copied to the output folder during import, the system MUST set the destination file's file-system Last Modified (Last Write) Time to the file's device-reported creation date. | Draft |
| FR-003 | When a file's device-reported creation date is unavailable, the system MUST still complete the import of that file, leaving its destination timestamps at the value assigned at copy time (current behavior), without treating it as a failure. | Draft |
| FR-004 | The system MUST apply device-reported creation dates only to files copied during the current import run; the system MUST NOT modify the timestamps of files already present in the output folder from prior imports. | Draft |
| FR-005 | This behavior MUST apply uniformly to all imported photo and video file types the system already supports. | Draft |

### Non-Functional Requirements

| ID | Requirement | Status |
|------|-------------|--------|
| NFR-001 | Setting the destination file's timestamps MUST add no more than 10 milliseconds of additional processing time per file, so a 1,000-file import is not noticeably slower than today. | Draft |

### Constraints

| ID | Constraint | Status |
|------|-------------|--------|
| C-001 | No backfill or migration tool is in scope: files imported before this feature existed keep whatever timestamps they already have on disk. | Draft |
| C-002 | No new user-facing configuration/options are introduced by this feature; the corrected timestamp behavior is always on. | Draft |

## Key Entities

- **Imported Media File**: A photo or video copied from the device to the output folder during an import run; already tracked with a device-reported creation date, file name, size, and device path.

## Success Criteria

### Measurable Outcomes

- **SC-001**: After an import, 100% of newly copied files with a known device creation date show that same date as both their Date Created and Date Modified file-system timestamps.
- **SC-002**: Sorting the output folder by file date after an import reproduces the chronological order of the source photos/videos on the iPhone, for all files with a known creation date.
- **SC-003**: Files whose device creation date is unavailable are imported successfully at the same success rate as before this change (no new failures introduced).

## Assumptions

- The device-reported creation date already retrieved for each file during enumeration is trustworthy and is the correct source of truth for "the date the photo/video was taken" (no dependency on reading EXIF or other embedded metadata separately).
- "File date" in the user's problem report refers to the destination file's file-system timestamps (Date Created / Date Modified), not an in-file metadata field.
- Both Date Created and Date Modified should be corrected together, since different tools and views (Explorer, scripts, other apps) may sort or display by either one, and leaving one at copy-time would still produce non-deterministic ordering in some contexts.
