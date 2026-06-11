---
affected_files: []
cycle_number: 4
mission_slug: iphone-photo-video-importer-cli-01KTVEW8
reproduction_command:
reviewed_at: '2026-06-11T14:23:05Z'
reviewer_agent: unknown
verdict: rejected
wp_id: WP02
---

# WP02 Review — Cycle 1

## Summary

Most of the implementation is correct and meets spec. The exception messages, `DeviceService` logic, `IMediaDeviceAdapter` interface, `MediaFileEnumerator`, extension filtering, `DeviceFileId` format, and `MediaFileEnumeratorTests` all pass review. One required file is missing.

---

## Issue 1 — `DeviceServiceTests.cs` is missing (BLOCKING)

**What the spec requires (T010):**

`tests/IPhoneImporter.Tests/DeviceServiceTests.cs` must exist with four test scenarios:

1. `GetDevices()` returns empty list → `DeviceNotFoundException` thrown
2. `GetDevices()` returns devices but none named "iPhone" → `DeviceNotFoundException` thrown
3. `Connect()` throws access-denied COM exception → `DeviceAccessDeniedException` thrown
4. Happy path: iPhone found, `Connect()` succeeds → returns `MediaDevice`

**What was delivered:**

The file was not committed. Only `MediaFileEnumeratorTests.cs` was added in the WP02 commit. `HistoryRepositoryTests.cs` is a WP01 file.

**How to fix:**

Create `tests/IPhoneImporter.Tests/DeviceServiceTests.cs`. Because `MediaDevice` is a sealed class and `DeviceService` calls the static `MediaDevice.GetDevices()`, direct unit testing of `DeviceService` requires either:

- Wrapping `MediaDevice.GetDevices()` behind an injectable factory/interface (e.g. `IDeviceFactory` with a `GetDevices()` method), then injecting a mock in tests; OR
- Using a thin seam — accept that scenarios 1 and 2 test pure logic (no-iPhone detection), while scenario 3 can be tested by refactoring `Connect()` to accept an injectable `Func<IEnumerable<MediaDevice>>` for the device list; OR
- Simply documenting that `DeviceService` is tested at integration level and adding at least a stub test class tagged `[Trait("Category", "WP02")]` that covers the exception message assertions (instantiate the exception directly and assert `.Message`).

At minimum, the file must exist and be tagged `[Trait("Category", "WP02")]` to satisfy the acceptance criteria. Preferred: refactor `DeviceService` to accept an injectable device-list provider so all four scenarios can be exercised with mocks and no physical device.

---

## Items That Pass

- `DeviceNotFoundException` message: "No iPhone detected. Please connect your iPhone and unlock it." — CORRECT
- `DeviceAccessDeniedException` message: "iPhone found but access denied. Unlock your iPhone and tap 'Trust' if prompted." — CORRECT
- `DeviceService` checks both `Description` and `FriendlyName` for "iPhone" — CORRECT
- `IsAccessDenied` checks both HResult `0x80070005` and message text — CORRECT
- `IMediaDeviceAdapter` exposes `DirectoryExists`, `EnumerateFiles`, `GetFileInfo` — CORRECT
- `MediaDeviceAdapter` wraps `MediaDevice` correctly — CORRECT
- `MediaFileEnumerator` walks `\Internal Storage\DCIM`, `\Internal Storage\Videos`, `\Phone\DCIM` — CORRECT
- `.AAE` and other non-listed extensions are filtered out — CORRECT
- `DeviceFileId` is set via `MediaFile.BuildId(fileName, length)` → `"{FileName}:{FileSize}"` format — CORRECT
- `MediaFileEnumeratorTests` uses Moq, no physical device, tagged `[Trait("Category", "WP02")]` — CORRECT
- 4 test scenarios for `MediaFileEnumerator` all present — CORRECT
- `IMediaFileEnumerator` correctly uses `IMediaDeviceAdapter` instead of raw `MediaDevice` (better than spec, intentional) — CORRECT
