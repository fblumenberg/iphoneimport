# Research: Date Range Month Picker

**Mission**: date-range-month-picker-01KV8DSY  
**Date**: 2026-06-16

## Decision 1 — Control for month-granularity selection

**Decision**: Use `System.Windows.Forms.DateTimePicker`  
**Rationale**: Already available in the project's `net10.0-windows` / WinForms target. Setting `Format = DateTimePickerFormat.Custom` and `CustomFormat = "MMMM yyyy"` makes the control display and accept only month + year. The calendar drop-down still shows a full monthly grid, which is the standard Windows UX for month selection.  
**Alternatives considered**:  
- `MonthCalendar` — shows a full calendar grid inline, takes more vertical space, and does not have a compact drop-down mode suitable for a row in a `TableLayoutPanel`.  
- Custom control — unnecessary; `DateTimePicker` satisfies all requirements without extra code.

## Decision 2 — Representing the "unset / no filter" state

**Decision**: `DateTimePicker.ShowCheckBox = true`, default `Checked = false`  
**Rationale**: The `ShowCheckBox` property adds a native Windows checkbox to the left of the date display. When unchecked the date text is greyed out and the control returns `Checked = false`; when checked the user has actively selected a month. This maps directly to the spec's requirement that both fields be optional with a visible "no filter" default — no extra buttons or labels required.  
**Alternatives considered**:  
- Separate "Clear" button — adds a control per field, more surface area, more layout complexity.  
- External checkbox to enable/disable — same extra-control cost; `ShowCheckBox` is the idiomatic built-in equivalent.

## Decision 3 — Extracting yyyyMM from a checked picker

**Decision**: Read `Value.Year` and `Value.Month` directly and format as `$"{picker.Value:yyyyMM}"`  
**Rationale**: `DateTimePicker.Value` is always a valid `DateTime` when `Checked == true`. The `yyyyMM` custom format string produces the zero-padded six-digit string the existing `DateRangeFilter` model expects.  
**Alternatives considered**: Parsing `Text` — fragile; depends on locale and `CustomFormat` string. Reading `.Value` directly is locale-independent.

## Decision 4 — From ≤ To validation

**Decision**: Compare `picker.Value.Year * 12 + picker.Value.Month` for each enabled picker  
**Rationale**: A single integer comparison that is month-exact, avoiding string parsing. Mirrors the existing `string.CompareOrdinal` logic but operates on numeric values.  
**Alternatives considered**: String comparison of the extracted `yyyyMM` values — equivalent, but the numeric comparison is clearer in intent.

## Decision 5 — Removal of `IsValidYearMonth`

**Decision**: Delete the `IsValidYearMonth` helper from `ImportForm.cs`  
**Rationale**: The helper validates free-text `yyyyMM` input. With pickers, the control guarantees structural validity; the helper becomes dead code.  
**Alternatives considered**: Keep the helper for unit test coverage — not warranted; validation logic changes entirely and the helper has no new callers.
