# Quickstart: Preserve iPhone Creation Date On Import

## Purpose

Manually verify that imported photos/videos carry the iPhone's original creation date as their file-system timestamps, instead of the time they were copied.

## Prerequisites

- An iPhone connected via USB, unlocked and trusted, containing at least two photos/videos with different, known creation dates (check "Date Taken" in the Photos app for reference).
- A built copy of `iphoneimport` (e.g., `dotnet build` from the repo root, or the published `iphoneimport.exe`).
- An empty destination folder for the import.

## Steps

1. Run an import into a fresh, empty output folder:
   ```
   iphoneimport --output <empty-folder-path>
   ```
2. After the import completes, inspect the destination files' timestamps, e.g. in PowerShell:
   ```powershell
   Get-ChildItem <empty-folder-path> | Select-Object Name, CreationTime, LastWriteTime
   ```
3. **Verify**: For each imported file, `CreationTime` and `LastWriteTime` match that photo/video's original date as shown in the iPhone's Photos app "Date Taken" (not the current date/time of the import run).
4. **Verify ordering**: Sort the destination folder by `LastWriteTime` (or `CreationTime`) — the resulting order should match the chronological order the photos/videos were taken on the iPhone, even if copy order differed.
5. **Re-run the import** on the same output folder (no new files added to the device). Confirm already-imported files are skipped and their timestamps are unchanged from step 3 (no timestamp is touched for skipped files).

## Expected Result

All newly copied files show the iPhone's original creation date as both their Date Created and Date Modified file-system timestamps; sorting by date reflects true chronological order regardless of copy order.
