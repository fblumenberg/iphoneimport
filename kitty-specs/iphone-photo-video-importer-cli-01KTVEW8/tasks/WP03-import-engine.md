---
work_package_id: WP03
title: Import Engine
dependencies:
- WP01
requirement_refs:
- FR-006
- FR-007
- FR-008
- FR-014
- FR-015
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
subtasks:
- T011
- T012
- T013
- T014
agent: "claude"
shell_pid: "12496"
history:
- date: '2026-06-11'
  event: Created
authoritative_surface: src/IPhoneImporter/Services/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Services/ImportHistoryService.cs
- src/IPhoneImporter/Services/IImportHistoryService.cs
- src/IPhoneImporter/Services/FileImporter.cs
- src/IPhoneImporter/Services/IFileImporter.cs
- src/IPhoneImporter/Models/ImportResult.cs
- tests/IPhoneImporter.Tests/ImportHistoryServiceTests.cs
- tests/IPhoneImporter.Tests/FileImporterTests.cs
tags: []
---

# WP03 — Import Engine

## Branch Strategy

- **Planning base**: `master`
- **Merge target**: `master`
- Depends on WP01 (models + `HistoryRepository`). Can execute in parallel with WP02. Run `spec-kitty agent action implement WP03 --agent <name>` to enter the correct workspace.

## Objective

Implement the two services that form the heart of the import logic: `ImportHistoryService` (decides what is new vs. already imported, and records successes) and `FileImporter` (drives the per-file copy loop with full error resilience — a failed file is warned and skipped, never aborts the run). This WP is the direct realization of FR-006 through FR-015.

## Context

- `HistoryRepository` (from WP01) is injected into `ImportHistoryService` — not instantiated directly.
- `MediaFile.DeviceFileId` (`{FileName}:{FileSize}`) is the sole deduplication key; no content hash.
- `FileImporter` depends on `IMediaDeviceAdapter` (from WP02's interface) to download files. Because WP02 and WP03 run in parallel, define a minimal `IMediaDeviceAdapter` stub in WP03 if WP02 hasn't landed yet; reconcile at WP04 merge.
- History is saved after **each successful file**, not in a batch at the end — this ensures partial progress is never lost if the run is interrupted mid-way (NFR-003).
- Failed files are **never** added to history so they are automatically retried on the next run (FR-015).

---

## Subtask T011 — Implement ImportHistoryService

**Purpose**: Load the history from `HistoryRepository`, expose O(1) dedup lookup, and record successful imports atomically one at a time.

**Files**:
- `src/IPhoneImporter/Services/IImportHistoryService.cs`
- `src/IPhoneImporter/Services/ImportHistoryService.cs`

**Interface**:
```csharp
namespace IPhoneImporter.Services;
using IPhoneImporter.Models;

public interface IImportHistoryService
{
    bool IsAlreadyImported(MediaFile file);
    void RecordImport(MediaFile file, string destinationPath);
    int TotalRecorded { get; }
}
```

**Implementation**:
```csharp
public sealed class ImportHistoryService : IImportHistoryService
{
    private readonly IHistoryRepository _repo;
    private readonly ImportHistory _history;
    private readonly HashSet<string> _knownIds;

    public ImportHistoryService(IHistoryRepository repo)
    {
        _repo = repo;
        _history = repo.Load();
        _knownIds = _history.Records.Select(r => r.DeviceFileId).ToHashSet();
    }

    public bool IsAlreadyImported(MediaFile file) =>
        _knownIds.Contains(file.DeviceFileId);

    public void RecordImport(MediaFile file, string destinationPath)
    {
        var record = new ImportRecord
        {
            DeviceFileId = file.DeviceFileId,
            OriginalFileName = file.FileName,
            DestinationPath = destinationPath,
            ImportedAt = DateTimeOffset.UtcNow,
            FileSize = file.FileSize
        };
        _history.Records.Add(record);
        _knownIds.Add(file.DeviceFileId);
        _repo.Save(_history);  // atomic write after every success
    }

    public int TotalRecorded => _history.Records.Count;
}
```

**Notes**:
- Loading history once at construction and maintaining a `HashSet` gives O(1) lookups across all files.
- `RecordImport` calls `_repo.Save()` immediately — if the process crashes after copying file N, files 1..N are already in history and won't be re-copied on the next run.
- The `HashSet` is updated in sync with `_history.Records` to keep them consistent.

**Validation**:
- [ ] File compiles
- [ ] See T013 for runtime validation

---

## Subtask T012 — Implement FileImporter

**Purpose**: Iterate over all `MediaFile` objects, skip those already imported, copy new ones, log warnings for failures, and return a structured result. A failed copy must never abort the loop (FR-014).

**Files**:
- `src/IPhoneImporter/Models/ImportResult.cs`
- `src/IPhoneImporter/Services/IFileImporter.cs`
- `src/IPhoneImporter/Services/FileImporter.cs`

**ImportResult model**:
```csharp
namespace IPhoneImporter.Models;

public sealed class ImportResult
{
    public int TotalFound { get; set; }
    public int Copied { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public List<(string FileName, string Reason)> Failures { get; } = new();
}
```

**Interface**:
```csharp
namespace IPhoneImporter.Services;
using IPhoneImporter.Models;
using MediaDevices;  // or IMediaDeviceAdapter from WP02

public interface IFileImporter
{
    ImportResult Import(
        IEnumerable<MediaFile> files,
        string outputFolder,
        MediaDevice device,
        bool dryRun,
        Action<MediaFile, int, int>? onProgress = null);  // file, current, total
}
```

**Implementation sketch**:
```csharp
public sealed class FileImporter : IFileImporter
{
    private readonly IImportHistoryService _history;

    public FileImporter(IImportHistoryService history) => _history = history;

    public ImportResult Import(
        IEnumerable<MediaFile> files,
        string outputFolder,
        MediaDevice device,
        bool dryRun,
        Action<MediaFile, int, int>? onProgress = null)
    {
        var fileList = files.ToList();
        var result = new ImportResult { TotalFound = fileList.Count };
        int current = 0;

        Directory.CreateDirectory(outputFolder);  // FR-005

        foreach (var file in fileList)
        {
            current++;

            if (_history.IsAlreadyImported(file))  // FR-008
            {
                result.Skipped++;
                continue;
            }

            if (dryRun)  // FR-012
            {
                result.Copied++;  // treated as "would copy"
                onProgress?.Invoke(file, current, fileList.Count);
                continue;
            }

            var dest = Path.Combine(outputFolder, file.FileName);

            try
            {
                device.DownloadFile(file.DevicePath, dest);  // FR-006
                _history.RecordImport(file, dest);           // FR-007
                result.Copied++;
                onProgress?.Invoke(file, current, fileList.Count);
            }
            catch (Exception ex)  // FR-014: never rethrow individual file errors
            {
                result.Failed++;
                result.Failures.Add((file.FileName, ex.Message));
                // FR-015: do NOT call _history.RecordImport() on failure
            }
        }

        return result;
    }
}
```

**Notes**:
- `Directory.CreateDirectory` is idempotent — no pre-check needed (FR-005).
- The `onProgress` callback is optional; WP04's `ImportCommand` will pass a Spectre.Console progress updater.
- In `dryRun` mode, `result.Copied` reflects "would-be copied" files; the summary in WP04 will label this correctly.
- File name collisions (two device files with the same name in different DCIM folders) are currently handled by overwriting — acceptable for the MVP scope.

**Validation**:
- [ ] File compiles
- [ ] See T014 for runtime validation

---

## Subtask T013 — Unit Tests for ImportHistoryService

**Purpose**: Verify dedup lookup, record writing, and that the history is updated after each `RecordImport` call.

**File**: `tests/IPhoneImporter.Tests/ImportHistoryServiceTests.cs`

**Test scenarios**:

1. **IsAlreadyImported returns false for new file**:
   - Load an empty history
   - Create a `MediaFile` with `DeviceFileId = "IMG_0001.JPG:1000"`
   - `IsAlreadyImported(file)` → `false`

2. **IsAlreadyImported returns true after RecordImport**:
   - Call `RecordImport(file, @"C:\Photos\IMG_0001.JPG")`
   - `IsAlreadyImported(file)` → `true`

3. **RecordImport calls Save on repo**:
   - Mock `IHistoryRepository`; verify `Save()` is called exactly once per `RecordImport`

4. **RecordImport adds correct fields**:
   - Verify `OriginalFileName`, `DestinationPath`, `FileSize`, and `DeviceFileId` are preserved
   - Verify `ImportedAt` is UTC and recent

5. **Load from non-empty history marks files as already imported**:
   - Pre-load a history with one record
   - Instantiate `ImportHistoryService` — its `IsAlreadyImported` should return `true` for that record's file

**Validation**:
- [ ] All five tests pass
- [ ] Moq `Save()` verify runs without error

---

## Subtask T014 — Unit Tests for FileImporter Error Resilience

**Purpose**: Verify that a copy failure on file N does not stop the import of files N+1 onward, and that failed files are not added to history.

**File**: `tests/IPhoneImporter.Tests/FileImporterTests.cs`

**Setup**: Mock `IImportHistoryService` and a fake device adapter. Since `MediaDevice` is sealed, use the `IMediaDeviceAdapter` interface from WP02 (or stub it here temporarily).

**Test scenarios**:

1. **All files succeed → result counts correct**:
   - 3 files, all new, all copy successfully
   - `result.Copied = 3`, `result.Skipped = 0`, `result.Failed = 0`
   - `RecordImport` called 3 times

2. **Second file fails → loop continues**:
   - 3 files; file 2 throws `IOException` during copy
   - Files 1 and 3 are copied successfully
   - `result.Copied = 2`, `result.Failed = 1`
   - `RecordImport` called only 2 times (not for the failed file) ← **FR-015 critical check**
   - `result.Failures` contains one entry with file 2's name

3. **Already-imported file is skipped**:
   - `IsAlreadyImported` returns `true` for file 1
   - `result.Skipped = 1`; `DownloadFile` never called for file 1

4. **Dry-run copies nothing**:
   - `dryRun = true`; `DownloadFile` never called
   - `result.Copied` reflects count of new files (not already-imported)
   - `RecordImport` never called

5. **onProgress callback invoked per file**:
   - Callback is invoked once per non-skipped file (including failures)
   - Current and total counts are correct

**Validation**:
- [ ] All five tests pass
- [ ] Test 2 explicitly asserts `RecordImport` is NOT called for the failed file

---

## Definition of Done

- [ ] `ImportHistoryService.IsAlreadyImported()` returns `false` for new files and `true` for previously recorded files (FR-008)
- [ ] `RecordImport()` saves history atomically after each success (NFR-003)
- [ ] `FileImporter` continues the import loop after any per-file exception (FR-014)
- [ ] Failed files are never added to history (FR-015)
- [ ] `ImportResult` accurately counts copied, skipped, and failed files (FR-010)
- [ ] All unit tests pass without a physical device

## Risks

- `device.DownloadFile()` may not exist under that exact name in the `MediaDevices` package — check the package's API: it may be `device.DownloadFile(string sourcePath, string destPath)` or similar. Adjust accordingly.
- File name collisions in the output folder are silently overwritten in MVP. If this is a concern, add a suffix counter (`IMG_0001_1.JPG`) — but do not gold-plate unless spec requires it.

## Reviewer Guidance

Run through the "Individual File Import Failure" user scenario from spec.md manually (simulate by injecting a mock that throws on file 2 of 3). Confirm the `WARN` output appears, the run completes, and the history does not contain the failed file.

## Activity Log

- 2026-06-11T14:31:34Z – claude – shell_pid=1468 – Started implementation via action command
- 2026-06-11T14:34:59Z – claude – shell_pid=1468 – WP03 complete: ImportHistoryService, FileImporter with per-file error resilience, 10 unit tests
- 2026-06-11T14:35:20Z – claude – shell_pid=12496 – Started review via action command
- 2026-06-11T14:36:19Z – claude – shell_pid=12496 – Review passed: All 8 acceptance criteria met. ImportHistoryService correctly uses HashSet for O(1) dedup, RecordImport calls repo.Save atomically per file (NFR-003), FileImporter catch block never rethrows (FR-014), RecordImport is not called on DownloadFile failure (FR-015 critical), ImportResult has all 4 required fields+Failures list, dryRun skips copy and history write, ImportHistoryServiceTests has 5 tests, FileImporterTests has 5 tests including explicit Times.Never assertion for failed file not recorded.
- 2026-06-11T15:04:53Z – claude – shell_pid=12496 – Post-merge state recording | Done override: Lane branch squash-merged to master in prior session; branch deleted
