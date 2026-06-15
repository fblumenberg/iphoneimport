# Quickstart: Testing iPhone Media Directory Detection Fix

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Validation Scenarios

### Scenario 1 — Primary path with iPhone connected

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --debug --dry-run
```

Expected `--debug` output (before "Found N files"):
```
DEBUG ROOT  \Internal Storage  [found]
DEBUG ROOT  \Phone\DCIM  [not found]
DEBUG FILE  \Internal Storage\202606_a\IMG_0001.HEIC
DEBUG FILE  \Internal Storage\202606_a\IMG_0001.AAE
SCAN  \Internal Storage\202606_a\IMG_0001.HEIC
...
Found N files (M new, K already imported)
DRY RUN ...
```

Key assertions:
- `DEBUG ROOT  \Internal Storage  [found]` — the fixed root path is found
- No `DEBUG DISCOVER` line — fallback not triggered
- `DEBUG FILE` lines appear for ALL device files, including `.aae`, `.livp`, etc.
- `SCAN` lines appear only for files passing the extension filter
- Files from all `yyyyMM_x` subdirectories are listed

### Scenario 2 — Multiple month directories

If your device has photos from multiple months (e.g., `202604_a`, `202605_a`, `202606_a`), verify that scan lines appear for files from all directories:

```
SCAN  \Internal Storage\202604_a\IMG_0001.HEIC
...
SCAN  \Internal Storage\202605_a\IMG_0100.HEIC
...
SCAN  \Internal Storage\202606_a\IMG_0250.HEIC
```

### Scenario 3 — No DCIM path in debug output

Verify that no `DEBUG ROOT  \Internal Storage\DCIM` or `DEBUG ROOT  \Internal Storage\Videos` lines appear. The fix removes these stale paths.

### Scenario 4 — Fallback discovery finds `Internal Storage` (after fix)

This scenario tests the updated `DiscoverMediaRoots` fallback. It only triggers when `\Internal Storage` is not at the device root (edge case: device label prefix like `\Apple iPhone\Internal Storage`).

When fallback is active, expected output:
```
DEBUG ROOT  \Internal Storage  [not found]
DEBUG ROOT  \Phone\DCIM  [not found]
DEBUG DISCOVER  starting walk from \
DEBUG WALK  \Apple iPhone
DEBUG WALK  \Apple iPhone\Internal Storage
SCAN  \Apple iPhone\Internal Storage\202606_a\IMG_0001.HEIC
```

### Scenario 5 — Non-debug run (regression check)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import
```

Expected: progress bar renders, files are discovered and imported, no debug lines.
