---
work_package_id: WP01
title: Service Layer — DateRangeFilter Model and Enumerator
dependencies: []
requirement_refs:
- FR-001
- FR-002
- FR-003
- FR-004
- FR-005
- FR-006
- FR-007
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-import-date-range-filter-01KV5K5P
base_commit: c012dd5ec51dae72a2b7347d89861014a1b1f890
created_at: '2026-06-15T12:30:38.238873+00:00'
subtasks:
- T001
- T002
- T003
- T004
- T005
shell_pid: "2764"
history: []
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Models/DateRangeFilter.cs
- src/IPhoneImporter/Services/IMediaFileEnumerator.cs
- src/IPhoneImporter/Services/MediaFileEnumerator.cs
tags: []
agent: "claude:sonnet:reviewer:reviewer"
---

# WP01 — Service Layer: DateRangeFilter Model and Enumerator

## Branch Strategy

- **Planning/base branch**: `master`
- **Merge target**: `master`
- Execution worktrees are allocated per computed lane from `lanes.json`.
  Do not branch manually; the runtime resolves the correct workspace.

## Objective

Introduce the `DateRangeFilter` record, update the `IMediaFileEnumerator` interface, and
implement directory-level filtering in `MediaFileEnumerator`. After this WP the service layer
compiles cleanly; WP02 (CLI wiring) depends on this WP.

## Context

### Affected files

```
src/IPhoneImporter/Models/DateRangeFilter.cs       ← NEW
src/IPhoneImporter/Services/IMediaFileEnumerator.cs  ← add optional filter param
src/IPhoneImporter/Services/MediaFileEnumerator.cs   ← refactor + implement filter
```

### How media directories are structured on iPhone

The MTP root `\Internal Storage` contains date-named subdirectories:

```
\Internal Storage\
  202606_a\        ← yyyyMM_x format — first 6 chars are digits
    IMG_0001.HEIC
    IMG_0002.MOV
  202605_b\
    IMG_0050.HEIC
```

`EnumerateFiles` currently calls `device.EnumerateFiles(root, "*", SearchOption.AllDirectories)`
which recurses into every subdirectory. When a date filter is active we instead enumerate
subdirectories explicitly, extract their `yyyyMM` prefix, and skip directories that fall outside
the range. This satisfies C-003 (filter at directory level, not file level).

### Current `MediaFileEnumerator.cs` (full file for reference)

```csharp
using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public sealed class MediaFileEnumerator : IMediaFileEnumerator
{
    private static readonly HashSet<string> PhotoVideoExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tiff",
            ".mp4", ".mov", ".m4v", ".3gp", ".avi"
        };

    private static readonly string[] KnownRootFolders =
    [
        @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs (e.g. 202606_a)
        @"\Phone\DCIM"          // Android
    ];

    public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
    {
        var roots = ResolveRoots(device, onDebug);

        foreach (var root in roots)
        {
            foreach (var filePath in device.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                onDebug?.Invoke($"DEBUG FILE  {filePath}");   // BEFORE the extension filter

                var ext = Path.GetExtension(filePath);
                if (!PhotoVideoExtensions.Contains(ext))
                    continue;

                var (length, createdAt) = device.GetFileInfo(filePath);
                var fileName = Path.GetFileName(filePath);

                yield return new MediaFile
                {
                    FileName = fileName,
                    DevicePath = filePath,
                    FileSize = length,
                    CreatedAt = createdAt,
                    DeviceFileId = MediaFile.BuildId(fileName, length)
                };
            }
        }
    }

    private static List<string> ResolveRoots(IMediaDeviceAdapter device, Action<string>? onDebug)
    {
        var known = new List<string>();
        foreach (var folder in KnownRootFolders)
        {
            var exists = device.DirectoryExists(folder);
            onDebug?.Invoke($"DEBUG ROOT  {folder}  [{(exists ? "found" : "not found")}]");
            if (exists) known.Add(folder);
        }
        if (known.Count > 0)
            return known;

        onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
        var discovered = new List<string>();
        DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);

        if (discovered.Count == 0)
            onDebug?.Invoke(@"DEBUG WARN  no media storage root found on device");

        return discovered;
    }

    private static void DiscoverMediaRoots(IMediaDeviceAdapter device, string path, int depth,
        List<string> found, Action<string>? onDebug)
    {
        if (depth > 3)
            return;

        IEnumerable<string> children;
        try { children = device.EnumerateDirectories(path); }
        catch { return; }

        foreach (var child in children)
        {
            onDebug?.Invoke($"DEBUG WALK  {child}");

            var name = Path.GetFileName(child);
            if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Internal Storage", StringComparison.OrdinalIgnoreCase))
                found.Add(child);
            else
                DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
        }
    }
}
```

---

## Subtask T001 — Create `DateRangeFilter.cs`

**Purpose**: Introduce the filter value-type that the service and CLI layers both reference.

**Steps**:

1. Create `src/IPhoneImporter/Models/DateRangeFilter.cs`:

```csharp
namespace IPhoneImporter.Models;

public sealed record DateRangeFilter(string? From, string? To)
{
    public bool Includes(string yearMonth) =>
        (From == null || string.CompareOrdinal(yearMonth, From) >= 0) &&
        (To == null || string.CompareOrdinal(yearMonth, To) <= 0);
}
```

Notes:
- `string.CompareOrdinal` on 6-digit strings is numerically equivalent to numeric comparison for `yyyyMM` values.
- `null` on either end means unbounded (FR-003: both options optional).
- The record is `sealed` and immutable — no mutable state.

**Files**: `src/IPhoneImporter/Models/DateRangeFilter.cs` (new, ~10 lines)

**Validation**:
- [ ] File exists at the correct path
- [ ] `namespace IPhoneImporter.Models` is correct
- [ ] `Includes("202606")` with `From = "202606"` returns `true`
- [ ] `Includes("202605")` with `From = "202606"` returns `false`
- [ ] `Includes("202607")` with `To = "202606"` returns `false`

---

## Subtask T002 — Update `IMediaFileEnumerator` Interface

**Purpose**: Add `DateRangeFilter? filter = null` so the service and command layers can pass a filter without breaking existing call sites.

**Steps**:

1. Open `src/IPhoneImporter/Services/IMediaFileEnumerator.cs`. Current content:

```csharp
using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public interface IMediaFileEnumerator
{
    IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null);
}
```

2. Add the `using` directive for `IPhoneImporter.Models` if not already present, then update the interface:

```csharp
using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public interface IMediaFileEnumerator
{
    IEnumerable<MediaFile> EnumerateFiles(
        IMediaDeviceAdapter device,
        Action<string>? onDebug = null,
        DateRangeFilter? filter = null);
}
```

**Files**: `src/IPhoneImporter/Services/IMediaFileEnumerator.cs` (~8 lines)

**Validation**:
- [ ] Interface has exactly the three parameters shown above
- [ ] `DateRangeFilter?` is the correct nullable reference type
- [ ] The `using IPhoneImporter.Models;` directive is present

---

## Subtask T003 — Extract `ProcessFilePaths` in `MediaFileEnumerator`

**Purpose**: Avoid duplicating the per-file processing loop (extension filter, `GetFileInfo`, `MediaFile` construction) across the `filter == null` and `filter != null` code paths.

**Steps**:

1. In `MediaFileEnumerator.cs`, add the following private static method (after the `DiscoverMediaRoots` method):

```csharp
private static IEnumerable<MediaFile> ProcessFilePaths(
    IEnumerable<string> filePaths, IMediaDeviceAdapter device, Action<string>? onDebug)
{
    foreach (var filePath in filePaths)
    {
        onDebug?.Invoke($"DEBUG FILE  {filePath}");   // BEFORE the extension filter

        var ext = Path.GetExtension(filePath);
        if (!PhotoVideoExtensions.Contains(ext))
            continue;

        var (length, createdAt) = device.GetFileInfo(filePath);
        var fileName = Path.GetFileName(filePath);

        yield return new MediaFile
        {
            FileName = fileName,
            DevicePath = filePath,
            FileSize = length,
            CreatedAt = createdAt,
            DeviceFileId = MediaFile.BuildId(fileName, length)
        };
    }
}
```

2. Update the existing `EnumerateFiles` body to use `ProcessFilePaths` (before the filter path is added in T004):

```csharp
public IEnumerable<MediaFile> EnumerateFiles(
    IMediaDeviceAdapter device,
    Action<string>? onDebug = null,
    DateRangeFilter? filter = null)
{
    var roots = ResolveRoots(device, onDebug);

    foreach (var root in roots)
    {
        foreach (var file in ProcessFilePaths(
            device.EnumerateFiles(root, "*", SearchOption.AllDirectories), device, onDebug))
            yield return file;
    }
}
```

The behaviour after T003 is **identical to before** — the refactor is pure extraction. T004 will add the `filter != null` branch.

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] `ProcessFilePaths` is a `private static IEnumerable<MediaFile>` method
- [ ] `EnumerateFiles` now calls `ProcessFilePaths` instead of inline loop
- [ ] `DEBUG FILE` still fires (it is inside `ProcessFilePaths`)
- [ ] `dotnet build` — 0 errors at this point

---

## Subtask T004 — Add `GetYearMonthPrefix`; Implement Directory-Level Filter Path

**Purpose**: Add the helper that extracts a `yyyyMM` prefix from a directory name, then add the `filter != null` branch in `EnumerateFiles` that applies the date filter at directory level before enumerating files.

**Steps**:

1. Add the private static helper (alongside `ProcessFilePaths`):

```csharp
/// Returns the 6-digit yyyyMM prefix if the name starts with exactly 6 digits, else null.
private static string? GetYearMonthPrefix(string name) =>
    name.Length >= 6 && name[..6].All(char.IsDigit) ? name[..6] : null;
```

2. Update `EnumerateFiles` to add the `filter != null` branch:

```csharp
public IEnumerable<MediaFile> EnumerateFiles(
    IMediaDeviceAdapter device,
    Action<string>? onDebug = null,
    DateRangeFilter? filter = null)
{
    var roots = ResolveRoots(device, onDebug);

    foreach (var root in roots)
    {
        if (filter == null)
        {
            // Unchanged behaviour: recurse into all subdirs from root
            foreach (var file in ProcessFilePaths(
                device.EnumerateFiles(root, "*", SearchOption.AllDirectories), device, onDebug))
                yield return file;
        }
        else
        {
            // Filter active: enumerate subdirs explicitly so we can skip out-of-range dirs
            // before any file enumeration occurs (C-003).

            // 1. Files directly in root (no date-subdir layer — e.g. Android flat layout)
            foreach (var file in ProcessFilePaths(
                device.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly), device, onDebug))
                yield return file;

            // 2. Subdirectories of root — apply date filter
            IEnumerable<string> subdirs;
            try { subdirs = device.EnumerateDirectories(root); }
            catch { subdirs = []; }

            foreach (var subdir in subdirs)
            {
                var prefix = GetYearMonthPrefix(Path.GetFileName(subdir));
                if (prefix != null && !filter.Includes(prefix))
                {
                    // Directory name matches yyyyMM pattern but falls outside the range
                    onDebug?.Invoke($"DEBUG SKIP  {subdir}  [date filter]");
                    continue;
                }
                // prefix == null (non-date dir like Camera) OR prefix in range → include
                foreach (var file in ProcessFilePaths(
                    device.EnumerateFiles(subdir, "*", SearchOption.AllDirectories), device, onDebug))
                    yield return file;
            }
        }
    }
}
```

**Key invariants to preserve**:
- When `filter == null`, behaviour is bit-for-bit identical to the current code.
- `DEBUG FILE` still fires for every file path before the extension filter (inside `ProcessFilePaths`).
- `DEBUG SKIP` fires only when a directory has a `yyyyMM` prefix AND is out of range.
- Directories without a `yyyyMM` prefix (e.g., Android `Camera`) are always included (FR-006).
- `DEBUG ROOT`, `DEBUG DISCOVER`, `DEBUG WALK` are unchanged (they are in `ResolveRoots`/`DiscoverMediaRoots`).

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] `GetYearMonthPrefix("202606_a")` returns `"202606"`
- [ ] `GetYearMonthPrefix("Camera")` returns `null`
- [ ] `GetYearMonthPrefix("20260")` (5 chars) returns `null`
- [ ] `filter == null` branch uses `AllDirectories` — same as before
- [ ] `filter != null` branch: `DEBUG SKIP` emitted for out-of-range dirs
- [ ] `filter != null` branch: dirs without `yyyyMM` prefix are NOT skipped

---

## Subtask T005 — Build Verification

**Purpose**: Confirm the service-layer changes compile cleanly before WP02 begins CLI wiring.

**Steps**:

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

Must produce **0 errors, 0 warnings**.

**Files**: no changes — build verification only

**Validation**:
- [ ] `dotnet build` — 0 errors, 0 warnings

---

## Complete target state of `MediaFileEnumerator.cs`

```csharp
using IPhoneImporter.Models;

namespace IPhoneImporter.Services;

public sealed class MediaFileEnumerator : IMediaFileEnumerator
{
    private static readonly HashSet<string> PhotoVideoExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".heic", ".heif", ".png", ".gif", ".tiff",
            ".mp4", ".mov", ".m4v", ".3gp", ".avi"
        };

    private static readonly string[] KnownRootFolders =
    [
        @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs (e.g. 202606_a)
        @"\Phone\DCIM"          // Android
    ];

    public IEnumerable<MediaFile> EnumerateFiles(
        IMediaDeviceAdapter device,
        Action<string>? onDebug = null,
        DateRangeFilter? filter = null)
    {
        var roots = ResolveRoots(device, onDebug);

        foreach (var root in roots)
        {
            if (filter == null)
            {
                foreach (var file in ProcessFilePaths(
                    device.EnumerateFiles(root, "*", SearchOption.AllDirectories), device, onDebug))
                    yield return file;
            }
            else
            {
                foreach (var file in ProcessFilePaths(
                    device.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly), device, onDebug))
                    yield return file;

                IEnumerable<string> subdirs;
                try { subdirs = device.EnumerateDirectories(root); }
                catch { subdirs = []; }

                foreach (var subdir in subdirs)
                {
                    var prefix = GetYearMonthPrefix(Path.GetFileName(subdir));
                    if (prefix != null && !filter.Includes(prefix))
                    {
                        onDebug?.Invoke($"DEBUG SKIP  {subdir}  [date filter]");
                        continue;
                    }
                    foreach (var file in ProcessFilePaths(
                        device.EnumerateFiles(subdir, "*", SearchOption.AllDirectories), device, onDebug))
                        yield return file;
                }
            }
        }
    }

    private static List<string> ResolveRoots(IMediaDeviceAdapter device, Action<string>? onDebug)
    {
        var known = new List<string>();
        foreach (var folder in KnownRootFolders)
        {
            var exists = device.DirectoryExists(folder);
            onDebug?.Invoke($"DEBUG ROOT  {folder}  [{(exists ? "found" : "not found")}]");
            if (exists) known.Add(folder);
        }
        if (known.Count > 0)
            return known;

        onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
        var discovered = new List<string>();
        DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);

        if (discovered.Count == 0)
            onDebug?.Invoke(@"DEBUG WARN  no media storage root found on device");

        return discovered;
    }

    private static void DiscoverMediaRoots(IMediaDeviceAdapter device, string path, int depth,
        List<string> found, Action<string>? onDebug)
    {
        if (depth > 3)
            return;

        IEnumerable<string> children;
        try { children = device.EnumerateDirectories(path); }
        catch { return; }

        foreach (var child in children)
        {
            onDebug?.Invoke($"DEBUG WALK  {child}");

            var name = Path.GetFileName(child);
            if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Internal Storage", StringComparison.OrdinalIgnoreCase))
                found.Add(child);
            else
                DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
        }
    }

    private static IEnumerable<MediaFile> ProcessFilePaths(
        IEnumerable<string> filePaths, IMediaDeviceAdapter device, Action<string>? onDebug)
    {
        foreach (var filePath in filePaths)
        {
            onDebug?.Invoke($"DEBUG FILE  {filePath}");

            var ext = Path.GetExtension(filePath);
            if (!PhotoVideoExtensions.Contains(ext))
                continue;

            var (length, createdAt) = device.GetFileInfo(filePath);
            var fileName = Path.GetFileName(filePath);

            yield return new MediaFile
            {
                FileName = fileName,
                DevicePath = filePath,
                FileSize = length,
                CreatedAt = createdAt,
                DeviceFileId = MediaFile.BuildId(fileName, length)
            };
        }
    }

    private static string? GetYearMonthPrefix(string name) =>
        name.Length >= 6 && name[..6].All(char.IsDigit) ? name[..6] : null;
}
```

---

## Definition of Done

- [ ] `src/IPhoneImporter/Models/DateRangeFilter.cs` exists with `Includes()` method
- [ ] `IMediaFileEnumerator.EnumerateFiles` has `DateRangeFilter? filter = null` parameter
- [ ] `MediaFileEnumerator` has `ProcessFilePaths` and `GetYearMonthPrefix` private methods
- [ ] `EnumerateFiles` has `filter == null` branch (unchanged behaviour) and `filter != null` branch (directory-level filter)
- [ ] `DEBUG SKIP  {subdir}  [date filter]` emitted for out-of-range date-named dirs
- [ ] Non-date directories (no `yyyyMM` prefix) always included when filter is active
- [ ] `dotnet build` — 0 errors, 0 warnings

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| `IEnumerable<string> subdirs = []` — collection expression syntax may not compile in all .NET versions | Low | .NET 10 supports collection expressions; if issue occurs use `Array.Empty<string>()` or `Enumerable.Empty<string>()` |
| `device.EnumerateDirectories` throws an exception in the filter path | Medium | Wrap in `try { } catch { subdirs = []; }` as done in existing `DiscoverMediaRoots` |
| Forgetting to update `IMediaFileEnumerator` causes the build to fail with interface mismatch | Low | T002 explicitly updates the interface; T005 catches any miss |

## Reviewer Guidance

- Confirm `DateRangeFilter.Includes` uses `CompareOrdinal` (not `string.Compare` with culture).
- Confirm `filter == null` path is **identical** to the previous code (no accidental behaviour change).
- Confirm `DEBUG FILE` still fires for every file path (it must be the first line of `ProcessFilePaths`).
- Confirm `DEBUG SKIP` fires for out-of-range dirs, NOT for non-date dirs.
- Confirm build is clean (0 errors, 0 warnings).

## Implementation Command

```bash
spec-kitty agent action implement WP01 --agent <name>
```

## Activity Log

- 2026-06-15T12:30:40Z – claude:sonnet:orchestrator:orchestrator – shell_pid=15864 – Assigned agent via action command
- 2026-06-15T12:35:20Z – claude:sonnet:orchestrator:orchestrator – shell_pid=15864 – Service layer complete: DateRangeFilter record, updated interface, directory-level filter with DEBUG SKIP, build clean
- 2026-06-15T12:35:38Z – claude:sonnet:reviewer:reviewer – shell_pid=2764 – Started review via action command
- 2026-06-15T12:39:58Z – claude:sonnet:reviewer:reviewer – shell_pid=2764 – Review passed: all DoD criteria met
- 2026-06-15T13:01:37Z – claude:sonnet:reviewer:reviewer – shell_pid=2764 – Done override: Squash merge ee11ba4 manually committed to master after kitty-specs conflict resolution
