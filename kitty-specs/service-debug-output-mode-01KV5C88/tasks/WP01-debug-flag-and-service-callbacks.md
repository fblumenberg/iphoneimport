---
work_package_id: WP01
title: Debug Flag and Service Callbacks
dependencies: []
requirement_refs:
- FR-001
- FR-002
- FR-003
- FR-004
- FR-005
- FR-006
- FR-007
- FR-008
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-service-debug-output-mode-01KV5C88
base_commit: 9e8fead30bcc73e26263debb2c86781e84a95300
created_at: '2026-06-15T10:23:38.774563+00:00'
subtasks:
- T001
- T002
- T003
- T004
- T005
- T006
shell_pid: "1424"
agent: "claude:sonnet:reviewer:reviewer"
history:
- date: '2026-06-15'
  event: created
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Services/IMediaFileEnumerator.cs
- src/IPhoneImporter/Services/MediaFileEnumerator.cs
- src/IPhoneImporter/Program.cs
- src/IPhoneImporter/Commands/ImportCommand.cs
tags: []
---

# WP01 — Debug Flag and Service Callbacks

## Branch Strategy

- **Planning/base branch**: `master`
- **Merge target**: `master`
- Execution worktrees are allocated per computed lane from `lanes.json`.
  Do not branch manually; the runtime resolves the correct workspace.

## Objective

Implement the `--debug` flag end-to-end:

1. Extend `IMediaFileEnumerator.EnumerateFiles` with an optional `onDebug` callback.
2. Fire that callback at four diagnostic sites inside `MediaFileEnumerator`.
3. Register `--debug` in `Program.cs`.
4. In `ImportCommand`, force `verbose = true` when `debug` is active, construct the Spectre-rendering callback, and pass it to the enumerator.

When done, `iphoneimport import <folder> --debug` prints service-level diagnostics (root probes, directory walks, raw filepaths) alongside all verbose scan/import output.

## Context

### Affected files

```
src/IPhoneImporter/
├── Services/
│   ├── IMediaFileEnumerator.cs      ← T001: add onDebug parameter
│   └── MediaFileEnumerator.cs       ← T002–T004: implement callback sites
├── Program.cs                       ← T005: add --debug option
└── Commands/
    └── ImportCommand.cs             ← T006: add debug param, force verbose, wire callback
```

### Key facts from the plan

- `--debug` implies `--verbose`: a single `if (debug) verbose = true;` before the scan branch reuses all existing verbose logic unchanged.
- The callback pattern mirrors the existing `Action<MediaFile, int, int>? onProgress` in `FileImporter` — the service stays output-agnostic (C-004).
- The `onDebug` default is `null`; all existing `EnumerateFiles` call sites compile unchanged.
- `MediaFileEnumerator` is stateless (no fields). The callback is threaded as a method parameter through private helpers, not stored on the instance.
- `Markup.Escape` is applied **in `ImportCommand`** when constructing the rendering callback — the service fires plain text strings with no Spectre markup.
- `DEBUG FILE` fires for **all** raw device paths before the extension filter; `SCAN` lines (from the verbose branch) fire only for paths that pass the filter. This is intentional and important for diagnosing filtered-out files.

### Existing code shapes (read before implementing)

**Current `IMediaFileEnumerator.cs`:**
```csharp
public interface IMediaFileEnumerator
{
    IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device);
}
```

**Current `MediaFileEnumerator` signatures:**
```csharp
public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device)
private static List<string> ResolveRoots(IMediaDeviceAdapter device)
private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth, List<string> found)
```

**Current `ImportCommand.ExecuteAsync` signature:**
```csharp
public async Task<int> ExecuteAsync(string outputFolder, bool dryRun, bool verbose = false)
```

**Current `Program.cs` SetHandler:**
```csharp
rootCommand.SetHandler(async (output, dryRun, reset, verbose) =>
{
    ...
    Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose));
}, outputOption, dryRunOption, resetOption, verboseOption);
```

---

## Subtask T001 — Add `onDebug` to `IMediaFileEnumerator`

**Purpose**: Extend the interface with an optional diagnostic callback so the implementation can fire events without coupling to any output mechanism.

**Steps**:

1. Open `src/IPhoneImporter/Services/IMediaFileEnumerator.cs`.

2. Change the method signature:

   ```csharp
   // Before
   IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device);

   // After
   IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null);
   ```

   The `null` default is non-breaking — all existing call sites continue to compile without changes.

**Files**: `src/IPhoneImporter/Services/IMediaFileEnumerator.cs`

**Validation**:
- [ ] `dotnet build` succeeds after this change alone

---

## Subtask T002 — Thread `onDebug` through `EnumerateFiles`; emit `DEBUG FILE`

**Purpose**: Update `MediaFileEnumerator.EnumerateFiles` to accept the callback, pass it to `ResolveRoots`, and emit a `DEBUG FILE` line for every raw filepath the device returns — before the extension filter is applied.

**Steps**:

1. Open `src/IPhoneImporter/Services/MediaFileEnumerator.cs`.

2. Change the public method signature:

   ```csharp
   public IEnumerable<MediaFile> EnumerateFiles(IMediaDeviceAdapter device, Action<string>? onDebug = null)
   ```

3. Update the `ResolveRoots` call to pass the callback:

   ```csharp
   var roots = ResolveRoots(device, onDebug);
   ```

4. Inside the nested `foreach`, emit the raw filepath **before** the extension check:

   ```csharp
   foreach (var filePath in device.EnumerateFiles(root, "*", SearchOption.AllDirectories))
   {
       onDebug?.Invoke($"DEBUG FILE  {filePath}");   // fires for ALL files, including unsupported extensions

       var ext = Path.GetExtension(filePath);
       if (!PhotoVideoExtensions.Contains(ext))
           continue;

       // ... existing MediaFile yield ...
   }
   ```

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] `dotnet build` succeeds
- [ ] When debug active: `DEBUG FILE` lines appear for every file the device returns, including `.aae`, `.livp`, and other non-photo extensions
- [ ] `SCAN` lines (from the verbose branch in `ImportCommand`) appear only for files that pass the extension filter

---

## Subtask T003 — Thread `onDebug` through `ResolveRoots`; emit root probe and discovery events

**Purpose**: Emit a line for each candidate root path (found or not found) so the user can see exactly which path was selected. If no known root exists and the dynamic discovery fallback starts, announce it.

**Steps**:

1. Change `ResolveRoots` signature:

   ```csharp
   private static List<string> ResolveRoots(IMediaDeviceAdapter device, Action<string>? onDebug)
   ```

2. Replace the current LINQ `.Where(device.DirectoryExists).ToList()` with an explicit loop that emits a debug line for each candidate:

   ```csharp
   var known = new List<string>();
   foreach (var folder in KnownRootFolders)
   {
       var exists = device.DirectoryExists(folder);
       onDebug?.Invoke($"DEBUG ROOT  {folder}  [{(exists ? "found" : "not found")}]");
       if (exists) known.Add(folder);
   }
   if (known.Count > 0)
       return known;
   ```

3. Before calling `DiscoverDcim`, emit the discovery fallback announcement:

   ```csharp
   onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
   var discovered = new List<string>();
   DiscoverDcim(device, @"\", 0, discovered, onDebug);
   return discovered;
   ```

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] With `--debug` and iPhone connected: one `DEBUG ROOT` line per entry in `KnownRootFolders`
- [ ] Found roots show `[found]`; absent roots show `[not found]`
- [ ] `DEBUG DISCOVER` line appears only when all known roots are absent

---

## Subtask T004 — Thread `onDebug` through `DiscoverDcim`; emit `DEBUG WALK`

**Purpose**: During the dynamic DCIM discovery walk, print each directory entered so the user can see the full tree being explored.

**Steps**:

1. Change `DiscoverDcim` signature:

   ```csharp
   private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth,
       List<string> found, Action<string>? onDebug)
   ```

2. Inside the `foreach (var child in children)` loop, emit a walk line **before** the name check:

   ```csharp
   foreach (var child in children)
   {
       onDebug?.Invoke($"DEBUG WALK  {child}");

       var name = Path.GetFileName(child);
       if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
           found.Add(child);
       else
           DiscoverDcim(device, child, depth + 1, found, onDebug);
   }
   ```

3. Update the recursive call (step 2 above already passes `onDebug`).

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] When dynamic discovery runs: `DEBUG WALK` lines appear for every directory entered during the tree walk
- [ ] Walk lines do **not** appear when known root paths are found (the discovery path is not taken)
- [ ] `dotnet build` succeeds

---

## Subtask T005 — Add `--debug` option to `Program.cs`

**Purpose**: Register the flag with System.CommandLine so it is parsed from the command line and validated.

**Steps**:

1. Open `src/IPhoneImporter/Program.cs`.

2. After the `verboseOption` declaration, add:

   ```csharp
   var debugOption = new Option<bool>(
       name: "--debug",
       description: "Print service-level diagnostics (root probing, directory walk, raw filepaths). Implies --verbose.",
       getDefaultValue: () => false);
   ```

   No short alias — intentional, per spec assumptions.

3. Add `debugOption` to `rootCommand`:

   ```csharp
   var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
   {
       outputOption,
       dryRunOption,
       resetOption,
       verboseOption,
       debugOption       // ← add this
   };
   ```

4. Update `SetHandler` to receive `debug` as a 5th parameter and pass it to `ExecuteAsync`:

   ```csharp
   rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug) =>
   {
       // ... existing service composition unchanged ...

       var importCmd = new ImportCommand(deviceService, enumerator, importer, historyService);
       Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug));

   }, outputOption, dryRunOption, resetOption, verboseOption, debugOption);
   ```

**Files**: `src/IPhoneImporter/Program.cs`

**Validation**:
- [ ] `dotnet build` succeeds after T001 and T005 (T006 not yet done — `ExecuteAsync` signature will need updating in T006 first)
- [ ] `iphoneimport --help` shows `--debug` in the options list

---

## Subtask T006 — Add `bool debug` to `ImportCommand.ExecuteAsync`; wire callback

**Purpose**: Accept the debug flag, force verbose mode on, construct the Spectre-rendering callback, and pass it to the enumerator.

**Steps**:

1. Open `src/IPhoneImporter/Commands/ImportCommand.cs`.

2. Update the method signature:

   ```csharp
   public async Task<int> ExecuteAsync(string outputFolder, bool dryRun,
       bool verbose = false, bool debug = false)
   ```

3. Immediately after the dry-run header print, add the verbose-forcing logic and callback construction:

   ```csharp
   if (debug) verbose = true;

   Action<string>? debugCallback = debug
       ? msg => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(msg)}[/]")
       : null;
   ```

4. Update the scan phase to pass `debugCallback` to the enumerator. The existing verbose branch already handles the scan line printing — only the enumerator call needs the new argument:

   ```csharp
   // Verbose branch (debug forces verbose = true, so debug runs here too):
   files = [];
   foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback))
   {
       AnsiConsole.MarkupLine($"[grey]SCAN[/]  {Markup.Escape(file.DevicePath)}");
       files.Add(file);
   }
   ```

   Non-verbose branch (unchanged except for named argument for clarity):
   ```csharp
   files = _enumerator.EnumerateFiles(adapter).ToList();
   ```

**Important ordering note**: `DEBUG FILE` lines from the callback fire inside the enumerator **before** the `MediaFile` is yielded to `ImportCommand`. So for any given file, the order is:
1. `DEBUG ROOT` / `DEBUG WALK` / `DEBUG DISCOVER` lines (from root resolution, before enumeration starts)
2. `DEBUG FILE  {raw path}` (fired inside the enumerator foreach, before extension check)
3. `SCAN  {devicePath}` (fired in `ImportCommand` foreach, only for files passing the filter)

**Files**: `src/IPhoneImporter/Commands/ImportCommand.cs`

**Validation**:
- [ ] `dotnet build` succeeds with 0 errors, 0 warnings
- [ ] `--debug` produces `DEBUG ROOT`, `DEBUG FILE`, and `SCAN` lines in the correct order
- [ ] `--debug` without `--verbose` produces identical output to `--debug --verbose` (no duplicates)
- [ ] `--debug --dry-run` shows `DRY RUN` prefix on import lines; all debug lines present
- [ ] Without `--debug`: no debug lines; verbose and default behaviour unchanged
- [ ] `Markup.Escape` applied to the `msg` string in the debug callback

---

## Definition of Done

- [ ] `dotnet build src/IPhoneImporter/IPhoneImporter.csproj` — 0 errors, 0 warnings
- [ ] `--debug` accepted; no short alias registered
- [ ] Root probe: one `DEBUG ROOT  {path}  [found|not found]` line per `KnownRootFolders` entry
- [ ] Discovery fallback: `DEBUG DISCOVER  starting walk from \` when all known roots absent
- [ ] Directory walk: `DEBUG WALK  {dir}` for every directory entered during `DiscoverDcim`
- [ ] Raw filepath: `DEBUG FILE  {path}` for every path returned by device, including non-photo extensions
- [ ] `SCAN` lines appear only for paths passing the extension filter
- [ ] `--debug` implies `--verbose`; no duplicate lines when both supplied
- [ ] Final summary always present
- [ ] `Markup.Escape` applied in the debug callback

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| `Markup.Escape` omitted in debug callback | Medium | Explicitly required in T006 step 3 and DoD |
| `DiscoverDcim` recursive call misses `onDebug` (stale call site) | Low | There is only one recursive call; T004 step 2 covers it |
| `DEBUG FILE` fires after extension filter instead of before | Low | T002 step 4 specifies placement before the `continue` |
| Verbose output duplicated when `--debug --verbose` both supplied | Mitigated by design | `if (debug) verbose = true` before the branch; no separate debug code path for verbose lines |

## Reviewer Guidance

- Confirm `onDebug?.Invoke(...)` is called **before** `if (!PhotoVideoExtensions.Contains(ext)) continue;` in `EnumerateFiles`.
- Confirm `ResolveRoots` uses an explicit loop (not LINQ `.Where(...)`) so it can emit per-root debug lines.
- Confirm `DiscoverDcim` passes `onDebug` in its own recursive call.
- Confirm `Markup.Escape` wraps the `msg` parameter in the `ImportCommand` debug callback.
- Confirm the `else` branch of the `if (verbose)` scan block still calls `EnumerateFiles` with no `onDebug` argument (not `null` explicitly, just omitted).

## Implementation Command

```bash
spec-kitty agent action implement WP01 --agent <name>
```

## Activity Log

- 2026-06-15T10:23:41Z – claude:sonnet:orchestrator:orchestrator – shell_pid=7572 – Assigned agent via action command
- 2026-06-15T10:27:23Z – claude:sonnet:orchestrator:orchestrator – shell_pid=7572 – feat(WP01): --debug flag implemented; all 6 subtasks done; build clean
- 2026-06-15T10:27:31Z – claude:sonnet:reviewer:reviewer – shell_pid=1424 – Started review via action command
- 2026-06-15T10:29:31Z – claude:sonnet:reviewer:reviewer – shell_pid=1424 – Review passed: all DoD criteria met
- 2026-06-15T11:40:25Z – claude:sonnet:reviewer:reviewer – shell_pid=1424 – Done override: Squash merge already applied to master as commit 7837465; lane branch removed post-merge
