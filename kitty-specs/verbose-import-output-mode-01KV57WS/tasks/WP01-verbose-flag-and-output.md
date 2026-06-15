---
work_package_id: WP01
title: Verbose Flag and Output
dependencies: []
requirement_refs:
- FR-001
- FR-002
- FR-003
- FR-004
- FR-005
- FR-006
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-verbose-import-output-mode-01KV57WS
base_commit: da6a2155dfce04871bdedf8e524662866b5c174c
created_at: '2026-06-15T09:10:28.218289+00:00'
subtasks:
- T001
- T002
- T003
- T004
shell_pid: "18552"
agent: "claude:sonnet:reviewer:reviewer"
history:
- date: '2026-06-15'
  event: created
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Program.cs
- src/IPhoneImporter/Commands/ImportCommand.cs
tags: []
---

# WP01 — Verbose Flag and Output

## Branch Strategy

- **Planning/base branch**: `master`
- **Merge target**: `master`
- Execution worktrees are allocated per computed lane from `lanes.json`.
  Do not branch manually; the runtime resolves the correct workspace.

## Objective

Implement the `--verbose` / `-v` flag for the import command. When active:

1. **Scan phase** — each discovered file's device path is printed to stdout in real time as it is found.
2. **Import phase** — the animated Spectre.Console progress bar is suppressed; instead each file prints `<device-path> → <destination-path>` as it is copied (or would be copied, in dry-run mode).

When `--verbose` is not supplied, all existing output behaviour is unchanged (progress bar, summary, warnings).

## Context

### Codebase snapshot

```
src/IPhoneImporter/
├── Program.cs                      ← top-level command wiring (System.CommandLine)
└── Commands/
    └── ImportCommand.cs            ← orchestrates scan + import, owns output
```

Relevant services (read-only for this WP — do not modify):
- `Services/MediaFileEnumerator.cs` — yields `MediaFile` objects; called by `ImportCommand`
- `Services/FileImporter.cs` — calls `onProgress(file, cur, total)` for each copied file (also for dry-run copies)

### Key facts from the plan

- `ImportCommand.ExecuteAsync` already receives `dryRun`; verbose is a parallel flag.
- The destination path formula is `Path.Combine(outputFolder, file.FileName)` — identical to what `FileImporter` uses internally.
- `FileImporter` calls `onProgress` in the dry-run branch (line 38 of the current source), so verbose import lines appear correctly when both `--verbose` and `--dry-run` are active.
- Spectre.Console's live-progress renderer conflicts with interleaved `MarkupLine` calls. The chosen solution (user-confirmed) is to **suppress the progress bar entirely** when verbose is active — per-file lines serve as the progress signal.
- All device paths and destination paths must be wrapped with `Markup.Escape` before passing to `AnsiConsole.MarkupLine` to guard against Spectre treating `[` / `]` in filenames as markup tags.

---

## Subtask T001 — Declare `--verbose` / `-v` option in `Program.cs`

**Purpose**: Register the new flag with System.CommandLine so it is parsed from the command line and validated.

**Steps**:

1. Open `src/IPhoneImporter/Program.cs`.

2. After the existing `dryRunOption` declaration, add:

   ```csharp
   var verboseOption = new Option<bool>(
       aliases: ["--verbose", "-v"],
       description: "Print each file's device path during scan and source→destination path during import",
       getDefaultValue: () => false);
   ```

3. Add `verboseOption` to `rootCommand`:

   ```csharp
   var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
   {
       outputOption,
       dryRunOption,
       resetOption,
       verboseOption      // ← add this
   };
   ```

4. Update `rootCommand.SetHandler` to receive and forward `verbose`:

   ```csharp
   rootCommand.SetHandler(async (output, dryRun, reset, verbose) =>
   {
       // ... existing service composition ...

       var importCmd = new ImportCommand(deviceService, enumerator, importer, historyService);
       Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose));  // ← pass verbose

   }, outputOption, dryRunOption, resetOption, verboseOption);
   ```

**Files**: `src/IPhoneImporter/Program.cs`

**Validation**:
- [ ] `dotnet build` succeeds after this change alone (before T002 exists, `ExecuteAsync` still has its old signature — add `verbose` as a defaulted parameter in T002 first if needed)

---

## Subtask T002 — Add `bool verbose` parameter to `ImportCommand.ExecuteAsync`

**Purpose**: Accept the flag at the command layer so the remaining subtasks can branch on it.

**Steps**:

1. Open `src/IPhoneImporter/Commands/ImportCommand.cs`.

2. Change the method signature:

   ```csharp
   // Before
   public async Task<int> ExecuteAsync(string outputFolder, bool dryRun)

   // After
   public async Task<int> ExecuteAsync(string outputFolder, bool dryRun, bool verbose = false)
   ```

   The default value ensures any existing callers (e.g. tests) remain valid without changes.

**Files**: `src/IPhoneImporter/Commands/ImportCommand.cs`

**Validation**:
- [ ] `dotnet build` succeeds with both T001 and T002 applied

---

## Subtask T003 — Verbose scan phase

**Purpose**: When `--verbose` is active, print each discovered file's device path as it is found during scanning. When not active, behaviour is identical to before.

**Steps**:

1. In `ImportCommand.ExecuteAsync`, locate the existing scan line:

   ```csharp
   var files = _enumerator.EnumerateFiles(adapter).ToList();
   ```

2. Replace it with a branch:

   ```csharp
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

3. Ensure `Spectre.Console` is in scope (it already is via the existing `using Spectre.Console;`).

**Format note**: `[grey]SCAN[/]  {path}` — two spaces after `SCAN` to visually align with the import-phase `[grey]` prefix.

**Files**: `src/IPhoneImporter/Commands/ImportCommand.cs`

**Validation**:
- [ ] With `--verbose`: scan output appears one line per file before the "Found N files" summary line
- [ ] Without `--verbose`: no scan lines; "Found N files" appears as before
- [ ] Build succeeds

---

## Subtask T004 — Verbose import phase

**Purpose**: When `--verbose` is active, suppress the animated progress bar and instead print `<device-path> → <destination-path>` for each file processed. When not active, the existing progress bar is unchanged.

**Steps**:

1. In `ImportCommand.ExecuteAsync`, locate the import block — the `await AnsiConsole.Progress()...StartAsync(...)` call.

2. Wrap the entire block in an `if (verbose) ... else ...`:

   ```csharp
   Models.ImportResult result = null!;

   if (verbose)
   {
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
   }
   else
   {
       await AnsiConsole.Progress()
           // ... existing progress block — no changes inside ...
           .StartAsync(async ctx =>
           {
               var task = ctx.AddTask("[green]Importing[/]", maxValue: newCount);
               result = await Task.Run(() =>
                   _importer.Import(
                       files,
                       outputFolder,
                       adapter,
                       dryRun,
                       onProgress: (file, cur, total) =>
                       {
                           task.Increment(1);
                       }));
           });
   }
   ```

3. `Markup.Escape` is required on **both** `file.DevicePath` and `dest` — iPhone filenames and Windows paths can legitimately contain `[` or `]`.

4. The dry-run + verbose path: `FileImporter` already calls `onProgress` in its dry-run branch (skipped files do **not** call `onProgress`), so verbose import lines appear for would-be-copied files and are silent for skipped ones — matching FR-006 with no extra logic needed.

**Files**: `src/IPhoneImporter/Commands/ImportCommand.cs`

**Validation**:
- [ ] `--verbose` (real run): progress bar absent; one `{src} → {dest}` line per copied file; skipped files silent; final summary still printed
- [ ] `--verbose --dry-run`: lines appear with `DRY RUN` prefix; no files written; summary shows "would copy"
- [ ] Without `--verbose`: progress bar renders as before; no per-file lines
- [ ] Path with brackets (e.g. `IMG_[HDR]_001.HEIC`) does not throw a Spectre.Console `MarkupException`
- [ ] `dotnet build` succeeds

---

## Definition of Done

- [ ] `dotnet build src/IPhoneImporter/IPhoneImporter.csproj` succeeds with 0 warnings, 0 errors
- [ ] `--verbose` flag accepted; `-v` short alias works
- [ ] Scan phase: per-file `SCAN  {devicePath}` lines appear when verbose, absent when not
- [ ] Import phase: per-file `{src} → {dest}` lines appear when verbose; progress bar appears when not
- [ ] `--verbose --dry-run` combination works; `DRY RUN` prefix visible on import lines
- [ ] Final summary line (copied / failed / skipped / elapsed) present in all cases
- [ ] No `Markup.Escape` omissions on user-supplied path strings

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Spectre markup exception on brackets in filenames | Medium | `Markup.Escape` on all paths (T004 step 3) |
| Destination path diverges from `FileImporter` internal formula | Low | Both use `Path.Combine(outputFolder, file.FileName)` — note in research.md if formula ever changes |
| Verbose lines interleave badly with Spectre live rendering | Mitigated by design | Progress bar fully suppressed when verbose (option B) |

## Reviewer Guidance

- Confirm `Markup.Escape` is applied to **both** device path and destination path in T004.
- Confirm the `else` branch in the import phase is the **unchanged** original progress block — no logic was altered.
- Confirm skipped files produce no import-phase verbose line (verify by checking `FileImporter.cs` — `onProgress` is not called for skipped items).
- Confirm `--verbose` is wired through `SetHandler` with the correct binding order in `Program.cs`.

## Implementation Command

```bash
spec-kitty agent action implement WP01 --agent <name>
```

## Activity Log

- 2026-06-15T09:10:30Z – claude:sonnet:implementer:implementer – shell_pid=14560 – Assigned agent via action command
- 2026-06-15T09:19:35Z – claude:sonnet:implementer:implementer – shell_pid=14560 – All subtasks implemented and build passes
- 2026-06-15T09:19:55Z – claude:sonnet:reviewer:reviewer – shell_pid=18552 – Started review via action command
- 2026-06-15T09:27:34Z – claude:sonnet:reviewer:reviewer – shell_pid=18552 – review_result: changes_requested — out-of-scope changes in csproj, IMediaDeviceAdapter, MediaDeviceAdapter must be reverted
- 2026-06-15T09:38:08Z – claude:sonnet:reviewer:reviewer – shell_pid=18552 – Arbiter decision (cycle 1): Approved. All FR-001 through FR-006 are satisfied and build passes. The three flagged out-of-scope changes (csproj target/package versions, EnumerateDirectories on IMediaDeviceAdapter/MediaDeviceAdapter, (long) cast on GetFileInfo) are pre-existing uncommitted bug fixes from before the mission was created — they were absent from the worktree baseline and had to be included for the build to succeed. They do not introduce new features or alter the verbose behaviour.
- 2026-06-15T11:49:08Z – claude:sonnet:reviewer:reviewer – shell_pid=18552 – Done override: Squash merge already applied to master as commit 121cd7a; lane branch removed post-merge
