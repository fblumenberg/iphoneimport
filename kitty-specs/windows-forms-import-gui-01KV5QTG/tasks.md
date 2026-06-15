# Tasks: Windows Forms Import GUI

**Mission**: `windows-forms-import-gui-01KV5QTG`
**Created**: 2026-06-15
**Target branch**: `master`

---

## Subtask Index

| ID   | Description                                                                                     | WP   | Parallel |
|------|-------------------------------------------------------------------------------------------------|------|----------|
| T001 | Add `<UseWindowsForms>true</UseWindowsForms>` to IPhoneImporter.csproj                         | WP01 | [P]      | [D] |
| T002 | Create `Infrastructure/UserSettings.cs` with static Load/Save and `%LOCALAPPDATA%` path        | WP01 | [D] |
| T003 | Run `dotnet build` to confirm 0 errors 0 warnings after csproj + UserSettings                  | WP01 |          | [D] |
| T004 | Create `Forms/ImportForm.cs` shell with all control field declarations and constructor          | WP02 |          | [D] |
| T005 | Implement `InitializeComponent` layout (TableLayoutPanel, docking, MinimumSize=700×500)        | WP02 |          | [D] |
| T006 | Implement `ValidateInputs` and inline error label display                                       | WP02 |          | [D] |
| T007 | Wire UserSettings: load on FormLoad, save `LastOutputFolder` in StartButton_Click              | WP02 |          | [D] |
| T008 | Implement `StartButton_Click` orchestration (disable/marquee/Task.Run/re-enable)               | WP02 |          | [D] |
| T009 | Implement background import: services, `Progress<T>` callbacks, completion summary             | WP02 |          | [D] |
| T010 | Add exception handling; update `Program.cs` no-args branch; run `dotnet build` 0 errors       | WP02 |          | [D] |

---

## Work Packages

### WP01 — Project Infrastructure

**Prompt**: [tasks/WP01-project-infrastructure.md](tasks/WP01-project-infrastructure.md)
**Goal**: Enable Windows Forms in the project and add UserSettings persistence. Leaves the codebase building cleanly.
**Priority**: P1
**Depends on**: (none)
**Independent test**: `dotnet build src/IPhoneImporter/IPhoneImporter.csproj` produces 0 errors, 0 warnings.

#### Subtasks

- [x] T001 Add `<UseWindowsForms>true</UseWindowsForms>` to IPhoneImporter.csproj (WP01)
- [x] T002 Create `Infrastructure/UserSettings.cs` with Load/Save (WP01)
- [x] T003 Run `dotnet build` to confirm 0 errors 0 warnings (WP01)

#### Implementation sketch

1. In `IPhoneImporter.csproj`, add `<UseWindowsForms>true</UseWindowsForms>` inside the existing `<PropertyGroup>`.
2. Create `src/IPhoneImporter/Infrastructure/UserSettings.cs` — one property (`LastOutputFolder`), static `_path` pointing to `%LOCALAPPDATA%\IPhoneImporter\settings.json`, static `Load()` (deserialize or return `new()` on error), instance `Save()` (create dir + serialize).
3. Run `dotnet build` — must produce 0 errors, 0 warnings — before committing.

**NOTE**: `Program.cs` is NOT modified in WP01. The no-args GUI launch is added in WP02 after `ImportForm` exists. This keeps WP01 buildable.

#### Parallelization

T001 and T002 are parallel-safe (different files). T003 depends on both.

#### Risks

None significant. UserSettings.cs is self-contained with no new dependencies.

---

### WP02 — ImportForm Implementation

**Prompt**: [tasks/WP02-import-form-implementation.md](tasks/WP02-import-form-implementation.md)
**Goal**: Implement the full WinForms window and wire it into Program.cs entry point.
**Priority**: P1
**Depends on**: WP01
**Independent test**: `dotnet build` 0 errors; `dotnet run` with no args opens the window; all 6 quickstart.md scenarios pass.

#### Subtasks

- [x] T004 Create `Forms/ImportForm.cs` shell with field declarations and constructor (WP02)
- [x] T005 Implement `InitializeComponent` layout — TableLayoutPanel, controls, docking, MinimumSize=700×500 (WP02)
- [x] T006 Implement `ValidateInputs` method and error label display (WP02)
- [x] T007 Wire UserSettings: load on FormLoad, save `LastOutputFolder` before import runs (WP02)
- [x] T008 Implement `StartButton_Click` orchestration (disable/marquee/Task.Run/re-enable) (WP02)
- [x] T009 Implement background import task (services, Progress<T> callbacks, completion summary) (WP02)
- [x] T010 Add exception handling; update `Program.cs` no-args branch; run `dotnet build` 0 errors (WP02)

#### Implementation sketch

1. Create `src/IPhoneImporter/Forms/` directory and `ImportForm.cs` with all control field declarations.
2. Implement `InitializeComponent` with a top `TableLayoutPanel` (anchored, fills width) and a `RichTextBox` (`Dock=Fill`).
3. Add `ValidateInputs()` — returns bool, populates `_errorLabel.Text`, shows/hides it.
4. Load `UserSettings` in the `Load` event; pre-fill output folder field; save in `StartButton_Click`.
5. Wire Start button: disable, `ProgressBar.Style = Marquee`, `Task.Run(RunImportAsync)`, re-enable in `finally` via `Invoke`.
6. Implement `RunImportAsync`: instantiate services, call enumerator, importer, report via `Progress<string>` + `Progress<int>`.
7. Wrap in try/catch for `DeviceNotFoundException`, `DeviceAccessDeniedException`, `Exception`.
8. Update `Program.cs`: add `FreeConsole()` P/Invoke + `Application.Run(new ImportForm())` no-args branch at the top.
9. Run `dotnet build` — 0 errors, 0 warnings.

#### Parallelization

T004–T010 are sequential within `ImportForm.cs`. T010 (Program.cs update) follows T009.

#### Risks

- `FreeConsole()` leaves a brief console flash on fast machines — acceptable per plan (C-001).
- `Progress<T>` requires `SynchronizationContext` to be set before `Task.Run`. Capture it via `SynchronizationContext.Current` before launching the background task; Windows Forms sets it on the UI thread at `Application.Run` time, so it will be present in `StartButton_Click`.
