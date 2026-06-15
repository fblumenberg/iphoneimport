---
work_package_id: WP02
title: ImportForm Implementation
dependencies:
- WP01
requirement_refs:
- FR-002
- FR-003
- FR-004
- FR-005
- FR-006
- FR-007
- FR-008
- FR-009
- FR-010
- FR-011
- FR-012
- FR-013
- FR-014
- NFR-002
- NFR-003
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-windows-forms-import-gui-01KV5QTG
base_commit: 7cafe56b5ec74627894be6793775c13c72aa0e78
created_at: '2026-06-15T14:00:00.845503+00:00'
subtasks:
- T004
- T005
- T006
- T007
- T008
- T009
- T010
shell_pid: "22408"
agent: "claude:sonnet-4-6:reviewer:reviewer"
history:
- date: '2026-06-15'
  event: created
authoritative_surface: src/IPhoneImporter/
execution_mode: code_change
mission_slug: windows-forms-import-gui-01KV5QTG
owned_files:
- src/IPhoneImporter/Forms/ImportForm.cs
- src/IPhoneImporter/Program.cs
tags: []
---

# WP02 — ImportForm Implementation

## Objective

Create the `ImportForm` Windows Forms window and wire it into `Program.cs` so
that launching the tool with no arguments opens the GUI. The existing CLI path
must be fully preserved — no existing argument or behavior changes.

---

## Context

- **Spec**: `kitty-specs/windows-forms-import-gui-01KV5QTG/spec.md`
- **Plan**: `kitty-specs/windows-forms-import-gui-01KV5QTG/plan.md`
- **Quickstart**: `kitty-specs/windows-forms-import-gui-01KV5QTG/quickstart.md` — 6 validation scenarios
- **Depends on WP01**: `<UseWindowsForms>true</UseWindowsForms>` must be in csproj; `UserSettings` must exist
- **Do NOT modify**: `ImportCommand.cs`, any `Services/` file, any `Models/` file, `HistoryRepository.cs`

### Architecture decision (read before implementing)

`ImportCommand.ExecuteAsync` uses `AnsiConsole` (Spectre.Console) for all output.
That cannot be redirected to a `RichTextBox` without modifying `ImportCommand`.
Instead, **call the underlying services directly** from the form:

```csharp
var repo           = new HistoryRepository();
var historyService = new ImportHistoryService(repo);
var deviceService  = new DeviceService();
var enumerator     = new MediaFileEnumerator();
var importer       = new FileImporter(historyService);
```

### Thread-safety contract

`Progress<T>` captures `SynchronizationContext.Current` at construction time and
posts callbacks to that context. Windows Forms sets the UI thread's
`SynchronizationContext` when `Application.Run()` starts, so any
`new Progress<T>(...)` created inside a UI event handler (`StartButton_Click`,
`FormLoad`) will automatically marshal to the UI thread — no `Invoke()` needed
for those callbacks.

**Critical**: do NOT call UI controls directly from `Task.Run`'s body. Use
`Progress<T>` for all UI updates from the background thread.

### How to start

```bash
spec-kitty agent action implement WP02 --agent <your-name> --mission windows-forms-import-gui-01KV5QTG
```

WP02's worktree is based on the approved WP01 commit.

---

## Subtasks

### T004 — Create `Forms/ImportForm.cs` shell

**File**: `src/IPhoneImporter/Forms/ImportForm.cs` (new file, new directory)

Create the directory `src/IPhoneImporter/Forms/` and the file with:

```csharp
using System.Runtime.InteropServices;
using IPhoneImporter.Exceptions;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using IPhoneImporter.Services;

namespace IPhoneImporter.Forms;

public sealed class ImportForm : Form
{
    // Controls
    private TextBox _outputFolderBox = null!;
    private Button _browseButton = null!;
    private TextBox _fromBox = null!;
    private TextBox _toBox = null!;
    private CheckBox _dryRunCheckBox = null!;
    private Button _startButton = null!;
    private Label _errorLabel = null!;
    private ProgressBar _progressBar = null!;
    private RichTextBox _logBox = null!;

    public ImportForm()
    {
        Text = "iPhone Importer";
        MinimumSize = new Size(700, 500);
        Size = new Size(800, 600);
        InitializeComponent();
    }

    private void InitializeComponent() { /* T005 */ }
}
```

Verify the file compiles (will be checked at T010's build step).

---

### T005 — Implement `InitializeComponent` layout

**File**: `src/IPhoneImporter/Forms/ImportForm.cs`

Replace the `InitializeComponent` stub with the full layout. Use a
`TableLayoutPanel` for the top controls and a `RichTextBox` for the log.

```
┌──────────────────────────────────────────────────────────────────────┐
│  Output folder: [_________________________] [Browse]                 │
│  From: [______]   To: [______]   ☐ Dry run                          │
│  [error label — red, hidden unless validation fails]                 │
│  [                         Start                         ]           │
│──────────────────────────────────────────────────────────────────────│
│  [████████████░░░░░░░░░░░░░░░░░░░░░░░░] progress bar               │
│  ┌────────────────────────────────────────────────────────────────┐  │
│  │ scrolling log (RichTextBox, ReadOnly)                          │  │
│  └────────────────────────────────────────────────────────────────┘  │
└──────────────────────────────────────────────────────────────────────┘
```

**Implementation guide**:

```csharp
private void InitializeComponent()
{
    SuspendLayout();

    // --- top panel ---
    var topPanel = new TableLayoutPanel
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        Padding = new Padding(8),
        ColumnCount = 3,
        RowCount = 4,
    };
    topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // label column
    topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));     // input column
    topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // button column

    // Row 0: output folder
    topPanel.Controls.Add(new Label { Text = "Output folder:", Anchor = AnchorStyles.Left | AnchorStyles.Right, AutoSize = true }, 0, 0);
    _outputFolderBox = new TextBox { Dock = DockStyle.Fill };
    topPanel.Controls.Add(_outputFolderBox, 1, 0);
    _browseButton = new Button { Text = "Browse", AutoSize = true };
    _browseButton.Click += BrowseButton_Click;
    topPanel.Controls.Add(_browseButton, 2, 0);

    // Row 1: From / To / Dry run (span column 1 across 2 cells using a nested FlowLayoutPanel)
    topPanel.Controls.Add(new Label { Text = "From:", AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Right }, 0, 1);
    var dateRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
    _fromBox = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
    _toBox   = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
    _dryRunCheckBox = new CheckBox { Text = "Dry run", AutoSize = true, Checked = false };
    dateRow.Controls.AddRange([_fromBox, new Label { Text = "To:", AutoSize = true, Anchor = AnchorStyles.Left }, _toBox, _dryRunCheckBox]);
    topPanel.Controls.Add(dateRow, 1, 1);
    topPanel.SetColumnSpan(dateRow, 2);

    // Row 2: error label
    _errorLabel = new Label { ForeColor = Color.Red, AutoSize = true, Visible = false, Dock = DockStyle.Fill };
    topPanel.Controls.Add(_errorLabel, 0, 2);
    topPanel.SetColumnSpan(_errorLabel, 3);

    // Row 3: Start button
    _startButton = new Button { Text = "Start", Dock = DockStyle.Fill };
    _startButton.Click += StartButton_Click;
    topPanel.Controls.Add(_startButton, 0, 3);
    topPanel.SetColumnSpan(_startButton, 3);

    // --- progress bar ---
    _progressBar = new ProgressBar { Dock = DockStyle.Top, Height = 20 };

    // --- log box ---
    _logBox = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = SystemColors.Window, Font = new Font("Consolas", 9f) };

    Controls.Add(_logBox);
    Controls.Add(_progressBar);
    Controls.Add(topPanel);

    Load += ImportForm_Load;
    ResumeLayout(true);
}
```

**Adjust widths and padding to taste** — the key constraints are:
- `MinimumSize = new Size(700, 500)` (set in constructor)
- `_logBox.Dock = DockStyle.Fill` — fills remaining space
- `_progressBar.Dock = DockStyle.Top` — sits between top panel and log box
- `topPanel.Dock = DockStyle.Top` — anchored to top, auto-sized height

---

### T006 — Implement `ValidateInputs`

**File**: `src/IPhoneImporter/Forms/ImportForm.cs`

Add these two members:

```csharp
private static bool IsValidYearMonth(string s) =>
    s.Length == 6 && s.All(char.IsDigit) && int.Parse(s[4..]) is >= 1 and <= 12;

private bool ValidateInputs(out string? outputFolder, out DateRangeFilter? filter)
{
    outputFolder = null;
    filter = null;
    _errorLabel.Visible = false;

    var folder = _outputFolderBox.Text.Trim();
    if (string.IsNullOrEmpty(folder))
    {
        _errorLabel.Text = "Output folder is required.";
        _errorLabel.Visible = true;
        return false;
    }

    var from = _fromBox.Text.Trim();
    var to   = _toBox.Text.Trim();

    if (from.Length > 0 && !IsValidYearMonth(from))
    {
        _errorLabel.Text = "From: must be yyyyMM (e.g. 202606).";
        _errorLabel.Visible = true;
        return false;
    }
    if (to.Length > 0 && !IsValidYearMonth(to))
    {
        _errorLabel.Text = "To: must be yyyyMM (e.g. 202606).";
        _errorLabel.Visible = true;
        return false;
    }
    if (from.Length > 0 && to.Length > 0 && string.CompareOrdinal(from, to) > 0)
    {
        _errorLabel.Text = "From must not be later than To.";
        _errorLabel.Visible = true;
        return false;
    }

    outputFolder = folder;
    filter = (from.Length > 0 || to.Length > 0)
        ? new DateRangeFilter(from.Length > 0 ? from : null, to.Length > 0 ? to : null)
        : null;
    return true;
}
```

This mirrors the CLI validation rules exactly (C-004).

---

### T007 — Wire UserSettings

**File**: `src/IPhoneImporter/Forms/ImportForm.cs`

Add the `FormLoad` handler. It pre-fills the output folder field from the last
session:

```csharp
private void ImportForm_Load(object? sender, EventArgs e)
{
    var settings = UserSettings.Load();
    if (!string.IsNullOrEmpty(settings.LastOutputFolder))
        _outputFolderBox.Text = settings.LastOutputFolder;
}
```

Add the `Browse` handler:

```csharp
private void BrowseButton_Click(object? sender, EventArgs e)
{
    using var dlg = new FolderBrowserDialog { Description = "Select output folder" };
    if (!string.IsNullOrEmpty(_outputFolderBox.Text))
        dlg.InitialDirectory = _outputFolderBox.Text;
    if (dlg.ShowDialog(this) == DialogResult.OK)
        _outputFolderBox.Text = dlg.SelectedPath;
}
```

In `StartButton_Click` (T008), save settings **before** starting the import:

```csharp
new UserSettings { LastOutputFolder = outputFolder }.Save();
```

---

### T008 — Implement `StartButton_Click` orchestration

**File**: `src/IPhoneImporter/Forms/ImportForm.cs`

```csharp
private void StartButton_Click(object? sender, EventArgs e)
{
    _errorLabel.Visible = false;
    if (!ValidateInputs(out var outputFolder, out var filter))
        return;

    new UserSettings { LastOutputFolder = outputFolder! }.Save();

    _logBox.Clear();
    _startButton.Enabled = false;
    _startButton.Text = "Running…";
    _progressBar.Style = ProgressBarStyle.Marquee;
    _progressBar.Value = 0;

    var logProgress   = new Progress<string>(AppendLog);
    var countProgress = new Progress<int>(cur => _progressBar.Value = Math.Min(cur, _progressBar.Maximum));

    _ = Task.Run(() => RunImport(outputFolder!, filter, _dryRunCheckBox.Checked, logProgress, countProgress))
            .ContinueWith(_ => Invoke(() =>
            {
                _startButton.Enabled = true;
                _startButton.Text = "Start";
                _progressBar.Style = ProgressBarStyle.Blocks;
            }));
}

private void AppendLog(string message)
{
    _logBox.AppendText(message + Environment.NewLine);
    _logBox.ScrollToCaret();
}
```

**Key points**:
- `Progress<T>` is constructed on the UI thread inside `StartButton_Click`, so it captures the WinForms `SynchronizationContext` — no explicit `Invoke()` needed inside callbacks.
- `ContinueWith` + `Invoke` re-enables the button even if `RunImport` throws.
- `Math.Min(cur, Maximum)` guards against off-by-one during the transition from Marquee to Blocks mode.

---

### T009 — Implement background import

**File**: `src/IPhoneImporter/Forms/ImportForm.cs`

```csharp
private void RunImport(
    string outputFolder,
    DateRangeFilter? filter,
    bool dryRun,
    IProgress<string> logProgress,
    IProgress<int> countProgress)
{
    var repo           = new HistoryRepository();
    var historyService = new ImportHistoryService(repo);
    var deviceService  = new DeviceService();
    var enumerator     = new MediaFileEnumerator();
    var importer       = new FileImporter(historyService);

    try
    {
        using var device = deviceService.Connect();
        var adapter = new MediaDeviceAdapter(device);

        logProgress.Report("Scanning device…");
        var files = enumerator.EnumerateFiles(adapter, filter: filter).ToList();
        logProgress.Report($"Found {files.Count} file(s) — starting import…");

        Invoke(() =>
        {
            _progressBar.Style   = ProgressBarStyle.Blocks;
            _progressBar.Maximum = Math.Max(files.Count, 1);
            _progressBar.Value   = 0;
        });

        var result = importer.Import(
            files,
            outputFolder,
            adapter,
            dryRun,
            onProgress: (file, cur, _) =>
            {
                var verb = dryRun ? "would copy" : "copied";
                logProgress.Report($"{file.FileName} → {verb}");
                countProgress.Report(cur);
            });

        logProgress.Report(
            $"Done. {result.Copied} copied, {result.Failed} failed, {result.Skipped} skipped.");

        foreach (var (fileName, reason) in result.Failures)
            logProgress.Report($"WARN: {fileName} — {reason}");
    }
    catch (DeviceNotFoundException)
    {
        logProgress.Report("Error: no iPhone found. Connect and unlock your iPhone, then try again.");
    }
    catch (DeviceAccessDeniedException)
    {
        logProgress.Report("Error: access denied. Tap \"Trust\" on the iPhone and try again.");
    }
    catch (Exception ex)
    {
        logProgress.Report($"Error: {ex.Message}");
    }
}
```

**Notes**:
- `deviceService.Connect()` returns a `MediaDevice` that implements `IDisposable` — wrap in `using`.
- The `Invoke` call to switch the progress bar to `Blocks` mode must be on the UI thread. Since `RunImport` runs inside `Task.Run`, use `Form.Invoke()` here (this is the one explicit `Invoke` that is unavoidable — it happens mid-method, not in a callback).
- Files with `result.Failed > 0` are reported individually via `result.Failures`.

---

### T010 — Exception handling + Program.cs update + build

**File**: `src/IPhoneImporter/Program.cs`

Add the `FreeConsole` P/Invoke and the no-args GUI branch at the very top of
`Program.cs`, before the existing `var outputOption = ...` line:

```csharp
using System.Runtime.InteropServices;
using System.Windows.Forms;
using IPhoneImporter.Forms;

// Suppress console window in GUI mode (OutputType stays Exe)
[DllImport("kernel32.dll")] static extern bool FreeConsole();

if (args.Length == 0)
{
    FreeConsole();
    Application.EnableVisualStyles();
    Application.SetCompatibleTextRenderingDefault(false);
    Application.Run(new ImportForm());
    return 0;
}

// --- existing CLI code unchanged from this point ---
```

The `using` statements go at the top of the file (before the existing `using
System.CommandLine;` line). `FreeConsole()` must be called before
`Application.EnableVisualStyles()` and before any console output.

**Verify**:
```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

Must produce `Build succeeded.` with `0 Error(s)` and `0 Warning(s)`.

---

## Branch Strategy

- Planning base: `master` (inherits WP01's approved commit)
- Merge target: `master`
- Worktree: assigned by `spec-kitty agent action implement WP02 ...`

---

## Definition of Done

- [ ] `Forms/ImportForm.cs` exists with full layout, validation, settings wiring, orchestration, and background import
- [ ] `Program.cs` no-args branch is added (FreeConsole + Application.Run); existing CLI lines unchanged
- [ ] `dotnet build` exits 0 with 0 errors and 0 warnings
- [ ] Quickstart scenario 1: window opens on `dotnet run` with no args
- [ ] Quickstart scenario 2: `dotnet run -- --help` shows CLI help, no window
- [ ] Quickstart scenario 5: invalid From/To shows error label; import does not start
- [ ] Quickstart scenario 6: output folder persists across restarts
- [ ] T004–T010 marked done via `spec-kitty agent tasks mark-status`
- [ ] WP02 moved to `for_review`

---

## Risks

| Risk | Mitigation |
|------|-----------|
| `FreeConsole()` leaves a brief console flash | Acceptable per plan; OutputType=Exe is a deliberate choice |
| `Progress<T>` callbacks on wrong thread | Construct `Progress<T>` inside `StartButton_Click` (UI thread) — SynchronizationContext is captured automatically |
| `_progressBar.Maximum = 0` when device is empty | Guard: `Math.Max(files.Count, 1)` |
| `FolderBrowserDialog` deprecated in .NET 10 | Use `FolderBrowserDialog` (still works on net10.0-windows); `OpenFolderDialog` is also available if preferred |

---

## Reviewer Guidance

1. **CLI path**: run `dotnet run --project src/IPhoneImporter -- --help`; must show CLI help with no window.
2. **No-args GUI**: run `dotnet run --project src/IPhoneImporter`; must open the window.
3. **Validation**: enter `2026-06` in From; click Start; error label must appear; import must not run.
4. **Inverted range**: enter From=202606 To=202601; Start; error label must say "From must not be later than To."
5. **Empty folder**: leave output folder blank; Start; error label must appear.
6. **Settings**: enter a folder path, Start (or just Browse); close; relaunch — field must pre-fill.
7. **Build**: `dotnet build` must show 0 errors, 0 warnings.
8. **Unchanged files**: confirm via `git diff HEAD -- src/IPhoneImporter/Commands/ src/IPhoneImporter/Services/ src/IPhoneImporter/Models/` — must show nothing.
9. **Thread safety**: no direct UI-control access from inside `Task.Run` body (except via `Invoke` for the progress-bar mode switch in `RunImport`).

## Activity Log

- 2026-06-15T14:00:03Z – claude:sonnet-4-6:implementer:orchestrator – shell_pid=21812 – Assigned agent via action command
- 2026-06-15T14:04:24Z – claude:sonnet-4-6:implementer:orchestrator – shell_pid=21812 – Ready for review: ImportForm implemented, Program.cs wired, dotnet build 0 errors
- 2026-06-15T14:04:48Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=22408 – Started review via action command
- 2026-06-15T14:05:40Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=22408 – Review passed: ImportForm correct, validation works, services called directly, Program.cs CLI unchanged, build clean
