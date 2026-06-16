# Specification: Date Range Month Picker

**Mission ID**: 01KV8DSYSKTVM44XNHBJB7MZNY  
**Mission Slug**: date-range-month-picker-01KV8DSY  
**Status**: Draft  
**Target Branch**: master

---

## Overview

The iPhone Importer desktop app currently requires users to type a six-digit `yyyyMM` text string to set the From and To date range for an import. This is error-prone and unfamiliar to non-technical users. This feature replaces the two text boxes with interactive month-granularity date pickers so users can select a year and month visually, without typing.

---

## Goals

- Allow users to select the import date range by choosing a month and year from a picker control, eliminating the need to type a formatted string.
- Preserve the optional nature of both fields: a user who wants to import all media with no date restriction must be able to leave both fields unset.
- Maintain the existing validation rule that the From month must not be later than the To month.

---

## User Scenarios & Testing

### Scenario 1 — Select a bounded date range

1. User opens the app.
2. User clicks the From date picker and selects "January 2024".
3. User clicks the To date picker and selects "June 2025".
4. User clicks Start.
5. **Expected**: Import runs and only files from January 2024 through June 2025 are processed.

### Scenario 2 — No date filter (import everything)

1. User opens the app with both date pickers in their default unset state.
2. User clicks Start without touching the date pickers.
3. **Expected**: Import runs with no date restriction; all media files on the device are candidates.

### Scenario 3 — Only From set (open-ended upper bound)

1. User sets From to "March 2025" but leaves To unset.
2. User clicks Start.
3. **Expected**: Import processes files from March 2025 onward with no upper limit.

### Scenario 4 — From later than To (validation)

1. User sets From to "December 2025" and To to "June 2025".
2. User clicks Start.
3. **Expected**: An error message is displayed and the import does not start.

### Scenario 5 — Clear a previously set date

1. User had previously selected "June 2024" in the From picker.
2. User clears the From picker (restores to unset state).
3. User clicks Start.
4. **Expected**: Import runs with no lower date bound.

---

## Functional Requirements

| ID     | Requirement                                                                                                          | Status   |
|--------|----------------------------------------------------------------------------------------------------------------------|----------|
| FR-001 | The From and To inputs shall be replaced with picker controls that allow selecting a year and month without typing.   | Proposed |
| FR-002 | Each picker shall have a clearly labeled unset / no-filter state that is the default when the app launches.          | Proposed |
| FR-003 | A user shall be able to clear a previously selected month and return the picker to the unset state.                  | Proposed |
| FR-004 | When both pickers have a value, the app shall reject Start with an error if the From month is later than the To month.| Proposed |
| FR-005 | A previously selected date range shall not be persisted across sessions; pickers always open in the unset state.     | Proposed |

---

## Non-Functional Requirements

| ID      | Requirement                                                                                                          | Threshold          | Status   |
|---------|----------------------------------------------------------------------------------------------------------------------|--------------------|----------|
| NFR-001 | The picker controls shall require no more user interactions to set a month than the existing text boxes required to type one. | ≤ 3 clicks/interactions to set a month | Proposed |
| NFR-002 | The picker controls shall be visually consistent with the existing form style and other native Windows controls.      | No custom-drawn UI elements | Proposed |

---

## Constraints

| ID    | Constraint                                                                                   | Status   |
|-------|----------------------------------------------------------------------------------------------|----------|
| C-001 | Date filter granularity remains month-level; day-level precision is out of scope.            | Accepted |
| C-002 | Both From and To fields remain optional; omitting either imposes no bound in that direction. | Accepted |
| C-003 | The internal filter format passed to the import engine continues to use year+month values.   | Accepted |

---

## Success Criteria

1. A non-technical user can set a month-based date range without consulting documentation, within 30 seconds of first seeing the form.
2. Importing with both pickers unset produces the same result as running with no date filter today.
3. The From > To validation error appears consistently whenever the selected From month is later than the selected To month.
4. Zero regression: all existing import and validation behaviours outside the date range fields continue to work correctly.

---

## Assumptions

- The app targets Windows desktop only; cross-platform picker compatibility is not a concern.
- Users are familiar with standard Windows date picker interactions (clicking to open a calendar or spinner).
- The previously saved output folder (from `UserSettings`) is unrelated to this change and is not affected.

---

## Out of Scope

- Day-level date filtering.
- Persisting the selected date range across sessions.
- Any change to the CLI (`--from` / `--to`) arguments, which continue to accept `yyyyMM` strings.
