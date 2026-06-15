# Implementation Plan: Service Debug Output Mode

**Branch**: `master` | **Date**: 2026-06-15 | **Spec**: [spec.md](spec.md)
**Mission**: `service-debug-output-mode-01KV5C88`
**Merge target**: `master`

---

## Summary

Add a `--debug` flag that implies `--verbose` and additionally fires service-level diagnostic callbacks from `MediaFileEnumerator` at three points: (1) each candidate root path probed and its found/not-found status, (2) each directory entered during the dynamic DCIM discovery walk, and (3) each raw filepath returned by the device before extension filtering. The callback pattern mirrors the existing `onProgress` design in `FileImporter` — the service stays output-agnostic; the command layer owns rendering.

---

## Technical Context

**Language/Version**: C# / .NET 10 (net10.0-windows)
**Primary Dependencies**: System.CommandLine 2.0.0-beta4, Spectre.Console, MediaDevices 1.10.1
**Storage**: N/A
**Testing**: No automated test framework currently present
**Target Platform**: Windows (win-x64 self-contained single-file executable)
**Performance Goals**: < 2% overhead from debug flag (NFR-002)
**Constraints**: Service layer must not call console directly (C-004); debug must not alter import logic (C-001)
**Scale/Scope**: Single-user CLI

---

## Charter Check

No charter file found — section skipped.

---

## Project Structure

### Documentation (this feature)

```
kitty-specs/service-debug-output-mode-01KV5C88/
├── plan.md              ← this file
├── research.md          ← Phase 0 output
├── quickstart.md        ← Phase 1 output
└── tasks.md             ← Phase 2 output (/spec-kitty.tasks — not yet created)
```

### Source Code (affected files only)

```
src/IPhoneImporter/
├── Program.cs                              ← add --debug option; pass to ExecuteAsync
├── Commands/
│   └── ImportCommand.cs                    ← add bool debug param; force verbose; wire onDebug callback
└── Services/
    ├── IMediaFileEnumerator.cs             ← add Action<string>? onDebug parameter
    └── MediaFileEnumerator.cs              ← fire onDebug at root probe, discovery walk, raw file
```

No other files require changes.

---

## Architecture Decision

### Callback pattern (mirrors `onProgress` in `FileImporter`)

`IMediaFileEnumerator.EnumerateFiles` gains an optional `onDebug` parameter:

```
IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
```

The service fires `onDebug?.Invoke(message)` at diagnostic points. The default `null` means no debug output — existing callers compile unchanged.

`ImportCommand` constructs the callback when `--debug` is active and passes it to the enumerator:

```
Action<string>? debugCallback = debug
    ? msg => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(msg)}[/]")
    : null;

var files = ... _enumerator.EnumerateFiles(adapter, onDebug: debugCallback) ...
```

**Why callback and not direct console in the service:**
- Consistent with C-004 and the existing `onProgress` precedent in `FileImporter`
- Service stays testable and output-agnostic
- The command layer owns all Spectre.Console rendering decisions

### `--debug` implies `--verbose`

In `ImportCommand.ExecuteAsync`, before the scan branch:

```csharp
if (debug) verbose = true;
```

This reuses the existing verbose scan/import branching without modification.

### Three debug event sites in `MediaFileEnumerator`

| Site | Method | Message format |
|------|--------|----------------|
| Root probe | `ResolveRoots` | `DEBUG ROOT  {path}  [found\|not found]` |
| Dynamic discovery fallback | `ResolveRoots` | `DEBUG DISCOVER  starting walk from \` |
| Directory visited in walk | `DiscoverDcim` | `DEBUG WALK  {path}` |
| Raw filepath before filter | `EnumerateFiles` | `DEBUG FILE  {filePath}` |

The `onDebug` callback must be threaded from `EnumerateFiles` → `ResolveRoots` → `DiscoverDcim` as an additional parameter.

---

## Phase 0: Research

No unresolved unknowns. See `research.md` for confirmation of key decisions.

---

## Phase 1: Design

### `IMediaFileEnumerator.cs`

```csharp
public interface IMediaFileEnumerator
{
    IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null);
}
```

The default `null` value makes this a non-breaking change: all existing call sites compile without modification.

### `MediaFileEnumerator.cs` — signature and callback threading

```csharp
public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
{
    var roots = ResolveRoots(device, onDebug);
    foreach (var root in roots)
    {
        foreach (var filePath in device.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            onDebug?.Invoke($"DEBUG FILE  {filePath}");   // raw, before filter

            var ext = Path.GetExtension(filePath);
            if (!PhotoVideoExtensions.Contains(ext))
                continue;
            ...
        }
    }
}
```

### `MediaFileEnumerator.cs` — `ResolveRoots`

```csharp
private static List<string> ResolveRoots(IMediaDeviceAdapter device, Action<string>? onDebug)
{
    var known = new List<string>();
    foreach (var folder in KnownRootFolders)
    {
        var exists = device.DirectoryExists(folder);
        onDebug?.Invoke($"DEBUG ROOT  {folder}  [{(exists ? "found" : "not found")}]");
        if (exists) known.Add(folder);
    }
    if (known.Count > 0) return known;

    onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
    var discovered = new List<string>();
    DiscoverDcim(device, @"\", 0, discovered, onDebug);
    return discovered;
}
```

### `MediaFileEnumerator.cs` — `DiscoverDcim`

```csharp
private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth,
    List<string> found, Action<string>? onDebug)
{
    if (depth > 3) return;

    IEnumerable<string> children;
    try { children = device.EnumerateDirectories(path); }
    catch { return; }

    foreach (var child in children)
    {
        onDebug?.Invoke($"DEBUG WALK  {child}");
        var name = Path.GetFileName(child);
        if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
            found.Add(child);
        else
            DiscoverDcim(device, child, depth + 1, found, onDebug);
    }
}
```

### `Program.cs`

```csharp
var debugOption = new Option<bool>(
    name: "--debug",
    description: "Print service-level diagnostics (implies --verbose)",
    getDefaultValue: () => false);

// add to rootCommand, SetHandler, and pass to ExecuteAsync
```

### `ImportCommand.ExecuteAsync`

```csharp
public async Task<int> ExecuteAsync(string outputFolder, bool dryRun,
    bool verbose = false, bool debug = false)
{
    if (debug) verbose = true;

    Action<string>? debugCallback = debug
        ? msg => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(msg)}[/]")
        : null;

    // scan phase:
    List<MediaFile> files;
    if (verbose)
    {
        files = [];
        foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback))
        {
            AnsiConsole.MarkupLine($"[grey]SCAN[/]  {Markup.Escape(file.DevicePath)}");
            files.Add(file);
        }
    }
    else
    {
        files = _enumerator.EnumerateFiles(adapter).ToList();
    }
    ...
}
```

Note: when `debug` is true, `verbose` is also true, so the scan always uses the `foreach` branch. The `debugCallback` is passed into `EnumerateFiles` regardless of whether it is null — the service fires events before the extension filter, so `DEBUG FILE` lines appear even for non-photo files; the `SCAN` lines appear only for files that pass the filter (those yielded as `MediaFile`).

---

## Complexity Tracking

No charter violations.
