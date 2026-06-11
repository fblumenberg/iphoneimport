# Research: iPhone Photo & Video Importer CLI

## Decision 1 — iPhone Connectivity: MediaDevices NuGet (WPD wrapper)

**Decision**: Use the `MediaDevices` NuGet package (by Ralf Beckers) as the .NET interface to the Windows Portable Devices (WPD) COM API.

**Rationale**:
- When a user plugs in an iPhone and taps "Trust This Computer", Windows exposes the device as an MTP (Media Transfer Protocol) portable device via the WPD API.
- `MediaDevices` wraps the raw COM interop with a clean .NET API: `MediaDevice.GetDevices()` returns all connected MTP devices; a device exposes `EnumerateFiles()`, `DownloadFile()`, etc.
- Camera Roll and DCIM contents are accessible at paths like `\Internal Storage\DCIM\100APPLE\` once the device is trusted.
- No iTunes installation required; Apple's USB drivers (installed automatically by Windows on first connection) are sufficient.
- The package targets .NET Standard 2.0, fully compatible with .NET 8.

**Alternatives considered**:
- *Raw `PortableDeviceApiLib` COM interop*: Rejected — requires generating and managing COM interop assemblies, verbose boilerplate, no benefit over the wrapper.
- *`iMobileDevice-net` (libimobiledevice binding)*: Rejected — requires bundling platform-specific native DLLs (`libimobiledevice.dll`, `libplist.dll`, etc.) alongside the executable, violating C-005 (single executable). Provides deeper metadata access but the spec does not require it.

---

## Decision 2 — Import History: JSON File with Atomic Write

**Decision**: Persist import history as a JSON file at `%APPDATA%\iphoneimport\history.json`, written atomically via a temp-file-rename pattern.

**Rationale**:
- The import history is a flat list of records with no relational queries — a JSON file is sufficient.
- `System.Text.Json` (built into .NET 8) handles serialization with no additional dependency.
- Atomic write: serialize to `history.json.tmp`, then `File.Move(tmp, history.json, overwrite: true)`. On NTFS, a rename within the same volume is atomic, so a crash mid-write leaves the previous valid history intact (satisfies NFR-003).
- Deduplication key: `{OriginalFileName}:{FileSize}` (e.g. `IMG_0001.JPG:4194304`). Fast to compute, no file read required, sufficient to identify the same physical file across runs.
- `%APPDATA%` is writable without elevation on all modern Windows versions.

**Alternatives considered**:
- *SQLite*: Rejected — adds a NuGet dependency (`Microsoft.Data.Sqlite`) for a use case that needs no queries beyond a `HashSet<string>` lookup. Unnecessary complexity.
- *In-output-folder marker files*: Rejected — pollutes the user's photo folder and breaks if the user changes `--output` paths between runs.

---

## Decision 3 — CLI Parsing and Output: System.CommandLine + Spectre.Console

**Decision**: Use `System.CommandLine` for argument parsing and `Spectre.Console` for terminal output.

**Rationale**:
- `System.CommandLine` (stable NuGet package, Microsoft-maintained) provides type-safe option/argument binding, automatic `--help` generation, and clean error messages for missing/invalid arguments. It handles the `--output`/`-o`, `--dry-run`, and `--reset` surface cleanly.
- `Spectre.Console` adds a progress bar with file count and transfer display, and colored `WARN`/`ERROR` lines — directly supporting FR-009/FR-010 and the "nice CLI" requirement without manual ANSI code handling.
- Both packages are pure managed .NET assemblies; they do not conflict with single-file publish.

**Alternatives considered**:
- *Manual `args[]` parsing*: Rejected — fragile, no `--help`, poor error messages.
- *`CommandLineParser` NuGet*: Rejected — less actively maintained than `System.CommandLine`; no advantage.
- *`Spectre.Console.Cli`*: Could replace `System.CommandLine` with an integrated approach. Deferred — the two-package split is conventional and keeps concerns separate.
