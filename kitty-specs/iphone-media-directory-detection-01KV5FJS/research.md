# Research: iPhone Media Directory Detection Fix

**Phase 0 — completed 2026-06-15**

No external research required. All decisions resolved from codebase inspection and known MTP path structure.

---

## Decision: Primary fix — `\Internal Storage` in `KnownRootFolders`

**Decision**: Use `\Internal Storage` as a known root path (already applied in commit `3ac2b38`). Remove `\Internal Storage\DCIM` and `\Internal Storage\Videos`, which do not exist on iPhone.

**Rationale**: iPhones expose photos and videos directly under `\Internal Storage\yyyyMM_x\` via MTP. There is no `DCIM` subdirectory. The existing `AllDirectories` recursion in `EnumerateFiles` traverses all `yyyyMM_x` subdirectories automatically once the correct root is identified.

**Status**: Already in production code. Addresses FR-001 through FR-004.

**Alternatives considered**:
- Keeping `\Internal Storage\DCIM` and adding `\Internal Storage` — rejected; the DCIM subfolder doesn't exist so the extra known path is dead weight that confuses debug output.
- Enumerating only subdirectories matching `yyyyMM_[_a-z]` — rejected; adds regex complexity with no benefit since `AllDirectories` already handles the recursion correctly and non-photo files are filtered by extension.

---

## Decision: Fallback fix — expand `DiscoverDcim` to find `Internal Storage`

**Decision**: In the dynamic discovery fallback, look for directories named `Internal Storage` (case-insensitive) in addition to `DCIM`. Rename the method `DiscoverMediaRoots` to reflect the broader search.

**Rationale**: `DiscoverDcim` is the fallback used when no known root path is found via `DirectoryExists`. On some configurations the MTP tree may expose `\Apple iPhone\Internal Storage` rather than `\Internal Storage` at the root. In that case `KnownRootFolders` would miss it, and the current fallback (which only finds `DCIM`) would also fail. Expanding the fallback to include `Internal Storage` covers this edge case.

**Alternatives considered**:
- Only rely on `KnownRootFolders` fix — viable for the common case; rejected for FR-005 because the fallback path should also work when `\Internal Storage` is not at the device root.
- Dynamically scan for directories containing `yyyyMM_` subdirectories — rejected; pattern-based heuristics are fragile and expensive (requires reading children of every walked directory).
- Keep method name `DiscoverDcim` — accepted as equally valid; rename is purely cosmetic but improves intent clarity and reduces future confusion.

---

## Decision: No changes outside `MediaFileEnumerator.cs`

**Decision**: All changes confined to `src/IPhoneImporter/Services/MediaFileEnumerator.cs`. No interface, adapter, command, or Program.cs changes.

**Rationale**: The fix is purely about which directory paths are probed and what constitutes a valid media root. The adapter, interface, command layer, and CLI surface are unchanged.
