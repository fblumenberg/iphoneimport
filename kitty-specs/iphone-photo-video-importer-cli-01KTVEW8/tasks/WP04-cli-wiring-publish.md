---
work_package_id: WP04
title: CLI Wiring, Progress & Publish
dependencies:
- WP02
- WP03
requirement_refs:
- FR-004
- FR-005
- FR-009
- FR-010
- FR-011
- FR-012
- FR-013
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
subtasks:
- T015
- T016
- T017
- T018
- T019
- T020
agent: "claude:sonnet:reviewer:reviewer"
shell_pid: "15048"
history:
- date: '2026-06-11'
  event: Created
authoritative_surface: src/IPhoneImporter/Commands/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Program.cs
- src/IPhoneImporter/Commands/**
tags: []
---

# WP04 — CLI Wiring, Progress & Publish

## Branch Strategy

- **Planning base**: `master`
- **Merge target**: `master`
- Depends on WP02 and WP03. This is the integration WP — all services come together here. Run `spec-kitty agent action implement WP04 --agent <name>` to enter the correct workspace (rebased on both WP02 and WP03).

## Objective

Wire all services into a runnable CLI: `System.CommandLine` handles argument parsing; `ImportCommand` orchestrates the full import flow with `Spectre.Console` progress display; `ResetCommand` clears history. Exit codes map cleanly to the three outcome states. Publish config enables a single self-contained Windows executable.

## Context

- **CLI shape**:
  ```
  iphoneimport --output <path> [--dry-run]   # import command (default)
  iphoneimport --reset                        # reset history
  ```
- **Exit codes**: 0 = clean success, 1 = fatal error (device or folder), 2 = partial failure (≥1 file failed)
- **Progress format** (Spectre.Console `ProgressTask`):
  ```
  Scanning iPhone...
  Found 150 files (120 new, 30 already imported)

  [  1/120] IMG_0001.JPG (3.2 MB)
  [  2/120] IMG_0002.MOV (45.1 MB)
  WARN: Failed to import IMG_0042.JPG — device reported an error. Skipping.
  ...

  Done. 119 copied, 1 failed, 30 skipped. Elapsed: 2m 14s
  ```
- **DI pattern**: Instantiate services in `Program.cs` manually (no DI container needed for a small CLI). Pass dependencies through constructors.

---

## Subtask T015 — Wire CLI with System.CommandLine

**Purpose**: Define the root command with all options and route to the correct handler based on the combination of flags provided.

**File**: `src/IPhoneImporter/Program.cs`

**Design**:
- One `RootCommand` with three options:
  - `--output` / `-o` (`DirectoryInfo`, required for import, optional for reset)
  - `--dry-run` (`bool`, flag, default false)
  - `--reset` (`bool`, flag, default false)
- Route logic: if `--reset` is set → `ResetCommand`; else → `ImportCommand` (requires `--output`)
- Use `System.CommandLine`'s `SetHandler` for the root command

**Implementation**:
```csharp
using System.CommandLine;
using IPhoneImporter.Commands;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Services;

var outputOption = new Option<DirectoryInfo?>(
    aliases: ["--output", "-o"],
    description: "Output folder for imported files");

var dryRunOption = new Option<bool>(
    name: "--dry-run",
    description: "List files that would be imported without copying them",
    getDefaultValue: () => false);

var resetOption = new Option<bool>(
    name: "--reset",
    description: "Clear import history (next run will re-import all files)",
    getDefaultValue: () => false);

var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
{
    outputOption,
    dryRunOption,
    resetOption
};

rootCommand.SetHandler(async (output, dryRun, reset) =>
{
    // Compose services
    var repo = new HistoryRepository();
    var historyService = new ImportHistoryService(repo);
    var deviceService = new DeviceService();
    var enumerator = new MediaFileEnumerator();
    var importer = new FileImporter(historyService);

    if (reset)
    {
        var cmd = new ResetCommand(repo);
        Environment.Exit(cmd.Execute());
        return;
    }

    if (output is null)
    {
        Console.Error.WriteLine("Error: --output is required for import.");
        Environment.Exit(1);
        return;
    }

    var cmd2 = new ImportCommand(deviceService, enumerator, importer, historyService);
    Environment.Exit(await cmd2.ExecuteAsync(output.FullName, dryRun));

}, outputOption, dryRunOption, resetOption);

return await rootCommand.InvokeAsync(args);
```

**Notes**:
- `Environment.Exit()` is called explicitly to propagate the exit code through `System.CommandLine`'s async pipeline. An alternative is returning the int directly from `InvokeAsync`; use whichever pattern the installed `System.CommandLine` version supports cleanly.
- `DirectoryInfo?` is nullable so `--reset` works without `--output`.

**Validation**:
- [ ] `iphoneimport --help` lists all three options with descriptions
- [ ] Running without `--output` and without `--reset` prints an error and exits 1

---

## Subtask T016 — Implement ImportCommand

**Purpose**: The main execution path — detect device, enumerate files, filter new ones, copy them, display progress, and return the appropriate exit code.

**File**: `src/IPhoneImporter/Commands/ImportCommand.cs`

```csharp
namespace IPhoneImporter.Commands;

using IPhoneImporter.Exceptions;
using IPhoneImporter.Services;
using Spectre.Console;

public sealed class ImportCommand
{
    private readonly IDeviceService _deviceService;
    private readonly IMediaFileEnumerator _enumerator;
    private readonly IFileImporter _importer;
    private readonly IImportHistoryService _history;

    public ImportCommand(
        IDeviceService deviceService,
        IMediaFileEnumerator enumerator,
        IFileImporter importer,
        IImportHistoryService history)
    {
        _deviceService = deviceService;
        _enumerator = enumerator;
        _importer = importer;
        _history = history;
    }

    public async Task<int> ExecuteAsync(string outputFolder, bool dryRun)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        AnsiConsole.MarkupLine("[grey]Scanning iPhone...[/]");

        // Step 1: Connect to device (fatal if fails)
        MediaDevices.MediaDevice? device = null;
        try
        {
            device = _deviceService.Connect();
        }
        catch (DeviceNotFoundException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            return 1;
        }
        catch (DeviceAccessDeniedException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            return 1;
        }

        using (device)
        {
            // Step 2: Enumerate files
            var files = _enumerator.EnumerateFiles(device).ToList();
            int newCount = files.Count(f => !_history.IsAlreadyImported(f));
            int skipCount = files.Count - newCount;

            AnsiConsole.MarkupLine(
                $"Found [bold]{files.Count}[/] files ([green]{newCount} new[/], [grey]{skipCount} already imported[/])");

            if (newCount == 0 && !dryRun)
            {
                AnsiConsole.MarkupLine("[grey]Nothing to import.[/]");
                return 0;
            }

            // Step 3: Import with progress
            Models.ImportResult result = null!;
            int current = 0;

            AnsiConsole.Progress()
                .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn())
                .Start(ctx =>
                {
                    var task = ctx.AddTask("Importing", maxValue: newCount);

                    result = _importer.Import(
                        files,
                        outputFolder,
                        device,
                        dryRun,
                        onProgress: (file, cur, total) =>
                        {
                            task.Increment(1);
                            // Emit inline warning for failures
                        });

                    // Emit failures after progress completes
                });

            foreach (var (fileName, reason) in result.Failures)
                AnsiConsole.MarkupLine($"[yellow]WARN:[/] Failed to import {fileName} — {reason}. Skipping.");

            // Step 4: Summary
            stopwatch.Stop();
            var elapsed = FormatElapsed(stopwatch.Elapsed);
            var action = dryRun ? "would copy" : "copied";
            AnsiConsole.MarkupLine(
                $"\nDone. [green]{result.Copied} {action}[/], " +
                $"[red]{result.Failed} failed[/], " +
                $"[grey]{result.Skipped} skipped[/]. " +
                $"Elapsed: {elapsed}");

            return result.Failed > 0 ? 2 : 0;
        }
    }

    private static string FormatElapsed(TimeSpan t) =>
        t.TotalMinutes >= 1
            ? $"{(int)t.TotalMinutes}m {t.Seconds}s"
            : $"{t.Seconds}s";
}
```

**Notes**:
- `Spectre.Console.AnsiConsole.Progress()` renders a live progress bar; it cannot be used inside an `async` context with `await` — use `Start()` (sync) or `StartAsync()` (async). Use `StartAsync()` if needed.
- WARN lines for failures are emitted after the progress bar completes to avoid interleaving with the bar rendering.
- `using (device)` ensures `MediaDevice.Dispose()` is called even if an exception occurs post-connect.
- `dryRun` output reads "would copy" instead of "copied" in the summary.

**Validation**:
- [ ] Progress bar renders during import (visual verification)
- [ ] WARN lines appear for failed files after the bar
- [ ] Summary line is printed after every run
- [ ] Returns 0 when no failures; 2 when ≥1 failure

---

## Subtask T017 — Implement ResetCommand

**Purpose**: Clear the import history so the next run treats all device files as new (FR-013).

**File**: `src/IPhoneImporter/Commands/ResetCommand.cs`

```csharp
namespace IPhoneImporter.Commands;

using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using Spectre.Console;

public sealed class ResetCommand
{
    private readonly IHistoryRepository _repo;

    public ResetCommand(IHistoryRepository repo) => _repo = repo;

    public int Execute()
    {
        _repo.Save(new ImportHistory());  // overwrite with empty history
        AnsiConsole.MarkupLine("[green]Import history cleared.[/] Next run will re-import all files.");
        return 0;
    }
}
```

**Notes**:
- Saving an empty `ImportHistory` is simpler and safer than deleting the file — it leaves the schema version intact and avoids race conditions with OS file locking.
- No confirmation prompt is added (out of scope per spec).

**Validation**:
- [ ] Running `iphoneimport --reset` prints the confirmation line
- [ ] A subsequent import run with the same device copies all files again

---

## Subtask T018 — Add Spectre.Console Progress Display and Colored Output

**Purpose**: Polish the terminal output so warnings, errors, and the summary are color-coded and easy to scan.

**Color scheme** (adjust to taste, keep consistent):
- `[red]Error:[/]` — fatal errors (device not found, access denied)
- `[yellow]WARN:[/]` — per-file failures
- `[green]...[/]` — success counts, confirmation messages
- `[grey]...[/]` — informational / already-skipped counts

**Integration points** (already wired in T016 and T017 above):
- `ImportCommand.ExecuteAsync()` — progress bar, per-file warn lines, summary
- `ResetCommand.Execute()` — green confirmation

**Additional output rules**:
- `--dry-run` header: print `[cyan]DRY RUN:[/] No files will be copied.` before the file list
- Empty library: `[grey]Nothing to import.[/]`
- Progress bar increments once per successfully copied or dry-run file (not for skipped/failed)

**Validation**:
- [ ] Running with `--dry-run` shows `DRY RUN:` header
- [ ] WARN lines are yellow
- [ ] Error lines are red
- [ ] Summary line is color-coded

---

## Subtask T019 — Implement Exit Codes

**Purpose**: Ensure the process exits with the documented codes so scripted callers can detect partial failures (FR-011).

**Exit code table**:

| Code | Condition | Example |
|------|-----------|---------|
| 0 | All eligible files copied, or nothing new to import | Normal run |
| 0 | Reset completed | `--reset` |
| 1 | Fatal error before import begins | Device not found, access denied, output folder not writable |
| 2 | Import completed but ≥1 file failed | `result.Failed > 0` |

**Implementation** (already embedded in T015–T017 above):
- `ImportCommand.ExecuteAsync()` returns `2` when `result.Failed > 0`, else `0`
- `ImportCommand.ExecuteAsync()` returns `1` on `DeviceNotFoundException` or `DeviceAccessDeniedException`
- `ResetCommand.Execute()` returns `0`
- `Program.cs` passes the returned int to `Environment.Exit()`

**Additional fatal error case**: If `Directory.CreateDirectory(outputFolder)` throws (e.g. invalid path, permission denied), catch `IOException`/`UnauthorizedAccessException` in `ImportCommand.ExecuteAsync()`, print `[red]Error:[/] Cannot create output folder: {ex.Message}`, and return `1`.

**Validation**:
- [ ] `echo $LASTEXITCODE` (PowerShell) or `%ERRORLEVEL%` (cmd) is `0` after a clean import
- [ ] `$LASTEXITCODE` is `1` when run with no iPhone connected
- [ ] `$LASTEXITCODE` is `2` when at least one file fails (simulate with a corrupt/locked test file)

---

## Subtask T020 — Configure Self-Contained Single-File Publish

**Purpose**: Enable `dotnet publish` to produce a single `iphoneimport.exe` with no runtime dependency (C-005).

**Changes to `src/IPhoneImporter/IPhoneImporter.csproj`**:
```xml
<PropertyGroup>
  <!-- existing properties ... -->
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
  <!-- Trim only if compatible with MediaDevices (verify) -->
  <!-- <PublishTrimmed>true</PublishTrimmed> -->
</PropertyGroup>
```

**Publish command** (document in `quickstart.md`):
```powershell
dotnet publish src/IPhoneImporter/IPhoneImporter.csproj `
  -c Release `
  -o publish/
```

**Notes**:
- `PublishTrimmed` is commented out by default — `MediaDevices` uses COM reflection which may not survive trimming. Leave disabled unless tested.
- `EnableCompressionInSingleFile` reduces `.exe` size by ~30% at the cost of slightly slower cold start (acceptable).
- The `win-x64` RID means the exe only runs on 64-bit Windows — acceptable per C-001.

**Update `quickstart.md`** (already at `kitty-specs/.../quickstart.md`): verify the publish command in the Quickstart matches the final `.csproj` configuration. No other changes needed.

**Validation**:
- [ ] `dotnet publish` produces a single `iphoneimport.exe` in `publish/`
- [ ] The exe runs on a clean Windows 11 machine with no .NET runtime installed
- [ ] `iphoneimport --help` works from the published exe

---

## Definition of Done

- [ ] `iphoneimport --help` shows all options with descriptions (FR-004)
- [ ] `iphoneimport --output <path>` runs a full import and prints progress + summary (FR-009, FR-010)
- [ ] `iphoneimport --output <path> --dry-run` lists new files without copying (FR-012)
- [ ] `iphoneimport --reset` clears history and confirms (FR-013)
- [ ] Exit code is 0, 1, or 2 as per FR-011
- [ ] `dotnet publish` produces a single `iphoneimport.exe` (C-005)
- [ ] Progress bar renders during import; WARN lines appear for failures in yellow

## Risks

- `Spectre.Console.Progress()` and `System.CommandLine`'s async handler may interact awkwardly — test early. Use `AnsiConsole.Progress().StartAsync()` if needed.
- `PublishSingleFile` with `MediaDevices` COM interop: the exe may need a `runtimeconfig.json` or may fail at startup if COM registration is missing. Test on a clean machine.
- `System.CommandLine` prerelease API surface can change between beta versions — pin the version in `.csproj`.

## Reviewer Guidance

End-to-end smoke test checklist:
1. Connect iPhone, run `iphoneimport --output C:\TestImport` — verify files are copied and history is written
2. Run again — verify 0 files copied, 0 failed, exit code 0
3. Run `--reset`, then run again — verify all files are re-imported
4. Simulate failure by unplugging USB mid-import — verify partial history is saved and next run retries the gap
5. Run with no device — verify exit code 1 and correct error message
6. Run `--dry-run` — verify no files on disk, exit code 0

## Activity Log

- 2026-06-11T14:39:18Z – claude:sonnet:implementer:implementer – shell_pid=3616 – Started implementation via action command
- 2026-06-11T14:41:55Z – claude:sonnet:implementer:implementer – shell_pid=3616 – WP04 complete: Program.cs, ImportCommand, ResetCommand, Spectre.Console progress, exit codes 0/1/2
- 2026-06-11T14:42:19Z – claude:sonnet:reviewer:reviewer – shell_pid=15048 – Started review via action command
- 2026-06-11T14:43:28Z – claude:sonnet:reviewer:reviewer – shell_pid=15048 – Review passed: Program.cs wires System.CommandLine with --output/-o (DirectoryInfo), --dry-run, --reset; ImportCommand correctly uses MediaDeviceAdapter, Spectre.Console progress bar via StartAsync, per-file yellow WARN lines, summary; exit codes 0/1/2 all correct; ResetCommand saves empty ImportHistory; csproj has RuntimeIdentifier=win-x64, PublishSingleFile=true, SelfContained=true; entry point returns await rootCommand.InvokeAsync(args) with Environment.Exit for code propagation.
- 2026-06-11T15:04:57Z – claude:sonnet:reviewer:reviewer – shell_pid=15048 – Post-merge state recording | Done override: Lane branch squash-merged to master in prior session; branch deleted
