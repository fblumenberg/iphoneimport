# Quickstart: Testing Import Date Range Filter

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Validation Scenarios

### Scenario 1 — Lower bound only (primary use case)

Import everything from June 2026 onwards, skipping older directories:

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202606 --debug --dry-run
```

Expected `--debug` output (iPhone with `\Internal Storage`):
```
DEBUG ROOT  \Internal Storage  [found]
DEBUG ROOT  \Phone\DCIM  [not found]
DEBUG SKIP  \Internal Storage\202605_a  [date filter]
DEBUG SKIP  \Internal Storage\202604_b  [date filter]
DEBUG FILE  \Internal Storage\202606_a\IMG_0001.HEIC
SCAN  \Internal Storage\202606_a\IMG_0001.HEIC
...
Found N files
DRY RUN: N files would be copied.
```

Key assertions:
- `DEBUG SKIP` lines for all directories before `202606`
- No `DEBUG SKIP` for directories from `202606` onwards
- `SCAN` lines only for files in qualifying directories

### Scenario 2 — Exact month (both bounds set to the same month)

Import only April 2026:

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202604 --to 202604 --debug --dry-run
```

Expected: `SCAN` lines only for files in `202604_*` directories. All others show `DEBUG SKIP`.

### Scenario 3 — Range across multiple months

Import February through May 2026:

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202602 --to 202605 --debug --dry-run
```

Expected: `SCAN` lines for `202602_*` through `202605_*`. `DEBUG SKIP` for anything outside.

### Scenario 4 — No filter (existing behaviour unchanged)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --dry-run
```

Expected: behaviour identical to previous version. No `DEBUG SKIP` lines even with `--debug`.

### Scenario 5 — Invalid format (bad --from value)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 2026-06
```

Expected: immediate exit with error message on stderr:
```
Error: --from '2026-06' is not a valid yyyyMM value (e.g. 202606).
```
Exit code: 1. No import attempted.

### Scenario 6 — Invalid month number

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202613
```

Expected: same immediate error exit. Month `13` is out of range.

### Scenario 7 — Inverted range

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202606 --to 202601
```

Expected: immediate exit with error message on stderr:
```
Error: --from (202606) must not be later than --to (202601).
```
Exit code: 1.

### Scenario 8 — Upper bound only

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --to 202603 --debug --dry-run
```

Expected: `SCAN` lines only for files in directories up to and including `202603_*`.
Directories from `202604` onwards show `DEBUG SKIP`.

### Scenario 9 — DEBUG SKIP does not appear without --debug

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --from 202606 --dry-run
```

Expected: normal progress output only. No `DEBUG SKIP` lines visible. The filter still applies
(only June 2026+ files are enumerated) but diagnostic output is suppressed.
