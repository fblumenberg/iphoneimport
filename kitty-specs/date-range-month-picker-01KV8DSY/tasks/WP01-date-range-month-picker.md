---
work_package_id: WP01
title: Date Range Month Picker — full implementation
dependencies: []
requirement_refs:
- FR-001
- FR-002
- FR-003
- FR-004
- FR-005
planning_base_branch: master
merge_target_branch: master
branch_strategy: Planning artifacts for this feature were generated on master. During /spec-kitty.implement this WP may branch from a dependency-specific base, but completed changes must merge back into master unless the human explicitly redirects the landing branch.
base_branch: kitty/mission-date-range-month-picker-01KV8DSY
base_commit: 42adbe3e779ccc14f4303ac2dbb9c5593172675f
created_at: '2026-06-16T14:47:17.085214+00:00'
subtasks:
- T001
- T002
- T003
- T004
- T005
- T006
shell_pid: "26900"
agent: "claude:sonnet-4-6:reviewer:reviewer"
history:
- date: '2026-06-16'
  event: created
authoritative_surface: src/IPhoneImporter/Forms/
execution_mode: code_change
owned_files:
- src/IPhoneImporter/Forms/ImportForm.cs
tags: []
---

# WP01 — Date Range Month Picker (full implementation)

## Branch Strategy

- **Planning base / worktree base**: `master`
- **Final merge target**: `master`
- Your worktree is allocated by `lanes.json` (computed by `finalize-tasks`). Do not create branches manually.
- Implementation command (no dependencies): `spec-kitty agent action implement WP01 --agent <name>`

---

## Objective

Replace the two free-text `yyyyMM` input boxes in `ImportForm` with `DateTimePicker` controls configured for month/year display. Use the built-in `ShowCheckBox` mechanism for the optional/unset state. Rewrite `ValidateInputs` to read from the pickers, and delete the now-dead `IsValidYearMonth` helper.

**Single file changed**: `src/IPhoneImporter/Forms/ImportForm.cs`  
**No new dependencies** — `DateTimePicker` is part of `System.Windows.Forms`.

---

## Context

The current form uses two `TextBox` controls (`_fromBox`, `_toBox`) that expect the user to type a six-digit `yyyyMM` string. The `IsValidYearMonth` private helper validates format. The `ValidateInputs` method reads the text, validates it, and constructs a `DateRangeFilter(string? from, string? to)`.

After this WP the pickers will:
- Show a drop-down calendar formatted as "MMMM yyyy" (e.g. "June 2026").
- Have a native Windows checkbox on the left; unchecked = no filter, checked = picker value is active.
- Default to unchecked (no date filter) when the app opens.
- Feed the same `DateRangeFilter` model the existing import engine already consumes.

**Existing code to study before starting** (read this file first):  
`src/IPhoneImporter/Forms/ImportForm.cs` — particularly:
- Field declarations (lines 12–20)
- `InitializeComponent` (lines 30–88), especially the `dateRow` block (lines 55–63)
- `IsValidYearMonth` (lines 92–93)
- `ValidateInputs` (lines 95–136)

---

## Subtask T001 — Replace field declarations

**Purpose**: Swap the two `TextBox` field declarations for `DateTimePicker` so the rest of the form can reference the new control type.

**Steps**:

1. In the field declaration block near the top of the class, locate:
   ```csharp
   private TextBox _fromBox = null!;
   private TextBox _toBox   = null!;
   ```

2. Replace with:
   ```csharp
   private DateTimePicker _fromPicker = null!;
   private DateTimePicker _toPicker   = null!;
   ```

**Validation**:
- [ ] `_fromBox` and `_toBox` no longer exist anywhere in the file (use Find All to verify).
- [ ] `_fromPicker` and `_toPicker` are declared with type `DateTimePicker`.

---

## Subtask T002 — Add MakeMonthPicker factory method

**Purpose**: Centralise the repeated picker configuration in one private static helper so both `_fromPicker` and `_toPicker` are identically configured.

**Steps**:

1. Add the following private static method to `ImportForm` (place it near the other private helpers, after `InitializeComponent`):

   ```csharp
   private static DateTimePicker MakeMonthPicker() => new DateTimePicker
   {
       Format       = DateTimePickerFormat.Custom,
       CustomFormat = "MMMM yyyy",
       ShowCheckBox = true,
       Checked      = false,
       Value        = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
       MinDate      = new DateTime(2000, 1, 1),
       Width        = 160,
   };
   ```

**Key properties explained**:
- `Format = Custom` + `CustomFormat = "MMMM yyyy"`: Shows "June 2026" in the control; the calendar drop-down still lets the user navigate months.
- `ShowCheckBox = true`: Adds a native checkbox to the left. Unchecked → date is greyed out → means "no filter".
- `Checked = false`: Default to no filter on app start.
- `Value = new DateTime(...)`: Must be a valid, non-minimum date to avoid exceptions when the checkbox is toggled on; using the current month is a sensible default.
- `MinDate = new DateTime(2000, 1, 1)`: Reasonable lower bound for iPhone photo libraries.
- `Width = 160`: Wider than the old 80-px text boxes to accommodate the month name.

**Validation**:
- [ ] Method compiles without warnings.
- [ ] Method is `private static` (not instance).

---

## Subtask T003 — Update InitializeComponent

**Purpose**: Replace the TextBox controls in the `dateRow` FlowLayoutPanel with the two new DateTimePicker instances.

**Steps**:

1. Locate the `dateRow` block inside `InitializeComponent` (currently around lines 57–63):

   ```csharp
   var dateRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
   _fromBox = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
   _toBox   = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
   _dryRunCheckBox = new CheckBox { Text = "Dry run", AutoSize = true, Checked = false };
   dateRow.Controls.AddRange([_fromBox, new Label { Text = "To:", AutoSize = true, Anchor = AnchorStyles.Left }, _toBox, _dryRunCheckBox]);
   ```

2. Replace with:

   ```csharp
   var dateRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
   _fromPicker = MakeMonthPicker();
   _toPicker   = MakeMonthPicker();
   _dryRunCheckBox = new CheckBox { Text = "Dry run", AutoSize = true, Checked = false };
   dateRow.Controls.AddRange([_fromPicker, new Label { Text = "To:", AutoSize = true, Anchor = AnchorStyles.Left }, _toPicker, _dryRunCheckBox]);
   ```

**Validation**:
- [ ] `_fromBox` and `_toBox` are not referenced in `InitializeComponent`.
- [ ] `MakeMonthPicker()` is called twice — once for each picker.
- [ ] The "To:" label remains between the two pickers.
- [ ] `_dryRunCheckBox` follows the second picker as before.

---

## Subtask T004 — Rewrite ValidateInputs

**Purpose**: Replace all text-box reading and `IsValidYearMonth` calls with picker `Checked`/`Value` reads. Keep the same method signature and return contract.

**Steps**:

1. Locate `ValidateInputs` (currently lines 95–136). The method currently:
   - Reads `_fromBox.Text.Trim()` and `_toBox.Text.Trim()`
   - Calls `IsValidYearMonth` on each
   - Calls `string.CompareOrdinal` to enforce From ≤ To
   - Constructs `DateRangeFilter(from, to)`

2. Replace the date-range section (everything after the output-folder check) with:

   ```csharp
   string? from = _fromPicker.Checked
       ? $"{_fromPicker.Value:yyyyMM}"
       : null;

   string? to = _toPicker.Checked
       ? $"{_toPicker.Value:yyyyMM}"
       : null;

   if (from is not null && to is not null)
   {
       int fromOrd = _fromPicker.Value.Year * 12 + _fromPicker.Value.Month;
       int toOrd   = _toPicker.Value.Year   * 12 + _toPicker.Value.Month;
       if (fromOrd > toOrd)
       {
           _errorLabel.Text    = "From must not be later than To.";
           _errorLabel.Visible = true;
           return false;
       }
   }

   outputFolder = folder;
   filter = (from is not null || to is not null)
       ? new DateRangeFilter(from, to)
       : null;
   return true;
   ```

3. Remove the now-unused `from` and `to` `string` variable reads from `_fromBox`/`_toBox` (there should be none left).

**Key points**:
- `picker.Checked == false` → field is null → no bound in that direction.
- `$"{picker.Value:yyyyMM}"` produces zero-padded "202606" regardless of locale.
- The ordinal comparison `year * 12 + month` is equivalent to the old `string.CompareOrdinal` on `yyyyMM` strings.
- The `DateRangeFilter` constructor signature (`string? from, string? to`) is **unchanged**.

**Validation**:
- [ ] No references to `_fromBox` or `_toBox` remain in `ValidateInputs`.
- [ ] No call to `IsValidYearMonth` remains in `ValidateInputs`.
- [ ] When both pickers unchecked → `filter` is `null`.
- [ ] When only From checked → `filter` has `from` set, `to` null.
- [ ] When From month > To month → error label shown, `return false`.

---

## Subtask T005 — Delete IsValidYearMonth

**Purpose**: Remove the private static helper that validated free-text `yyyyMM` input. It has no remaining callers after T004.

**Steps**:

1. Locate and delete the entire method:
   ```csharp
   private static bool IsValidYearMonth(string s) =>
       s.Length == 6 && s.All(char.IsDigit) && int.Parse(s[4..]) is >= 1 and <= 12;
   ```

**Validation**:
- [ ] The method no longer exists in the file.
- [ ] A text-search for `IsValidYearMonth` returns zero results across the entire solution.

---

## Subtask T006 — Build verification

**Purpose**: Confirm the solution compiles cleanly with no errors and no warnings before submitting for review.

**Steps**:

1. From the repo root, run:
   ```
   dotnet build src/IPhoneImporter/IPhoneImporter.csproj --no-restore -v quiet
   ```

2. Confirm output ends with:
   ```
   Build succeeded.
       0 Warning(s)
       0 Error(s)
   ```

3. If there are errors: fix them before marking this WP complete. Common issues:
   - Remaining references to `_fromBox`/`_toBox` — search and replace.
   - Missing `using System.Windows.Forms;` — should be covered by implicit usings; if not, add explicitly.

**Validation**:
- [ ] `dotnet build` exits 0.
- [ ] 0 errors.
- [ ] 0 warnings.

---

## Definition of Done

- [ ] All six subtasks checked off above.
- [ ] `dotnet build` passes with 0 errors, 0 warnings.
- [ ] No references to `_fromBox`, `_toBox`, or `IsValidYearMonth` remain anywhere in the solution.
- [ ] Manual smoke test:
  - App opens with both pickers unchecked (no date filter default).
  - Checking From picker and selecting a month works; checking To picker and selecting a month works.
  - Setting From later than To and clicking Start shows the error label.
  - Leaving both pickers unchecked and clicking Start does not produce a date-filter error.

---

## Risks

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| `DateTimePicker.Value` throws when `ShowCheckBox` toggled on with bad default date | Low | Explicit `Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)` in factory |
| `dateRow` FlowLayoutPanel overflows horizontally with wider pickers | Medium | Verify at runtime; the `TableLayoutPanel` parent uses `SizeType.Percent` for the input column and should stretch |
| `Checked = false` not respected on initial show | Low | WinForms honours this at construction time; verify in smoke test |

---

## Reviewer Guidance

Focus review on:
1. `MakeMonthPicker` — correct property values (especially `ShowCheckBox`, `Checked`, `Value`).
2. `ValidateInputs` — correct null-propagation when picker is unchecked; correct ordinal comparison.
3. No dead code left (`_fromBox`, `_toBox`, `IsValidYearMonth`).
4. Build passes cleanly.

## Activity Log

- 2026-06-16T14:47:19Z – claude:sonnet-4-6:implementer:implementer – shell_pid=19236 – Assigned agent via action command
- 2026-06-16T14:52:56Z – claude:sonnet-4-6:implementer:implementer – shell_pid=19236 – DateTimePicker controls with ShowCheckBox replace yyyyMM text boxes; ValidateInputs rewritten; IsValidYearMonth deleted; build 0 errors 0 warnings
- 2026-06-16T14:53:15Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=26900 – Started review via action command
- 2026-06-16T14:54:21Z – claude:sonnet-4-6:reviewer:reviewer – shell_pid=26900 – Review passed: DateTimePicker fields replace TextBoxes, MakeMonthPicker factory correct, ValidateInputs uses Checked/Value with ordinal month comparison, IsValidYearMonth deleted, build clean 0 errors 0 warnings, no stray references, only ImportForm.cs changed
