# Implementation Plan: iPhone Media Directory Detection Fix

**Branch**: `master` | **Date**: 2026-06-15 | **Spec**: [spec.md](spec.md)
**Mission**: `iphone-media-directory-detection-01KV5FJS`
**Merge target**: `master`

---

## Summary

Fix `MediaFileEnumerator` so it correctly locates media files on iPhones. Two changes to a single file:

1. **`KnownRootFolders`** — already updated in commit `3ac2b38`. Replaces `\Internal Storage\DCIM` and `\Internal Storage\Videos` with `\Internal Storage`. Addresses FR-001 through FR-004.

2. **`DiscoverDcim` → `DiscoverMediaRoots`** — rename and expand the dynamic fallback to also find directories named `Internal Storage` (in addition to `DCIM`). Addresses FR-005 (edge case: `\Internal Storage` nested under a device-label prefix).

---

## Technical Context

**Language/Version**: C# / .NET 10 (net10.0-windows)
**Primary Dependencies**: MediaDevices 1.10.1, System.CommandLine 2.0.0-beta4, Spectre.Console
**Storage**: N/A
**Testing**: No automated test framework present
**Target Platform**: Windows (win-x64 self-contained single-file executable)
**Performance Goals**: < 100 ms overhead from updated directory logic for ≤ 50 subdirectories (NFR-001)
**Constraints**: Service must remain output-agnostic via callback (C-001); no interface changes (C-002); changes confined to `MediaFileEnumerator.cs` (C-003)
**Scale/Scope**: Single-user CLI, single connected device

---

## Charter Check

No charter file found — section skipped.

---

## Project Structure

### Documentation (this feature)

```
kitty-specs/iphone-media-directory-detection-01KV5FJS/
├── plan.md              ← this file
├── research.md          ← Phase 0 output
├── quickstart.md        ← Phase 1 output
└── tasks.md             ← Phase 2 output (not yet created)
```

### Source Code (single affected file)

```
src/IPhoneImporter/Services/
└── MediaFileEnumerator.cs    ← only file changed
```

No other files require changes.

---

## Architecture Decision

### Change 1 — `KnownRootFolders` (already applied in `3ac2b38`)

```csharp
// Before (wrong — DCIM and Videos subdirs do not exist on iPhone)
private static readonly string[] KnownRootFolders =
[
    @"\Internal Storage\DCIM",
    @"\Internal Storage\Videos",
    @"\Phone\DCIM"
];

// After (correct)
private static readonly string[] KnownRootFolders =
[
    @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs directly here
    @"\Phone\DCIM"          // Android
];
```

`\Internal Storage` is the correct MTP root for iPhones. The existing `AllDirectories`
recursion in `EnumerateFiles` automatically reaches all `yyyyMM_x` subdirectories without
any additional pattern matching.

### Change 2 — `DiscoverDcim` → `DiscoverMediaRoots`

The current fallback walks the device tree looking for directories named `DCIM`. On iPhones
where `\Internal Storage` is nested under a device-label prefix (e.g., `\Apple iPhone\Internal Storage`),
the known-path check fails and the fallback is invoked — but it returns nothing because there
is no directory named `DCIM`.

Fix: rename to `DiscoverMediaRoots` and expand the name check to include `Internal Storage`:

```csharp
// Before
private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth,
    List<string> found, Action<string>? onDebug)
{
    ...
    var name = Path.GetFileName(child);
    if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
        found.Add(child);
    else
        DiscoverDcim(device, child, depth + 1, found, onDebug);
}

// After
private static void DiscoverMediaRoots(IMediaDeviceAdapter device, string path, int depth,
    List<string> found, Action<string>? onDebug)
{
    ...
    var name = Path.GetFileName(child);
    if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "Internal Storage", StringComparison.OrdinalIgnoreCase))
        found.Add(child);
    else
        DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
}
```

Update the call site in `ResolveRoots` and its comment:

```csharp
// Before
// Known paths missed — walk up to 3 levels from root to find DCIM folders.
...
DiscoverDcim(device, @"\", 0, discovered, onDebug);

// After
// Known paths missed — walk up to 3 levels to find media storage roots (DCIM or Internal Storage).
...
DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);
```

---

## Phase 0: Research

No unresolved unknowns. See [research.md](research.md).

---

## Phase 1: Design

### Complete target state of `MediaFileEnumerator.cs`

```csharp
private static readonly string[] KnownRootFolders =
[
    @"\Internal Storage",      // iPhone: photos under yyyyMM_x subdirs
    @"\Phone\DCIM"             // Android
];

public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
{
    // unchanged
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

    // Known paths missed — walk up to 3 levels to find media storage roots (DCIM or Internal Storage).
    onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
    var discovered = new List<string>();
    DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);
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
```

### What does NOT change

- `EnumerateFiles` — `AllDirectories` recursion already handles `yyyyMM_x` subdirectories
- `IMediaFileEnumerator` interface — no change (C-002)
- `ImportCommand`, `Program.cs`, `MediaDeviceAdapter` — no change (C-003)

---

## Complexity Tracking

No charter violations. Single file, ~10 line diff.
