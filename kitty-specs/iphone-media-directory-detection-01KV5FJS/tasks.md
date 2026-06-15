# Tasks: iPhone Media Directory Detection Fix

**Mission**: `iphone-media-directory-detection-01KV5FJS`
**Branch**: `master` → merges into `master`
**Generated**: 2026-06-15

---

## Subtask Index

| ID   | Description                                                                                       | WP   | Parallel |
|------|---------------------------------------------------------------------------------------------------|------|----------|
| T001 | Verify `KnownRootFolders` = `[\Internal Storage, \Phone\DCIM]`; add `yyyyMM_x` comment          | WP01 | —        | [D] |
| T002 | Rename `DiscoverDcim` → `DiscoverMediaRoots`; update call site and comment in `ResolveRoots`     | WP01 | —        | [D] |
| T003 | Add `Internal Storage` to directory name check in `DiscoverMediaRoots`; build verification       | WP01 | —        | [D] |
| T004 | Emit `DEBUG WARN` via `onDebug` in `ResolveRoots` when no media root is found (FR-006)           | WP01 | —        | [D] |

---

## Work Packages

### WP01 — iPhone Media Root Discovery (~200 lines)

**Goal**: Fix `MediaFileEnumerator.cs` to correctly identify the iPhone's media storage root (`\Internal Storage`) instead of looking for a `DCIM` subdirectory that does not exist on iPhone.

**Priority**: P1 (the feature is broken without this fix)
**Dependencies**: none
**Estimated prompt size**: ~200 lines

**Included subtasks**:
- [x] T001 Verify `KnownRootFolders` = `[\Internal Storage, \Phone\DCIM]`; add `yyyyMM_x` inline comment (WP01)
- [x] T002 Rename `DiscoverDcim` → `DiscoverMediaRoots`; update call site and comment in `ResolveRoots` (WP01)
- [x] T003 Add `Internal Storage` to name check in `DiscoverMediaRoots`; run `dotnet build` (WP01)
- [x] T004 Emit `DEBUG WARN  no media storage root found on device` via `onDebug` in `ResolveRoots` when discovered list is empty (FR-006) (WP01)

**Implementation sketch**:
1. Open `src/IPhoneImporter/Services/MediaFileEnumerator.cs`
2. Confirm/correct `KnownRootFolders` (T001)
3. Rename `DiscoverDcim` throughout the file (T002)
4. Expand the `if` condition in the renamed method (T003)
5. Build and verify

**Parallel opportunities**: None — all 3 subtasks touch the same file sequentially.

**Dependencies**: None

**Risks**:
- The partial fix (`3ac2b38`) already applied Change 1 (`KnownRootFolders`). The implementing worktree branches from `master` which includes this commit — the agent must verify it is present rather than reapplying blindly.
- `DiscoverDcim` is a private method with one declaration and one recursive call site inside itself. Both must be renamed.
- The `if` condition in `DiscoverDcim`/`DiscoverMediaRoots` uses `string.Equals` with `OrdinalIgnoreCase` — the same comparison must be used for `Internal Storage`.

**Prompt file**: [tasks/WP01-iphone-media-root-discovery.md](tasks/WP01-iphone-media-root-discovery.md)
