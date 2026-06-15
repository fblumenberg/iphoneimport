# Research: Verbose Import Output Mode

**Phase 0 — completed 2026-06-15**

No external research required. All decisions resolved from codebase inspection.

---

## Decision: Verbose output confined to the command layer

**Decision**: All verbose output is handled in `ImportCommand`, not in service classes.

**Rationale**: `ImportCommand` already holds all the information required — the enumerator results, the output folder (and therefore the destination path formula), and the `onProgress` callback. Pushing verbosity into `IMediaFileEnumerator` or `IFileImporter` would add a presentational concern to business-logic interfaces with no benefit.

**Alternatives considered**:
- Add an `IOutputWriter` abstraction injected into services — rejected; over-engineered for a single flag.
- Add per-event callbacks to `IMediaFileEnumerator` — rejected; the command already iterates the enumerator and can print inline.

---

## Decision: Progress bar suppressed when verbose

**Decision**: When `--verbose` is active, the `AnsiConsole.Progress()` block is bypassed. Per-file lines serve as the progress signal.

**Rationale**: Spectre.Console's progress renderer owns the cursor and will overwrite or corrupt interleaved `MarkupLine` calls. Suppressing the bar avoids terminal rendering issues and keeps the output readable for piping or logging.

**Alternatives considered**:
- Print verbose lines alongside the progress bar — rejected; Spectre.Console does not support arbitrary line output inside a live progress context without flickering.
- Buffer verbose lines and print after progress completes — rejected; defeats the real-time requirement (NFR-001).

---

## Decision: `Markup.Escape` on paths

**Decision**: All device paths and destination paths are wrapped with `Markup.Escape` before being passed to `AnsiConsole.MarkupLine`.

**Rationale**: iPhone filenames and MTP paths can contain characters that Spectre.Console interprets as markup (e.g., `[` from bracketed shot names). Without escaping, these would silently corrupt output or throw a `MarkupException`.

---

## Decision: Destination path formula

**Decision**: Destination path in verbose output is `Path.Combine(outputFolder, file.FileName)` — the same formula used inside `FileImporter`.

**Rationale**: `ImportCommand` already knows `outputFolder` and `file.FileName`. The formula is not expected to diverge. If `FileImporter` ever gains a more complex path strategy (e.g., date-based subdirectories), the verbose output would need to be revisited — noted in `plan.md`.
