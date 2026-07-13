---
affected_files: []
cycle_number: 2
mission_slug: preserve-iphone-creation-date-on-import-01KXD34F
reproduction_command:
reviewed_at: '2026-07-13T08:22:52Z'
reviewer_agent: unknown
verdict: rejected
wp_id: WP01
---

**Issue 1 (blocking)**: T002 and T003's acceptance-proving tests were never added.

The WP prompt's Subtask T002 requires a new test (e.g. `Import_SetsDestinationTimestamps_FromDeviceCreatedAt`) that copies a file with a known `MediaFile.CreatedAt` and asserts `File.GetCreationTime(dest)` / `File.GetLastWriteTime(dest)` equal that date. Subtask T003 requires a new test (e.g. `Import_NullCreatedAt_KeepsCopyTimeTimestamp_AndStillSucceeds`) proving a `CreatedAt == null` file still imports successfully with copy-time timestamps.

Neither test exists in the diff or the current `tests/IPhoneImporter.Tests/FileImporterTests.cs`. The only changes to that file are:
- a new `MakeFile(string, long, DateTime?)` overload, and
- extending the *existing* `Import_AlreadyImportedFile_IsSkipped` and `Import_SecondFileFails_LoopContinues_AndFailedNotRecorded` tests with negative "no destination file / not stamped" assertions (which is T004's scope, and is done correctly).

Grepping the whole test tree confirms there is exactly one `File.GetCreationTime` call in the entire suite, and it's a `NotBe` assertion on the *failed*-download path (`Import_SecondFileFails_LoopContinues_AndFailedNotRecorded`). There is no assertion anywhere that a successfully copied file's `CreationTime`/`LastWriteTime` actually equals the device's `CreatedAt`, and no test at all for the null-`CreatedAt` fallback path.

This means the change with the actual purpose of this WP — FR-001/FR-002 (stamp timestamps from `CreatedAt`) and FR-003 (null-safe fallback) — has zero automated regression coverage. Someone could revert the fix in `FileImporter.cs` today and the full test suite would still report the same 20 passing / 3 pre-existing failures. This is a hard requirement from the Definition of Done ("All five subtasks above are complete") and from T002/T003's explicit validation checklists, not a nitpick.

**Fix**: Add the two missing tests as specified in T002 and T003 of the WP prompt (or equivalent), asserting:
1. A file with a fixed, distinctive `CreatedAt` results in a destination file whose `File.GetCreationTime`/`GetLastWriteTime` equal that value exactly.
2. A file with `CreatedAt == null` still imports successfully (`Copied == 1`, `Failed == 0`) and its destination timestamp falls within the test's own before/after window (i.e., copy-time behavior, unregressed).

---

**Verified as correct / not blocking:**

- `src/IPhoneImporter/Services/FileImporter.cs`: the `using (var stream = ...) { device.DownloadFile(...); }` scoping change is correct — the stream is disposed (closing the file handle) before `File.SetCreationTime`/`SetLastWriteTime` run. The null-safe `if (file.CreatedAt is { } createdAt)` pattern is used (no unguarded `.Value`). The `dryRun` branch and `IsAlreadyImported` skip branch are byte-for-byte unchanged (confirmed via diff — no hunks touch those lines). This part of the diff matches the WP prompt's suggested code verbatim.
- `dotnet build` succeeds (0 errors, 0 warnings) in the lane worktree.
- `dotnet test`: 20 passed, 3 failed — matches the implementer's reported count.
- The 3 failures (`MediaFileEnumeratorTests.EnumerateFiles_DeviceFileId_IsCorrectlyFormatted`, `EnumerateFiles_ReturnsPhotosAndVideos_WhenDcimExists`, `EnumerateFiles_ExcludesNonMediaFiles`) are independently confirmed pre-existing and unrelated to WP01: WP01's diff does not touch `MediaFileEnumeratorTests.cs` or `MediaFileEnumerator.cs` at all (empty diff for both files), and inspection of `MediaFileEnumerator.ResolveRoots`/`KnownRootFolders` shows the source now checks `\Internal Storage` directly (photos live in `yyyyMM_x` subdirs) while these three tests still mock `DirectoryExists(@"\Internal Storage\DCIM")` — a real mismatch from an earlier merged mission, not something WP01 introduced or needs to fix.
- The `tests/IPhoneImporter.Tests/IPhoneImporter.Tests.csproj` fix (TargetFramework `net8.0` → `net10.0-windows`, plus `<Using Include="Xunit" />`) is a genuine pre-existing break, verified independently: checking out `master` and running `dotnet build` there reproduces `NU1201: Das Projekt iphoneimport ist nicht mit net8.0 ... kompatibel`, exactly as described, and no test file in the repo has an explicit `using Xunit;` or relies on a `GlobalUsings.cs` (none exists). This file is technically outside WP01's declared `owned_files`, which is a legitimate scope concern to flag, but the fix is small, mechanical, strictly necessary for `dotnet build`/`dotnet test` to run at all (blocking verification of every other WP too), and doesn't touch anything within this WP's actual feature logic. Not a rejection reason by itself — call it out when merging so it isn't silently absorbed into WP01's diff without visibility.

Please add the T002/T003 tests and resubmit for review.
