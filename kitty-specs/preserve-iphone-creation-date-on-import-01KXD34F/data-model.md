# Data Model: Preserve iPhone Creation Date On Import

No new entities, fields, or state transitions are introduced by this feature. The relevant existing entity is documented below for traceability.

## MediaFile (existing — `src/IPhoneImporter/Models/MediaFile.cs`)

| Field | Type | Notes |
|---|---|---|
| `DeviceFileId` | `string` | Stable identity used for import-history dedupe; unaffected by this feature |
| `FileName` | `string` | Destination file name within the output folder |
| `DevicePath` | `string` | Source path on the device, used by `IMediaDeviceAdapter.DownloadFile` |
| `FileSize` | `long` | Used for `DeviceFileId` construction; unaffected |
| `CreatedAt` | `DateTime?` | **Consumed by this feature.** Already populated by `MediaFileEnumerator` from `IMediaDeviceAdapter.GetFileInfo(path).CreationTime` (the device-reported creation date). This feature is the first consumer that writes this value back out to the destination file's timestamps. |

No changes to this model are required — `CreatedAt` already exists and is already populated at enumeration time. The gap being closed is purely that `FileImporter.Import()` never reads it back out to the file system.

## Validation Rules

- `CreatedAt` may legitimately be `null` (device did not report a creation date for that file). Per FR-003, this is not treated as an error condition — the destination file simply keeps its copy-time timestamps in that case.
- No new validation is added for implausible dates (e.g., far-future timestamps) — out of scope per the spec's Edge Cases section.

## State Transitions

Not applicable — no new state machine or lifecycle is introduced. The change affects only the terminal timestamp values of a file that is already being written during the existing import flow (`FileImporter.Import()`'s per-file try block).
