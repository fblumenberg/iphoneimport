# Implementation Plan: Date Range Month Picker

**Branch**: `master` | **Date**: 2026-06-16 | **Spec**: [spec.md](spec.md)  
**Input**: `kitty-specs/date-range-month-picker-01KV8DSY/spec.md`

## Summary

Replace the two free-text `yyyyMM` input boxes in `ImportForm` with `DateTimePicker` controls configured for month/year display (`CustomFormat = "MMMM yyyy"`) and the built-in `ShowCheckBox` mechanism to represent the optional/unset state. No new dependencies, no model changes — this is a pure UI layer change inside a single file.

## Technical Context

**Language/Version**: C# 13 / .NET 10  
**Primary Dependencies**: System.Windows.Forms (built-in, net10.0-windows)  
**Storage**: N/A  
**Testing**: xUnit — existing unit tests cover validation logic; UI interactions are manual  
**Target Platform**: Windows desktop (win-x64)  
**Project Type**: Single WinForms application  
**Performance Goals**: N/A — UI control swap with no throughput requirement  
**Constraints**: Must preserve existing `DateRangeFilter(string? from, string? to)` contract; CLI `--from`/`--to` args are out of scope  
**Scale/Scope**: One form, one file changed

## Charter Check

*Skipped — no charter file present.*

## Project Structure

### Documentation (this feature)

```
kitty-specs/date-range-month-picker-01KV8DSY/
├── plan.md          ← this file
├── research.md      ← Phase 0 output
├── quickstart.md    ← Phase 1 output
└── tasks/           ← populated by /spec-kitty.tasks
```

### Source Code

```
src/IPhoneImporter/
├── Forms/
│   └── ImportForm.cs          ← only file that changes
└── Models/
    └── DateRangeFilter.cs     ← unchanged (string-based contract)

tests/IPhoneImporter.Tests/    ← validation logic tests may need updates
```

## Design Decisions

| Decision | Choice | Rationale |
|----------|--------|-----------|
| Control type | `DateTimePicker` | Native WinForms, no extra packages |
| Month-only display | `Format = Custom`, `CustomFormat = "MMMM yyyy"` | Shows "June 2026", hides day |
| Unset / no-filter state | `ShowCheckBox = true`, default `Checked = false` | Native Windows pattern; greyed-out = no bound |
| Default date value | First day of current month | Sensible starting point when user enables a picker |
| Validation simplification | Remove `IsValidYearMonth` helper | Pickers always produce structurally valid dates |
| From ≤ To check | Compare `year * 12 + month` of each picker | Same semantic as before, now on picker values |

## Implementation Phases

### Phase 0 — Research (complete)
See `research.md`.

### Phase 1 — Design (complete)
See `quickstart.md` for the concrete implementation pattern.

### Phase 2 — Work packages (via `/spec-kitty.tasks`)

Expected WPs:
- **WP01**: Swap TextBox controls for DateTimePicker in `ImportForm` (declaration, layout, creation)
- **WP02**: Update `ValidateInputs` to read from pickers and remove `IsValidYearMonth`
- **WP03**: Update or add unit tests for the revised validation logic

## Complexity Tracking

No charter violations. No new abstractions introduced.
