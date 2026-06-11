# Tasks: iPhone Photo & Video Importer CLI

**Mission**: `iphone-photo-video-importer-cli-01KTVEW8`
**Branch**: `master` → merges into `master`
**Total subtasks**: 20 across 4 work packages

---

## Subtask Index

| ID | Description | WP | Parallel |
|----|-------------|-----|---------|
| T001 | Create solution and project files | WP01 | No | [D] |
| T002 | Add NuGet packages | WP01 | No | [D] |
| T003 | Implement MediaFile model | WP01 | No | [D] |
| T004 | Implement ImportRecord model | WP01 | No | [D] |
| T005 | Implement ImportHistory model | WP01 | No | [D] |
| T006 | Implement HistoryRepository with atomic JSON read/write | WP01 | No | [D] |
| T007 | Unit tests for HistoryRepository | WP01 | No | [D] |
| T008 | Implement DeviceService (WPD device enumeration + error classification) | WP02 | [D] |
| T009 | Implement MediaFileEnumerator (DCIM tree walk, extension filter) | WP02 | [D] |
| T010 | Unit tests for DeviceService and MediaFileEnumerator | WP02 | [D] |
| T011 | Implement ImportHistoryService (dedup lookup + record) | WP03 | [D] |
| T012 | Implement FileImporter (copy loop + per-file error resilience) | WP03 | [D] |
| T013 | Unit tests for ImportHistoryService | WP03 | [D] |
| T014 | Unit tests for FileImporter error resilience | WP03 | [D] |
| T015 | Wire CLI with System.CommandLine (root + options) | WP04 | No | [D] |
| T016 | Implement ImportCommand (orchestrate scan → filter → copy → summary) | WP04 | No | [D] |
| T017 | Implement ResetCommand | WP04 | No | [D] |
| T018 | Add Spectre.Console progress display and colored output | WP04 | No | [D] |
| T019 | Implement exit codes (0 / 1 / 2) | WP04 | No | [D] |
| T020 | Configure self-contained single-file publish in .csproj | WP04 | No | [D] |

---

## Work Packages

### WP01 — Project Scaffold, Models & History Repository

**Goal**: Bootstrap the .NET 8 solution, define the three core domain models, and implement the `HistoryRepository` with atomic JSON persistence. This is the foundation all other WPs depend on.

**Priority**: Critical (blocks WP02 and WP03)
**Estimated prompt size**: ~350 lines
**Independent test**: `dotnet build` succeeds; `HistoryRepository` unit tests pass; JSON round-trips correctly

**Included subtasks**:
- [x] T001 Create solution and project files (WP01)
- [x] T002 Add NuGet packages: MediaDevices, System.CommandLine, Spectre.Console (WP01)
- [x] T003 Implement MediaFile model (WP01)
- [x] T004 Implement ImportRecord model (WP01)
- [x] T005 Implement ImportHistory model (WP01)
- [x] T006 Implement HistoryRepository with atomic JSON read/write (WP01)
- [x] T007 Unit tests for HistoryRepository (WP01)

**Implementation sketch**:
1. Create `IPhoneImporter.sln` with two projects: `src/IPhoneImporter` (console) and `tests/IPhoneImporter.Tests` (xUnit)
2. Add NuGet packages to `src/IPhoneImporter`: `MediaDevices`, `System.CommandLine`, `Spectre.Console`
3. Add xUnit + Moq to test project
4. Implement the three models under `src/IPhoneImporter/Models/`
5. Implement `HistoryRepository` under `src/IPhoneImporter/Infrastructure/` with `%APPDATA%\iphoneimport\` path, `history.json.tmp` → rename atomic write
6. Write xUnit tests covering load, save, crash-resilience (tmp file present on load), and empty/missing file bootstrap

**Dependencies**: None
**Prompt file**: `tasks/WP01-scaffold-models-history.md`

---

### WP02 — MTP Device Layer

**Goal**: Implement the two services that communicate with the iPhone over MTP/WPD: `DeviceService` (detect and connect) and `MediaFileEnumerator` (list all photos and videos). Can start as soon as WP01 is done.

**Priority**: High
**Estimated prompt size**: ~280 lines
**Independent test**: With a real device connected, `DeviceService.GetConnectedIPhone()` returns a device and `MediaFileEnumerator.EnumerateFiles()` yields at least one file. Unit tests pass with mocked device.

**Included subtasks**:
- [x] T008 Implement DeviceService (WP02)
- [x] T009 Implement MediaFileEnumerator (WP02)
- [x] T010 Unit tests for DeviceService and MediaFileEnumerator (WP02)

**Implementation sketch**:
1. `DeviceService.cs`: call `MediaDevice.GetDevices()`, identify iPhone by device description, return null/throw typed exceptions for not-found and access-denied
2. `MediaFileEnumerator.cs`: connect to device, walk `\Internal Storage\DCIM\` recursively, filter by known photo/video extensions (`.jpg`, `.jpeg`, `.heic`, `.png`, `.mp4`, `.mov`, `.m4v`, `.3gp`), yield `MediaFile` records
3. Unit tests with mocked `IMediaDevice` — no physical device needed

**Dependencies**: Depends on WP01
**Parallel opportunity**: Can run in parallel with WP03 once WP01 is complete
**Prompt file**: `tasks/WP02-mtp-device-layer.md`

---

### WP03 — Import Engine

**Goal**: Implement `ImportHistoryService` (dedup and record) and `FileImporter` (the copy loop with per-file error resilience). Can start as soon as WP01 is done, in parallel with WP02.

**Priority**: High
**Estimated prompt size**: ~320 lines
**Independent test**: Unit tests pass — failed copies do not write to history; successful copies write; skips happen for known DeviceFileIds

**Included subtasks**:
- [x] T011 Implement ImportHistoryService (WP03)
- [x] T012 Implement FileImporter (WP03)
- [x] T013 Unit tests for ImportHistoryService (WP03)
- [x] T014 Unit tests for FileImporter error resilience (WP03)

**Implementation sketch**:
1. `ImportHistoryService.cs`: load `HistoryRepository`, build `HashSet<string>` of `DeviceFileId` on construction; `IsAlreadyImported(MediaFile)` checks set; `RecordImport(MediaFile, destPath)` appends record and saves atomically
2. `FileImporter.cs`: accept `IEnumerable<MediaFile>`, for each file check `ImportHistoryService.IsAlreadyImported()`, skip → increment skip count; else attempt copy via `MediaDevice.DownloadFile()`, on success call `RecordImport()`, on any exception catch, emit warning, increment fail count — never rethrow
3. Tests use `Mock<IHistoryRepository>` and `Mock<IMediaDevice>` to verify error resilience

**Dependencies**: Depends on WP01
**Parallel opportunity**: Can run in parallel with WP02 once WP01 is complete
**Prompt file**: `tasks/WP03-import-engine.md`

---

### WP04 — CLI Wiring, Progress & Publish

**Goal**: Wire everything together: `System.CommandLine` argument parsing, `ImportCommand` and `ResetCommand` handlers, `Spectre.Console` progress display, exit codes, and self-contained single-file publish config.

**Priority**: Medium (integration WP — delivers the runnable tool)
**Estimated prompt size**: ~420 lines
**Independent test**: `iphoneimport --help` prints correct usage; `--dry-run` lists files without copying; exit codes are correct for each scenario; `dotnet publish` produces a single `.exe`

**Included subtasks**:
- [x] T015 Wire CLI with System.CommandLine (WP04)
- [x] T016 Implement ImportCommand handler (WP04)
- [x] T017 Implement ResetCommand handler (WP04)
- [x] T018 Add Spectre.Console progress display (WP04)
- [x] T019 Implement exit codes 0 / 1 / 2 (WP04)
- [x] T020 Configure self-contained single-file publish (WP04)

**Implementation sketch**:
1. `Program.cs`: create `RootCommand`, add `--output`/`-o` (required, DirectoryInfo), `--dry-run` (bool flag), and `--reset` (bool flag); wire to `ImportCommand` / `ResetCommand`
2. `ImportCommand.cs`: resolve services, call `DeviceService` (exit 1 on fatal), enumerate files via `MediaFileEnumerator`, drive `FileImporter`, render progress via `Spectre.Console`, print completion summary
3. `ResetCommand.cs`: delete history file, print confirmation
4. Exit code mapping: 0=clean, 1=fatal exception, 2=partial (failCount > 0 after import)
5. Publish config in `.csproj`: `<RuntimeIdentifier>win-x64</RuntimeIdentifier>`, `<PublishSingleFile>true</PublishSingleFile>`, `<SelfContained>true</SelfContained>`

**Dependencies**: Depends on WP02, WP03
**Prompt file**: `tasks/WP04-cli-wiring-publish.md`
