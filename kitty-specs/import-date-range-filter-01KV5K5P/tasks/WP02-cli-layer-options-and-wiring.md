---
work_package_id: WP02
title: CLI Layer — Options, Validation, and Wiring
dependencies:
- WP01
requirement_refs:
- FR-001
- FR-002
- FR-003
- FR-004
- FR-008
- FR-009
- NFR-002
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-import-date-range-filter-01KV5K5P
created_at: '2026-06-15T12:20:38Z'
subtasks:
- T006
- T007
- T008
- T009
- T010
history: []
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Commands/ImportCommand.cs
- src/IPhoneImporter/Program.cs
tags: []
agent: "claude:sonnet:reviewer:reviewer"
shell_pid: "24304"
---

# WP02 — CLI Layer: Options, Validation, and Wiring

## Branch Strategy

- **Planning/base branch**: `master`
- **Merge target**: `master`
- **Depends on**: WP01 — this WP's worktree branches from the approved WP01 lane.
- Execution worktrees are allocated per computed lane from `lanes.json`.
  Do not branch manually; the runtime resolves the correct workspace.

## Objective

Add `--from yyyyMM` and `--to yyyyMM` CLI options to `Program.cs`, validate them before any
import is attempted, and wire the resulting `DateRangeFilter` through
`ImportCommand.ExecuteAsync` to the enumerator. This WP depends on WP01 (`DateRangeFilter`
type must exist before `ImportCommand` can reference it).

## Context

### Affected files

```
src/IPhoneImporter/Commands/ImportCommand.cs    ← add filter param; pass to enumerator
src/IPhoneImporter/Program.cs                   ← add options; validate; construct filter; wire
```

### Current `Program.cs` (full file for reference)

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

var verboseOption = new Option<bool>(
    aliases: ["--verbose", "-v"],
    description: "Print each file's device path during scan and source→destination path during import",
    getDefaultValue: () => false);

var debugOption = new Option<bool>(
    name: "--debug",
    description: "Print service-level diagnostics (root probing, directory walk, raw filepaths). Implies --verbose.",
    getDefaultValue: () => false);

var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
{
    outputOption,
    dryRunOption,
    resetOption,
    verboseOption,
    debugOption
};

rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug) =>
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

    var importCmd = new ImportCommand(deviceService, enumerator, importer, historyService);
    Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug));

}, outputOption, dryRunOption, resetOption, verboseOption, debugOption);

return await rootCommand.InvokeAsync(args);
```

### Current `ImportCommand.ExecuteAsync` signature

```csharp
public async Task<int> ExecuteAsync(string outputFolder, bool dryRun,
    bool verbose = false, bool debug = false)
```

Internal enumerator calls (two of them — verbose and non-verbose paths):
```csharp
// verbose path:
foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback))

// non-verbose path:
files = _enumerator.EnumerateFiles(adapter).ToList();
```

---

## Subtask T006 — Update `ImportCommand.ExecuteAsync`

**Purpose**: Thread `DateRangeFilter` through `ImportCommand` to both `EnumerateFiles` call
sites. This is the only change to `ImportCommand.cs`.

**Steps**:

1. Open `src/IPhoneImporter/Commands/ImportCommand.cs`.

2. Add `using IPhoneImporter.Models;` at the top if not already present.

3. Update the `ExecuteAsync` signature to add the filter parameter:

```csharp
public async Task<int> ExecuteAsync(string outputFolder, bool dryRun,
    bool verbose = false, bool debug = false, DateRangeFilter? filter = null)
```

4. Update the **verbose** enumerator call (inside the `if (verbose)` block):

```csharp
// Before:
foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback))

// After:
foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback, filter: filter))
```

5. Update the **non-verbose** enumerator call (in the `else` branch):

```csharp
// Before:
files = _enumerator.EnumerateFiles(adapter).ToList();

// After:
files = _enumerator.EnumerateFiles(adapter, filter: filter).ToList();
```

**Files**: `src/IPhoneImporter/Commands/ImportCommand.cs`

**Validation**:
- [ ] `ExecuteAsync` signature includes `DateRangeFilter? filter = null` as last parameter
- [ ] Both enumerator call sites pass `filter: filter`
- [ ] No other changes to `ImportCommand.cs`

---

## Subtask T007 — Add `--from`/`--to` Options and `IsValidYearMonth` to `Program.cs`

**Purpose**: Declare the two new CLI options and the validation helper. No wiring yet — that
comes in T008/T009.

**Steps**:

1. Add the `using IPhoneImporter.Models;` directive to `Program.cs` (top of file, after existing usings).

2. Declare the two new options after the existing `debugOption` declaration:

```csharp
var fromOption = new Option<string?>(
    name: "--from",
    description: "Earliest month to include (yyyyMM, inclusive). Directories with an earlier month prefix are skipped.",
    getDefaultValue: () => null);

var toOption = new Option<string?>(
    name: "--to",
    description: "Latest month to include (yyyyMM, inclusive). Directories with a later month prefix are skipped.",
    getDefaultValue: () => null);
```

3. Add both to `rootCommand` (after the existing options):

```csharp
var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
{
    outputOption,
    dryRunOption,
    resetOption,
    verboseOption,
    debugOption,
    fromOption,
    toOption
};
```

4. Add the `IsValidYearMonth` static local function (before the `SetHandler` call):

```csharp
static bool IsValidYearMonth(string s) =>
    s.Length == 6 && s.All(char.IsDigit) && int.Parse(s[4..]) is >= 1 and <= 12;
```

**Notes on `getDefaultValue: () => null`**:
If `System.CommandLine` 2.0.0-beta4 does not accept the `getDefaultValue` overload for
`Option<string?>`, use the two-arg constructor instead:

```csharp
var fromOption = new Option<string?>("--from",
    "Earliest month to include (yyyyMM, inclusive). Directories with an earlier month prefix are skipped.");
```

Reference types default to `null` without an explicit `getDefaultValue`.

**Files**: `src/IPhoneImporter/Program.cs`

**Validation**:
- [ ] `fromOption` and `toOption` are `Option<string?>` with the descriptions above
- [ ] Both added to `rootCommand`
- [ ] `IsValidYearMonth` static local function present before `SetHandler`
- [ ] `IsValidYearMonth("202606")` → `true`
- [ ] `IsValidYearMonth("2026-06")` → `false` (length != 6)
- [ ] `IsValidYearMonth("202613")` → `false` (month 13 out of range)
- [ ] `IsValidYearMonth("202600")` → `false` (month 00 out of range)

---

## Subtask T008 — Add Validation Logic in SetHandler

**Purpose**: Reject bad `--from`/`--to` values before any import begins (FR-008, FR-009).
Validation runs early — before the `reset` early-exit and before any device connection.

**Steps**:

1. Change the `SetHandler` call to 7 parameters. The lambda signature becomes:

```csharp
rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug, from, to) =>
{
    // --- NEW: Validate --from / --to before anything else ---
    if (from != null && !IsValidYearMonth(from))
    {
        Console.Error.WriteLine($"Error: --from '{from}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1);
        return;
    }
    if (to != null && !IsValidYearMonth(to))
    {
        Console.Error.WriteLine($"Error: --to '{to}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1);
        return;
    }
    if (from != null && to != null && string.CompareOrdinal(from, to) > 0)
    {
        Console.Error.WriteLine($"Error: --from ({from}) must not be later than --to ({to}).");
        Environment.Exit(1);
        return;
    }
    // --- END validation ---

    // ... rest of existing handler unchanged for now (wired in T009)
    
}, outputOption, dryRunOption, resetOption, verboseOption, debugOption, fromOption, toOption);
```

The validation block is placed **before** `if (reset)` so that invalid arguments always fail
fast regardless of other flags.

**Files**: `src/IPhoneImporter/Program.cs`

**Validation**:
- [ ] Validation block appears before `if (reset)` in the handler body
- [ ] Bad `--from` format writes to `Console.Error` and exits with code 1
- [ ] Bad `--to` format writes to `Console.Error` and exits with code 1
- [ ] `--from 202606 --to 202601` (inverted) writes to `Console.Error` and exits with code 1

---

## Subtask T009 — Construct `DateRangeFilter` and Pass to `ExecuteAsync`

**Purpose**: After validation passes, construct the filter object and pass it to
`ImportCommand.ExecuteAsync`. Update the `SetHandler` trailing option list to include both
new options.

**Steps**:

1. After the validation block (inside the 7-param lambda), add filter construction before the service composition:

```csharp
// Construct filter (null if neither --from nor --to was supplied)
DateRangeFilter? filter = (from != null || to != null) ? new DateRangeFilter(from, to) : null;
```

2. Update the `ExecuteAsync` call at the bottom of the handler:

```csharp
// Before:
Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug));

// After:
Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug, filter));
```

3. Ensure the `SetHandler` trailing option list ends with `fromOption, toOption`:

```csharp
}, outputOption, dryRunOption, resetOption, verboseOption, debugOption, fromOption, toOption);
```

**Final complete `SetHandler` call structure** (for reference):

```csharp
rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug, from, to) =>
{
    if (from != null && !IsValidYearMonth(from))
    {
        Console.Error.WriteLine($"Error: --from '{from}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1); return;
    }
    if (to != null && !IsValidYearMonth(to))
    {
        Console.Error.WriteLine($"Error: --to '{to}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1); return;
    }
    if (from != null && to != null && string.CompareOrdinal(from, to) > 0)
    {
        Console.Error.WriteLine($"Error: --from ({from}) must not be later than --to ({to}).");
        Environment.Exit(1); return;
    }

    DateRangeFilter? filter = (from != null || to != null) ? new DateRangeFilter(from, to) : null;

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

    var importCmd = new ImportCommand(deviceService, enumerator, importer, historyService);
    Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug, filter));

}, outputOption, dryRunOption, resetOption, verboseOption, debugOption, fromOption, toOption);
```

**Files**: `src/IPhoneImporter/Program.cs`

**Validation**:
- [ ] `DateRangeFilter? filter` is constructed after validation, before service composition
- [ ] `filter` is `null` when both `--from` and `--to` are omitted
- [ ] `ExecuteAsync` receives `filter` as the last argument
- [ ] Option list at end of `SetHandler` has 7 entries ending with `fromOption, toOption`

---

## Subtask T010 — Build Verification and `--help` Check

**Purpose**: Confirm the entire feature compiles and the new options appear in `--help` output.

**Steps**:

1. Build:
```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```
Must produce **0 errors, 0 warnings**.

2. Run `--help` and verify the new options appear:
```powershell
dotnet run --project src/IPhoneImporter -- --help
```

Expected output should include (exact wording may vary):
```
  --from <from>    Earliest month to include (yyyyMM, inclusive). ...
  --to <to>        Latest month to include (yyyyMM, inclusive). ...
```

**Files**: no changes — verification only

**Validation**:
- [ ] `dotnet build` — 0 errors, 0 warnings
- [ ] `--help` output lists `--from` and `--to` options

---

## Definition of Done

- [ ] `ImportCommand.ExecuteAsync` signature includes `DateRangeFilter? filter = null`
- [ ] Both enumerator call sites in `ImportCommand` pass `filter: filter`
- [ ] `--from` and `--to` options declared in `Program.cs` as `Option<string?>`
- [ ] `IsValidYearMonth` static helper present and correct (6 digits, month 01-12)
- [ ] Validation block in handler: bad format → error + exit(1), inverted range → error + exit(1)
- [ ] Validation fires before `if (reset)` early-exit
- [ ] `DateRangeFilter? filter` constructed from options (null if both omitted)
- [ ] `filter` passed to `ExecuteAsync`
- [ ] SetHandler has 7-param lambda and 7-option trailing list
- [ ] `dotnet build` — 0 errors, 0 warnings
- [ ] `--help` shows `--from` and `--to`

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| `SetHandler` lambda arity mismatch — lambda params, trailing option list, and delegate overload must all agree on count | Medium | T009 shows the complete final form; count manually: 7 params in lambda = 7 options in trailing list |
| `System.CommandLine` 2.0.0-beta4 may have a slightly different API for `Option<string?>` with `getDefaultValue: () => null` | Low | T007 documents the fallback two-arg constructor |
| `int.Parse(s[4..])` in `IsValidYearMonth` throws if `s` is shorter than 4 chars | Low | The `s.Length == 6` guard runs first; short-circuit guarantees `s[4..]` is always 2 chars |

## Reviewer Guidance

- Confirm `using IPhoneImporter.Models;` is present in `Program.cs` (needed for `DateRangeFilter` and `new DateRangeFilter(...)`).
- Confirm the validation block appears **before** `if (reset)`.
- Confirm **both** `EnumerateFiles` call sites in `ImportCommand` pass `filter:` (verbose path and non-verbose path).
- Confirm `SetHandler` trailing option list has exactly 7 entries matching the lambda parameter order.
- Run `dotnet build` and `--help` to verify clean compile and option visibility.

## Implementation Command

```bash
spec-kitty agent action implement WP02 --agent <name>
```

## Activity Log

- 2026-06-15T12:40:17Z – claude:sonnet:orchestrator:orchestrator – shell_pid=23548 – Started implementation via action command
- 2026-06-15T12:52:37Z – claude:sonnet:orchestrator:orchestrator – shell_pid=23548 – Ready for review: --from/--to options wired through ImportCommand to enumerator, validation before reset, 0 build errors
- 2026-06-15T12:52:54Z – claude:sonnet:reviewer:reviewer – shell_pid=24304 – Started review via action command
- 2026-06-15T13:01:41Z – claude:sonnet:reviewer:reviewer – shell_pid=24304 – Done override: Squash merge ee11ba4 manually committed to master after kitty-specs conflict resolution
