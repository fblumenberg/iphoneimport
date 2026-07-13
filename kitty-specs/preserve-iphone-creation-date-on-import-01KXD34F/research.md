# Research: Preserve iPhone Creation Date On Import

## Decision 1: Where to apply the timestamp

**Decision**: Set the destination file's timestamps inside `FileImporter.Import()`, immediately after `device.DownloadFile(...)` completes successfully and the destination `FileStream` is disposed (so the file handle is closed before the timestamp calls), and immediately before `_history.RecordImport(...)`.

**Rationale**: This is the single place a destination file is created. Setting timestamps here keeps the change localized to one method, requires no new abstraction, and guarantees the timestamp is only ever applied to a file that was actually written by this run (satisfying FR-004 — files skipped as already-imported, or never downloaded due to a `dryRun`/failure path, are untouched).

**Alternatives considered**:
- Setting the timestamp inside `MediaDeviceAdapter.DownloadFile` — rejected: that method only knows about the device-side path and the output `Stream`, not the on-disk destination path or the `MediaFile.CreatedAt` value; plumbing them through would spread the concern across a layer that shouldn't know about destination timestamps.
- A dedicated post-processing pass over all copied files at the end of `Import()` — rejected: adds an extra loop and requires tracking which files were newly written vs. skipped, which the existing per-file loop already knows for free.

## Decision 2: `DateTimeKind` of `MediaFile.CreatedAt` / whether a UTC conversion is needed

**Decision**: Pass `file.CreatedAt.Value` directly to `File.SetCreationTime` / `File.SetLastWriteTime` with no explicit `DateTimeKind` conversion.

**Rationale**: `MediaFileSystemInfo.CreationTime`/`LastWriteTime` in the `MediaDevices` library (v1.10.1, matching the `MediaDevices` NuGet package reference in `src/IPhoneImporter/IPhoneImporter.csproj`) are implemented as thin pass-throughs over the underlying Windows Shell item's `DateCreated`/`DateModified` properties:

```csharp
public DateTime? CreationTime
{
    get { return this.item.DateCreated; }
    set { this.item.SetDateCreated(value.GetValueOrDefault(DateTime.Now)); }
}
```

The setter's fallback default is `DateTime.Now` (a `DateTimeKind.Local` value), which is strong evidence the underlying Shell item property is expressed in local wall-clock time, consistent with how Windows Explorer displays file/photo dates (local time, not UTC). `System.IO.File.SetCreationTime`/`SetLastWriteTime` already treat an incoming `DateTime` with `Kind == Local` (or `Unspecified`, which .NET treats as local for these APIs) correctly for a local file system call — no conversion is needed, and none is added.

**Alternatives considered**:
- Explicitly calling `.ToUniversalTime()`/`.ToLocalTime()` before the `File.Set*Time` calls — rejected: without confirmed evidence the source value is UTC, an explicit conversion risks *introducing* a timezone offset bug that does not exist today (today's bug is "date is wrong by being the copy time", not "date is wrong by being offset by a timezone"). Passing the value through unchanged preserves whatever wall-clock time the device already reports, matching what a user sees when they check "Date Taken" on the iPhone itself.

## Decision 3: Test strategy

**Decision**: Extend the existing `FileImporterTests.cs`, which already imports into `Path.GetTempPath()` and can assert directly against the real file system with `File.GetCreationTime(dest)` / `File.GetLastWriteTime(dest)`. No mocking framework or new seam is introduced for the file system.

**Rationale**: Confirmed via planning discovery — the codebase intentionally keeps `FileImporter` free of a file-system abstraction, and current tests already exercise real file I/O. Adding a seam solely for this fix would be a new pattern inconsistent with the rest of the test suite for a single-method change.

**Alternatives considered**: Introducing `IFileSystem` (or similar) for mockability — explicitly rejected during planning discovery in favor of matching existing style.

## Open items resolved

All `NEEDS CLARIFICATION` markers from the spec are resolved; no outstanding unknowns remain for design.
