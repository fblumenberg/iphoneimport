# Quickstart: Testing Windows Forms Import GUI

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Scenario 1 — GUI launches on no args

```powershell
dotnet run --project src/IPhoneImporter
```

Expected:
- A window titled "iPhone Importer" opens.
- No console window is visible (or a brief flash that disappears).
- Output folder field is empty (first run) or pre-filled with the last-used path.

## Scenario 2 — CLI unchanged

```powershell
dotnet run --project src/IPhoneImporter -- --help
```

Expected: normal System.CommandLine help output in the terminal; no GUI window.

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\photos --dry-run
```

Expected: existing console output, progress bar in terminal, no GUI window.

## Scenario 3 — Happy path import via GUI (iPhone required)

1. Connect iPhone and unlock it.
2. Launch without args (double-click or `dotnet run --project src/IPhoneImporter`).
3. Click Browse, select an output folder.
4. Leave From and To empty. Tick "Dry run".
5. Click Start.
6. Progress bar moves through indeterminate "Scanning…" then switches to file count.
7. Log shows each file name.
8. Completion line: "Done. N copied, 0 failed, M skipped."
9. Start button re-enables.

## Scenario 4 — Date range filter

1. Launch GUI.
2. Enter output folder.
3. Enter `202601` in From, `202606` in To. Tick "Dry run".
4. Click Start.
5. Only files from `202601_*` to `202606_*` directories appear in the log.

## Scenario 5 — Validation errors

```
From field:  "2026-06"  → error: "From: must be yyyyMM (e.g. 202606)"
From field:  "202606", To field: "202601"  → error: "From must not be later than To."
Output folder empty → error: "Output folder is required."
```
Import must not start; error label must appear near the relevant control.

## Scenario 6 — Last-used folder remembered

1. Run GUI, enter `D:\Photos`, start an import (or just click Browse and select).
2. Close window.
3. Re-launch — output folder field pre-fills with `D:\Photos`.

Settings file location:
```
%LOCALAPPDATA%\IPhoneImporter\settings.json
```
