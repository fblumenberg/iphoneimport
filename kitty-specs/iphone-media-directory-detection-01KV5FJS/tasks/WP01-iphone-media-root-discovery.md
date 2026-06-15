---
work_package_id: WP01
title: iPhone Media Root Discovery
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
base_branch: kitty/mission-iphone-media-directory-detection-01KV5FJS
base_commit: 05273e185bcdb0c010ad4cce883b5bc575fd39ff
created_at: '2026-06-15T11:23:03.609347+00:00'
subtasks:
- T001
- T002
- T003
- T004
shell_pid: "11788"
agent: "claude:sonnet:reviewer:reviewer"
history:
- date: '2026-06-15'
  event: created
authoritative_surface: src/IPhoneImporter/Services/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Services/MediaFileEnumerator.cs
tags: []
---

# WP01 — iPhone Media Root Discovery

## Branch Strategy

- **Planning/base branch**: `master`
- **Merge target**: `master`
- Execution worktrees are allocated per computed lane from `lanes.json`.
  Do not branch manually; the runtime resolves the correct workspace.

## Objective

Fix `MediaFileEnumerator.cs` so the importer correctly locates media files on a connected iPhone.

iPhones expose media under `\Internal Storage` via MTP — there is no `DCIM` subfolder. Photos are stored in date-based subdirectories with the naming convention `yyyyMM_x` where `x` is `_` or a lowercase letter `a–z` (e.g., `\Internal Storage\202606_a\`, `\Internal Storage\202605_b\`).

Two changes are needed:

1. **`KnownRootFolders`** — must contain `\Internal Storage` (already applied in commit `3ac2b38`; verify it is present in the worktree and add a comment documenting the `yyyyMM_x` convention).
2. **`DiscoverDcim` → `DiscoverMediaRoots`** — the dynamic discovery fallback currently only finds directories named `DCIM`. Rename it and expand the name check to also find `Internal Storage`.

## Context

### Affected file

```
src/IPhoneImporter/Services/MediaFileEnumerator.cs   ← only file changed
```

### Current code (as of master after 3ac2b38)

```csharp
private static readonly string[] KnownRootFolders =
[
    @"\Internal Storage",
    @"\Phone\DCIM"
];

// ... EnumerateFiles unchanged ...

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

    // Known paths missed — walk up to 3 levels from root to find DCIM folders.
    onDebug?.Invoke(@"DEBUG DISCOVER  starting walk from \");
    var discovered = new List<string>();
    DiscoverDcim(device, @"\", 0, discovered, onDebug);
    return discovered;
}

private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth,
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
        if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
            found.Add(child);
        else
            DiscoverDcim(device, child, depth + 1, found, onDebug);
    }
}
```

### Key facts

- The `3ac2b38` fix is already on `master`. The worktree branches from `master`, so `KnownRootFolders` already has `\Internal Storage`. Do NOT revert it.
- `DiscoverDcim` is a private method. It has one declaration and one recursive call — both must be renamed.
- `EnumerateFiles` uses `SearchOption.AllDirectories`, so once `\Internal Storage` is the root, all `yyyyMM_x` subdirectories are found automatically without any pattern matching.
- The `onDebug` callback must not be touched — it already fires `DEBUG WALK` correctly.

---

## Subtask T001 — Verify `KnownRootFolders` and add `yyyyMM_x` comment

**Purpose**: Confirm the partial fix from `3ac2b38` is present in the worktree and document the iPhone directory naming convention so future maintainers understand why `\Internal Storage` is listed without a `DCIM` suffix.

**Steps**:

1. Open `src/IPhoneImporter/Services/MediaFileEnumerator.cs`.

2. Confirm `KnownRootFolders` is exactly:
   ```csharp
   private static readonly string[] KnownRootFolders =
   [
       @"\Internal Storage",
       @"\Phone\DCIM"
   ];
   ```
   If it still has `\Internal Storage\DCIM` or `\Internal Storage\Videos`, fix it to the above.

3. Add an inline comment to document the iPhone `yyyyMM_x` convention:
   ```csharp
   private static readonly string[] KnownRootFolders =
   [
       @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs (e.g. 202606_a)
       @"\Phone\DCIM"          // Android
   ];
   ```

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] `KnownRootFolders` contains exactly `\Internal Storage` and `\Phone\DCIM` (nothing else)
- [ ] Inline comment present on the `\Internal Storage` line

---

## Subtask T002 — Rename `DiscoverDcim` → `DiscoverMediaRoots`; update call site and comment

**Purpose**: Rename the method to reflect its expanded purpose (no longer finding only DCIM folders). Update the single call site in `ResolveRoots` and the stale comment.

**Steps**:

1. Rename the method declaration:
   ```csharp
   // Before
   private static void DiscoverDcim(IMediaDeviceAdapter device, string path, int depth,
       List<string> found, Action<string>? onDebug)

   // After
   private static void DiscoverMediaRoots(IMediaDeviceAdapter device, string path, int depth,
       List<string> found, Action<string>? onDebug)
   ```

2. Rename the recursive call inside the method body:
   ```csharp
   // Before
   DiscoverDcim(device, child, depth + 1, found, onDebug);

   // After
   DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
   ```

3. Update the call site in `ResolveRoots`:
   ```csharp
   // Before
   DiscoverDcim(device, @"\", 0, discovered, onDebug);

   // After
   DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);
   ```

4. Update the stale comment in `ResolveRoots`:
   ```csharp
   // Before
   // Known paths missed — walk up to 3 levels from root to find DCIM folders.

   // After
   // Known paths missed — walk up to 3 levels to find media storage roots (DCIM or Internal Storage).
   ```

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] No occurrence of `DiscoverDcim` remains anywhere in the file (grep/search to confirm)
- [ ] Method declaration, recursive call, and call site in `ResolveRoots` all use `DiscoverMediaRoots`
- [ ] Comment in `ResolveRoots` updated

---

## Subtask T003 — Add `Internal Storage` to name check; build verification

**Purpose**: Expand the directory name match so the fallback walk finds `Internal Storage` directories in addition to `DCIM`. This covers the edge case where the MTP tree exposes `\Apple iPhone\Internal Storage` rather than `\Internal Storage` at the device root.

**Steps**:

1. Inside `DiscoverMediaRoots`, expand the `if` condition:
   ```csharp
   // Before
   if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase))
       found.Add(child);
   else
       DiscoverMediaRoots(device, child, depth + 1, found, onDebug);

   // After
   if (string.Equals(name, "DCIM", StringComparison.OrdinalIgnoreCase) ||
       string.Equals(name, "Internal Storage", StringComparison.OrdinalIgnoreCase))
       found.Add(child);
   else
       DiscoverMediaRoots(device, child, depth + 1, found, onDebug);
   ```

2. Run the build:
   ```
   dotnet build src/IPhoneImporter/IPhoneImporter.csproj
   ```
   Must produce **0 errors, 0 warnings**.

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] `dotnet build` — 0 errors, 0 warnings
- [ ] The `if` condition checks both `DCIM` and `Internal Storage` using `OrdinalIgnoreCase`
- [ ] The `else` branch recurses into `DiscoverMediaRoots` (not `DiscoverDcim`)

---

## Complete target state of `MediaFileEnumerator.cs` (for reference)

```csharp
private static readonly string[] KnownRootFolders =
[
    @"\Internal Storage",   // iPhone: photos stored in yyyyMM_x subdirs (e.g. 202606_a)
    @"\Phone\DCIM"          // Android
];

// ... EnumerateFiles and PhotoVideoExtensions unchanged ...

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

---

---

## Subtask T004 — Warn via `onDebug` when no media root is found

**Purpose**: Satisfy FR-006 (human-readable message when no storage root is located) without touching the command layer. The warning is emitted through the existing `onDebug` callback so it appears in `--debug` output.

**Steps**:

1. In `ResolveRoots`, after `DiscoverMediaRoots` returns, add a warning if the result is empty:

   ```csharp
   DiscoverMediaRoots(device, @"\", 0, discovered, onDebug);

   if (discovered.Count == 0)
       onDebug?.Invoke(@"DEBUG WARN  no media storage root found on device");

   return discovered;
   ```

2. The warning is only visible in `--debug` mode (the callback is null otherwise) — this is intentional. It aids diagnosis without changing normal-mode output.

**Files**: `src/IPhoneImporter/Services/MediaFileEnumerator.cs`

**Validation**:
- [ ] When both `KnownRootFolders` entries are absent AND `DiscoverMediaRoots` finds nothing, a `DEBUG WARN` line appears in `--debug` output
- [ ] When roots ARE found, no `DEBUG WARN` line appears

---

## Definition of Done

- [ ] `dotnet build src/IPhoneImporter/IPhoneImporter.csproj` — 0 errors, 0 warnings
- [ ] `KnownRootFolders` = `[\Internal Storage, \Phone\DCIM]` with `yyyyMM_x` comment
- [ ] No occurrence of `DiscoverDcim` in the file
- [ ] `DiscoverMediaRoots` checks both `DCIM` and `Internal Storage` (OrdinalIgnoreCase)
- [ ] `ResolveRoots` comment updated to "media storage roots (DCIM or Internal Storage)"
- [ ] `DEBUG WARN  no media storage root found on device` emitted via `onDebug` when `discovered` is empty

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| `3ac2b38` already changed `KnownRootFolders`; agent reapplies and creates duplicate | Low | T001 explicitly says verify, don't blindly rewrite |
| Stale `DiscoverDcim` call site missed | Low | T002 requires a grep check for zero occurrences |
| OrdinalIgnoreCase omitted on the new `Internal Storage` check | Low | T003 code snippet shows both comparisons explicitly |

## Reviewer Guidance

- Confirm `KnownRootFolders` = `[\Internal Storage, \Phone\DCIM]` (no DCIM or Videos subfolder).
- Confirm zero occurrences of `DiscoverDcim` in the file.
- Confirm the `if` condition in `DiscoverMediaRoots` has BOTH `DCIM` and `Internal Storage` comparisons.
- Confirm the `else` branch recurses into `DiscoverMediaRoots` (not the old name).
- Confirm `dotnet build` is clean.

## Implementation Command

```bash
spec-kitty agent action implement WP01 --agent <name>
```

## Activity Log

- 2026-06-15T11:23:05Z – claude:sonnet:orchestrator:orchestrator – shell_pid=22460 – Assigned agent via action command
- 2026-06-15T11:25:57Z – claude:sonnet:orchestrator:orchestrator – shell_pid=22460 – fix(WP01): DiscoverMediaRoots handles both DCIM and Internal Storage; build clean
- 2026-06-15T11:26:05Z – claude:sonnet:reviewer:reviewer – shell_pid=11788 – Started review via action command
- 2026-06-15T11:29:48Z – claude:sonnet:reviewer:reviewer – shell_pid=11788 – Review passed: all DoD criteria met
- 2026-06-15T11:40:21Z – claude:sonnet:reviewer:reviewer – shell_pid=11788 – Done override: Squash merge already applied to master as commit 96c911a; lane branch removed post-merge
