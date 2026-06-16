# Quickstart: Date Range Month Picker Implementation

**Mission**: date-range-month-picker-01KV8DSY  
**File to change**: `src/IPhoneImporter/Forms/ImportForm.cs`

---

## 1. Field declarations — swap TextBox → DateTimePicker

```csharp
// Remove:
private TextBox _fromBox = null!;
private TextBox _toBox   = null!;

// Add:
private DateTimePicker _fromPicker = null!;
private DateTimePicker _toPicker   = null!;
```

## 2. Control creation helper

Extract a small local helper to avoid repeating the picker configuration:

```csharp
private static DateTimePicker MakeMonthPicker() => new DateTimePicker
{
    Format        = DateTimePickerFormat.Custom,
    CustomFormat  = "MMMM yyyy",
    ShowCheckBox  = true,
    Checked       = false,           // default = "no filter"
    Value         = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1),
    MinDate       = new DateTime(2000, 1, 1),
    Width         = 160,
};
```

## 3. InitializeComponent — replace the date row

In the `dateRow` `FlowLayoutPanel` block, replace the two `TextBox` instantiations:

```csharp
// Remove:
_fromBox = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
_toBox   = new TextBox { Width = 80, MaxLength = 6, PlaceholderText = "yyyyMM" };
dateRow.Controls.AddRange([_fromBox, new Label { Text = "To:", AutoSize = true, ... }, _toBox, _dryRunCheckBox]);

// Add:
_fromPicker = MakeMonthPicker();
_toPicker   = MakeMonthPicker();
dateRow.Controls.AddRange([_fromPicker, new Label { Text = "To:", AutoSize = true, Anchor = AnchorStyles.Left }, _toPicker, _dryRunCheckBox]);
```

## 4. ValidateInputs — read from pickers

```csharp
// Remove the two IsValidYearMonth checks and the string CompareOrdinal check.
// Replace with:

string? from = _fromPicker.Checked ? $"{_fromPicker.Value:yyyyMM}" : null;
string? to   = _toPicker.Checked   ? $"{_toPicker.Value:yyyyMM}"   : null;

if (from is not null && to is not null)
{
    int fromInt = _fromPicker.Value.Year * 12 + _fromPicker.Value.Month;
    int toInt   = _toPicker.Value.Year   * 12 + _toPicker.Value.Month;
    if (fromInt > toInt)
    {
        _errorLabel.Text    = "From must not be later than To.";
        _errorLabel.Visible = true;
        return false;
    }
}

outputFolder = folder;
filter = (from is not null || to is not null) ? new DateRangeFilter(from, to) : null;
return true;
```

## 5. Remove IsValidYearMonth

Delete the private static `IsValidYearMonth` method — it has no remaining callers.

---

## Checklist for implementer

- [ ] `_fromBox` / `_toBox` declarations removed
- [ ] `_fromPicker` / `_toPicker` declarations added
- [ ] `MakeMonthPicker()` helper present (private static)
- [ ] `dateRow` uses the two new pickers
- [ ] `ValidateInputs` reads `Checked` + `Value` (no string parsing)
- [ ] `IsValidYearMonth` deleted
- [ ] App compiles with 0 errors
- [ ] Manual: default state — both pickers unchecked, Start runs without date filter
- [ ] Manual: checking From only → open-ended lower bound
- [ ] Manual: From later than To → error label shown, Start blocked
