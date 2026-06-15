# Quickstart: Testing Service Debug Output Mode

## Build

```powershell
dotnet build src/IPhoneImporter/IPhoneImporter.csproj
```

## Run scenarios

### Debug run (iPhone connected)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --debug
```

Expected output (before "Found N files"):
```
DEBUG ROOT  \Internal Storage  [found]
SCAN  \Internal Storage\2024-07-15\IMG_0001.HEIC
SCAN  \Internal Storage\2024-07-15\IMG_0002.HEIC
DEBUG FILE  \Internal Storage\2024-07-15\IMG_0001.HEIC
DEBUG FILE  \Internal Storage\2024-07-15\IMG_0001.AAE
...
Found 42 files (38 new, 4 already imported)
```

Note: `DEBUG FILE` lines appear for ALL files (including `.aae`, `.livp`, etc.);
`SCAN` lines appear only for files that pass the extension filter.

### Debug reveals dynamic discovery walk

Temporarily rename `\Internal Storage` to test the fallback (or unplug/replug iPhone
without trusting). When no known root is found:

```
DEBUG ROOT  \Internal Storage  [not found]
DEBUG DISCOVER  starting walk from \
DEBUG WALK  \Apple iPhone
DEBUG WALK  \Apple iPhone\Internal Storage
...
```

### Debug + dry-run

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import --debug --dry-run
```

Expected: all debug and scan lines appear; import lines show `DRY RUN` prefix; no files written.

### Debug alone implies verbose

`--debug` without `--verbose` should produce identical output to `--debug --verbose`.

### Non-debug run (unchanged)

```powershell
dotnet run --project src/IPhoneImporter -- --output C:\Temp\iphone-import
```

Expected: no `DEBUG` lines; progress bar renders as before.
