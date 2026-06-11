# Quickstart: iPhone Photo & Video Importer CLI

## Prerequisites

- Windows 10 or Windows 11
- .NET 8 SDK (for building): https://dotnet.microsoft.com/download/dotnet/8.0
- iPhone with iOS 12+
- Apple USB drivers (installed automatically by Windows on first iPhone connection — no iTunes required)

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Publish (single self-contained exe)

```powershell
dotnet publish src/IPhoneImporter/IPhoneImporter.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o publish/
```

Output: `publish\iphoneimport.exe` — copy anywhere, no .NET runtime required.

## Run: First Import

1. Connect iPhone via USB cable
2. Unlock the iPhone
3. Tap **"Trust"** on the iPhone if prompted
4. Run:

```
iphoneimport --output C:\Photos
```

Expected output:
```
Scanning iPhone...
Found 150 files (150 new, 0 already imported)

[  1/150] IMG_0001.JPG (3.2 MB)
[  2/150] IMG_0002.MOV (45.1 MB)
...

Done. 150 copied, 0 failed, 0 skipped. Elapsed: 3m 22s
```

## Run: Incremental Import

Run the same command again after taking new photos:

```
iphoneimport --output C:\Photos
```

Only photos taken since the last import will be copied.

## Run: Dry Run (preview without copying)

```
iphoneimport --output C:\Photos --dry-run
```

Lists files that would be imported, without copying or updating history.

## Run: Reset History

To re-import everything from scratch:

```
iphoneimport --reset
```

This clears `%APPDATA%\iphoneimport\history.json`. The next run will treat all device files as new.

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success — all eligible files imported (or nothing new) |
| 1 | Fatal error — device not found, access denied, or output folder not writable |
| 2 | Partial success — import completed but one or more files failed |

## Troubleshooting

**"No iPhone detected"** — Ensure the iPhone is connected, unlocked, and the cable supports data transfer (not charge-only).

**"iPhone found but access denied"** — Unlock the iPhone and tap "Trust This Computer" when prompted.

**Individual file warnings** — A `WARN` line means one file could not be copied. The import continues. Failed files are not recorded in history and will be retried next run.
