# Tasks: Date Range Month Picker

**Mission**: date-range-month-picker-01KV8DSY  
**Branch**: `master` → `master`  
**Generated**: 2026-06-16

---

## Subtask Index

| ID   | Description                                                                 | WP   | Parallel |
|------|-----------------------------------------------------------------------------|------|----------|
| T001 | Replace `_fromBox`/`_toBox` TextBox field declarations with DateTimePicker  | WP01 | —        | [D] |
| T002 | Add `MakeMonthPicker()` private static factory method                       | WP01 | —        | [D] |
| T003 | Update `InitializeComponent` — swap TextBox controls in dateRow for pickers | WP01 | —        | [D] |
| T004 | Rewrite `ValidateInputs` to read `Checked`/`Value` from pickers             | WP01 | —        | [D] |
| T005 | Delete `IsValidYearMonth` helper (dead code after T004)                     | WP01 | —        | [D] |
| T006 | Build verification — 0 errors, 0 warnings                                  | WP01 | —        | [D] |

---

## WP01 — Date Range Month Picker (full implementation)

**File**: `kitty-specs/date-range-month-picker-01KV8DSY/tasks/WP01-date-range-month-picker.md`  
**Priority**: High (only WP — MVP is the whole feature)  
**Estimated prompt size**: ~360 lines  
**Dependencies**: none

### Summary

Replace the two `yyyyMM` text boxes in `ImportForm` with `DateTimePicker` controls configured for month/year display and the native `ShowCheckBox` optional-state mechanism. Rewrite `ValidateInputs` to read picker state instead of parsing text. Delete the now-dead `IsValidYearMonth` helper.

### Subtasks

- [x] T001 Replace `_fromBox`/`_toBox` TextBox field declarations with DateTimePicker (WP01)
- [x] T002 Add `MakeMonthPicker()` private static factory method (WP01)
- [x] T003 Update `InitializeComponent` — swap TextBox controls in dateRow for pickers (WP01)
- [x] T004 Rewrite `ValidateInputs` to read `Checked`/`Value` from pickers (WP01)
- [x] T005 Delete `IsValidYearMonth` helper (dead code after T004) (WP01)
- [x] T006 Build verification — 0 errors, 0 warnings (WP01)

### Implementation Notes

- All changes are confined to `src/IPhoneImporter/Forms/ImportForm.cs`.
- The `DateRangeFilter(string? from, string? to)` contract and CLI args are unchanged.
- `ShowCheckBox = true` / `Checked = false` is the standard Windows pattern for optional pickers.
- Month extraction: `$"{picker.Value:yyyyMM}"` produces the zero-padded six-digit string.
- From ≤ To check: compare `year * 12 + month` for each enabled picker.

### Risks

- `DateTimePicker` default date must be set to a valid `DateTime` (not `DateTime.MinValue`) to avoid runtime exceptions when `ShowCheckBox` is toggled.
- The `dateRow` `FlowLayoutPanel` must be wide enough to accommodate the wider pickers (~160 px each vs ~80 px text boxes). Verify layout at runtime.
