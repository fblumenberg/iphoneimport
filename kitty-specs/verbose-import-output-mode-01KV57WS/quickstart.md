# Quickstart: Testing Verbose Import Output Mode

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Run scenarios

### Verbose import (iPhone connected)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --verbose
```

Expected output during scan:
```
Scanning iPhone...
SCAN  \Internal Storage\DCIM\100APPLE\IMG_0001.HEIC
SCAN  \Internal Storage\DCIM\100APPLE\IMG_0002.HEIC
...
Found 42 files (38 new, 4 already imported)
```

Expected output during import:
```
\Internal Storage\DCIM\100APPLE\IMG_0001.HEIC → C:\Temp\iphone-import\IMG_0001.HEIC
\Internal Storage\DCIM\100APPLE\IMG_0002.HEIC → C:\Temp\iphone-import\IMG_0002.HEIC
...
Done. 38 copied, 0 failed, 4 skipped. Elapsed: 12s
```

### Verbose + dry-run

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --verbose --dry-run
```

Expected: `DRY RUN` prefix on each import line; no files written.

### Non-verbose (unchanged behaviour)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import
```

Expected: progress bar renders as before; no per-file lines.

### Short flag

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import -v
```

Expected: identical to `--verbose`.

## Verify nothing to import

Run verbose twice in a row. Second run should list discovered files (scan lines) but print "Nothing to import." with no import-phase lines.
