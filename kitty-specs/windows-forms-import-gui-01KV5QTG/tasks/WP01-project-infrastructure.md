---
work_package_id: WP01
title: Project Infrastructure
dependencies: []
requirement_refs:
- FR-001
- FR-015
- NFR-001
- NFR-004
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-windows-forms-import-gui-01KV5QTG
base_commit: 7cafe56b5ec74627894be6793775c13c72aa0e78
created_at: '2026-06-15T13:51:09.977118+00:00'
subtasks:
- T001
- T002
- T003
shell_pid: "23128"
agent: "claude:sonnet-4-6:reviewer:reviewer"
history:
- date: '2026-06-15'
  event: created
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
mission_slug: windows-forms-import-gui-01KV5QTG
owned_files:
- src/IPhoneImporter/IPhoneImporter.csproj
- src/IPhoneImporter/Infrastructure/UserSettings.cs
tags: []
---

# WP01 — Project Infrastructure

## Objective

Enable Windows Forms in the project and add a `UserSettings` class that persists
the last-used output folder across sessions. Leave the codebase building cleanly
with 0 errors and 0 warnings.

`Program.cs` is NOT modified in this WP — the no-args GUI launch is deferred to
WP02 (which creates `ImportForm` first, avoiding a compilation error).

---

## Context

- **Spec**: `kitty-specs/windows-forms-import-gui-01KV5QTG/spec.md`
- **Plan**: `kitty-specs/windows-forms-import-gui-01KV5QTG/plan.md`
- **Branch strategy**: work in the assigned worktree; base = `master`; merge target = `master`
- **Project**: `src/IPhoneImporter/IPhoneImporter.csproj` — .NET 10, `net10.0-windows`, self-contained win-x64 single-file exe
- **Existing infrastructure pattern**: `HistoryRepository` stores to `%APPDATA%\iphoneimport\` using `System.Text.Json`. Follow the same idiom for `UserSettings`.

### How to start

```bash
spec-kitty agent action implement WP01 --agent <your-name> --mission windows-forms-import-gui-01KV5QTG
```

This creates the worktree. Work inside it for all file changes.

---

## Subtasks

### T001 — Add `<UseWindowsForms>true</UseWindowsForms>` to csproj

**File**: `src/IPhoneImporter/IPhoneImporter.csproj`

Add exactly one line inside the existing `<PropertyGroup>`:

```xml
<UseWindowsForms>true</UseWindowsForms>
```

The `<OutputType>` stays `Exe` — do NOT change it to `WinExe`. The console window
is suppressed in GUI mode via `FreeConsole()` at runtime (handled in WP02).

**Resulting `<PropertyGroup>` (complete block for reference)**:
```xml
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <TargetFramework>net10.0-windows</TargetFramework>
  <AssemblyName>iphoneimport</AssemblyName>
  <RootNamespace>IPhoneImporter</RootNamespace>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
  <UseWindowsForms>true</UseWindowsForms>
</PropertyGroup>
```

No new NuGet packages are needed — Windows Forms is included in the Windows SDK
when `TargetFramework` ends in `-windows`.

---

### T002 — Create `Infrastructure/UserSettings.cs`

**File**: `src/IPhoneImporter/Infrastructure/UserSettings.cs` (new file)

```csharp
using System.Text.Json;

namespace IPhoneImporter.Infrastructure;

public sealed class UserSettings
{
    public string? LastOutputFolder { get; set; }

    private static readonly string _path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IPhoneImporter", "settings.json");

    private static readonly JsonSerializerOptions _opts =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public static UserSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new UserSettings();
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<UserSettings>(json, _opts) ?? new UserSettings();
        }
        catch
        {
            return new UserSettings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(this, _opts));
    }
}
```

**Key design points**:
- Storage path: `%LOCALAPPDATA%\IPhoneImporter\settings.json` (non-roaming, user-specific).
- `Load()` swallows all exceptions and returns `new UserSettings()` — a corrupt or missing file must never crash the app.
- `Save()` creates the directory if needed. No temp-file swap needed here (single small field, no corruption risk from partial write).
- Uses `System.Text.Json` (already a transitive dependency — no new NuGet).

---

### T003 — Verify build

Run from the worktree root:

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

Expected: `Build succeeded.` with `0 Error(s)` and `0 Warning(s)`. Do not commit
until this passes.

---

## Branch Strategy

- Planning base: `master`
- Merge target: `master`
- Worktree: assigned by `spec-kitty agent action implement WP01 ...`; do not create manually
- After approval, changes are squash-merged to `master` by `spec-kitty merge`

---

## Definition of Done

- [ ] `IPhoneImporter.csproj` contains `<UseWindowsForms>true</UseWindowsForms>`; no other changes
- [ ] `Infrastructure/UserSettings.cs` exists with `Load()` / `Save()` as specified
- [ ] `dotnet build` exits 0 with 0 errors and 0 warnings
- [ ] T001, T002, T003 marked done via `spec-kitty agent tasks mark-status`
- [ ] WP01 moved to `for_review`

---

## Risks

None significant. Both changes are additive and self-contained.

---

## Reviewer Guidance

1. Confirm `<OutputType>` is still `Exe` (not `WinExe`).
2. Confirm `<UseWindowsForms>true</UseWindowsForms>` is inside the existing `<PropertyGroup>` (not a new group).
3. Confirm `UserSettings._path` uses `LocalApplicationData` (not `ApplicationData`/roaming).
4. Confirm `Load()` catches all exceptions and returns `new UserSettings()` on failure.
5. Build output — must show 0 errors, 0 warnings.
6. `Program.cs` must be unchanged (verify with `git diff HEAD -- src/IPhoneImporter/Program.cs` — should show nothing).

## Activity Log

- 2026-06-15T13:51:12Z – claude:sonnet-4-6:implementer:orchestrator – shell_pid=24540 – Assigned agent via action command
- 2026-06-15T13:57:55Z – claude:sonnet-4-6:implementer:orchestrator – shell_pid=24540 – Ready for review: UseWindowsForms added, UserSettings.cs created, dotnet build 0 errors
- 2026-06-15T13:58:10Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=23128 – Started review via action command
- 2026-06-15T13:59:46Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=23128 – Review passed: UseWindowsForms added, UserSettings.cs correct, Program.cs unchanged, build clean
