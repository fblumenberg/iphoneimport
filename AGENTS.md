# Agent guide

## Project

- `IPhoneImporter.sln` contains a Windows-only .NET 10 application and an xUnit test project. Use a Windows host with the .NET 10 SDK for building and testing.
- The application imports photos and videos from a connected phone through `MediaDevices`. Running `iphoneimport` with no arguments opens the WinForms GUI; CLI arguments select the command-line path. A real device is only needed for manual end-to-end checks.
- `src/IPhoneImporter/Program.cs` wires CLI options and services. `Forms/ImportForm.cs` is the GUI. `Commands/` handles CLI presentation; `Services/` contains device discovery, enumeration, import, and history logic; `Infrastructure/` stores JSON history in `%APPDATA%\iphoneimport\history.json`; `Models/` holds shared data types.

## Development

- Keep CLI and GUI behavior aligned when changing shared import semantics. Put device and file logic in services rather than duplicating it in the UI.
- Preserve dry-run behavior (no copies or history updates), duplicate detection, per-file failure handling, date-range filtering, and device creation timestamps when changing the import path.
- Use the existing service interfaces and `IMediaDeviceAdapter` for tests so ordinary tests do not require a connected phone. Tests live in `tests/IPhoneImporter.Tests/` and use xUnit, Moq, and FluentAssertions.
- Run `dotnet test IPhoneImporter.sln` for validation. For a release binary, use `dotnet publish src/IPhoneImporter/IPhoneImporter.csproj -c Release`; the project is configured for a self-contained, single-file `win-x64` publish. Avoid treating `dist/` or `publish/` as source.

## Spec Kitty and repository history

- This repository was developed with Claude and Spec Kitty. Existing feature records are in `kitty-specs/<mission>/` (`spec.md`, `plan.md`, `tasks.md`, and work-package files). Consult the relevant mission before changing behavior and keep its acceptance criteria in mind.
- Spec Kitty configuration and charter live under `.kittify/`. The Claude-specific orientation is in `.claude/CLAUDE.md` (the `.claude/` directory is gitignored). Its recorded state says migration is required before starting new Spec Kitty missions; check the installed CLI and project state before using that workflow.
- Do not hand-edit generated Spec Kitty status/event files or migration metadata. Do not start a mission or run a repository upgrade for an ordinary code change unless the task calls for the Spec Kitty workflow.
- Keep changes focused, add or adjust relevant tests for behavior changes, and report any validation that could not run. Do not commit or merge unless explicitly requested.
