# Implementation Plan: Verbose Import Output Mode

**Branch**: `master` | **Date**: 2026-06-15 | **Spec**: [spec.md](spec.md)
**Mission**: `verbose-import-output-mode-01KV57WS`
**Merge target**: `master`

---

## Summary

Add a `--verbose` / `-v` flag to the import command. When active, each discovered file's device path is printed during scanning, and each copied file's source → destination path is printed during import — replacing the Spectre.Console progress bar. The non-verbose path is unchanged. All changes are confined to `Program.cs` and `ImportCommand.cs`; no service-layer modifications required.

---

## Technical Context

**Language/Version**: C# / .NET 10 (net10.0-windows)
**Primary Dependencies**: System.CommandLine 2.0.0-beta4, Spectre.Console, MediaDevices 1.10.1
**Storage**: N/A (file copy operation; history in SQLite via `HistoryRepository`)
**Testing**: No automated test framework currently present in the project
**Target Platform**: Windows (win-x64 self-contained single-file executable)
**Performance Goals**: < 1% overhead from verbose flag (NFR-002)
**Constraints**: Verbose mode must not alter import logic, only output (C-001)
**Scale/Scope**: Single-user CLI; no concurrency concerns

---

## Charter Check

No charter file found at `.kittify/charter/charter.md` — section skipped.

---

## Project Structure

### Documentation (this feature)

```
kitty-specs/verbose-import-output-mode-01KV57WS/
├── plan.md              ← this file
├── research.md          ← Phase 0 output
├── quickstart.md        ← Phase 1 output
└── tasks.md             ← Phase 2 output (/spec-kitty.tasks — not yet created)
```

### Source Code (affected files only)

```
src/IPhoneImporter/
├── Program.cs                        ← add --verbose/-v option; pass to ExecuteAsync
└── Commands/
    └── ImportCommand.cs              ← add bool verbose param; branch scan/import output
```

No other files require changes.

---

## Architecture Decision

**Verbose output is handled entirely in `ImportCommand`** — the command layer already has access to everything needed:

| Phase | Current code | Verbose change |
|-------|-------------|----------------|
| Scan  | `_enumerator.EnumerateFiles(adapter).ToList()` — silent | Iterate with `foreach`, print `file.DevicePath` per file |
| Import | `AnsiConsole.Progress()` block with a progress bar | Skip progress block; `onProgress` callback prints `devicePath → destPath` |

The destination path formula (`Path.Combine(outputFolder, file.FileName)`) is already known to `ImportCommand`, so no new information needs to cross service boundaries.

**Why no service-layer changes:** `IMediaFileEnumerator`, `MediaFileEnumerator`, `IFileImporter`, and `FileImporter` are all output-agnostic today. Injecting a verbosity concern into them would violate single responsibility and add test surface for a purely presentational feature.

**Progress bar when verbose:** The progress bar is suppressed entirely (option B per user confirmation). The per-file lines are self-describing; a separate bar adds noise.

---

## Phase 0: Research

No unresolved unknowns. See `research.md` for confirmation of key decisions.

---

## Phase 1: Design

### `Program.cs` changes

Add a new `Option<bool>` for `--verbose` / `-v`:

```
var verboseOption = new Option<bool>(
    aliases: ["--verbose", "-v"],
    description: "Print each file path during scan and import",
    getDefaultValue: () => false);
```

Add to `rootCommand`. Bind to `SetHandler` and pass through to `importCmd.ExecuteAsync(output.FullName, dryRun, verbose)`.

### `ImportCommand.ExecuteAsync` signature

```
public async Task<int> ExecuteAsync(string outputFolder, bool dryRun, bool verbose = false)
```

### Scan phase branching

```
List<MediaFile> files;
if (verbose)
{
    files = [];
    foreach (var file in _enumerator.EnumerateFiles(adapter))
    {
        AnsiConsole.MarkupLine($"[grey]SCAN[/]  {Markup.Escape(file.DevicePath)}");
        files.Add(file);
    }
}
else
{
    files = _enumerator.EnumerateFiles(adapter).ToList();
}
```

### Import phase branching

When `verbose` is false — existing `AnsiConsole.Progress()` block, unchanged.

When `verbose` is true — replace progress block with a direct `Task.Run`:

```
result = await Task.Run(() =>
    _importer.Import(
        files,
        outputFolder,
        adapter,
        dryRun,
        onProgress: (file, cur, total) =>
        {
            var dest = Path.Combine(outputFolder, file.FileName);
            var prefix = dryRun ? "[cyan]DRY RUN[/] " : string.Empty;
            AnsiConsole.MarkupLine(
                $"{prefix}[grey]{Markup.Escape(file.DevicePath)}[/] → [green]{Markup.Escape(dest)}[/]");
        }));
```

`Markup.Escape` is used for device and destination paths to guard against Spectre.Console treating special characters (e.g. brackets in filenames) as markup.

### Dry-run + verbose

The `FileImporter` already calls `onProgress` in the dry-run path (line 38), so verbose import lines appear correctly with the `DRY RUN` prefix when both flags are set.

---

## Complexity Tracking

No charter violations.
