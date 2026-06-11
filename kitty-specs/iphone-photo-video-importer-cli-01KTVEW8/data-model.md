# Data Model: iPhone Photo & Video Importer CLI

## MediaFile

Represents a photo or video discovered on the connected iPhone. Populated during the DCIM tree walk; never persisted.

| Field | Type | Notes |
|-------|------|-------|
| DeviceFileId | string | Composite dedup key: `{FileName}:{FileSize}` — e.g. `IMG_0001.JPG:4194304` |
| FileName | string | Original filename on device, e.g. `IMG_0001.JPG` |
| DevicePath | string | Full path on device, e.g. `\Internal Storage\DCIM\100APPLE\IMG_0001.JPG` |
| FileSize | long | Size in bytes |
| CreatedAt | DateTime? | Creation timestamp from device metadata; nullable (not always exposed via MTP) |

**Validation rules**: `FileName` and `DevicePath` must be non-empty. `FileSize` must be ≥ 0.

---

## ImportRecord

Written to the import history after a file is successfully copied to the output folder.

| Field | Type | Notes |
|-------|------|-------|
| DeviceFileId | string | Matches `MediaFile.DeviceFileId` — primary lookup key |
| OriginalFileName | string | Original filename from device |
| DestinationPath | string | Absolute path of the copied file on Windows |
| ImportedAt | DateTimeOffset | UTC timestamp of the successful import |
| FileSize | long | Size in bytes — part of the dedup key |

**Constraint**: A record is only written after `File.Move` / download completes without error (FR-015). Failed transfers are never recorded.

---

## ImportHistory

The JSON root object persisted at `%APPDATA%\iphoneimport\history.json`.

| Field | Type | Notes |
|-------|------|-------|
| Version | int | Schema version. Currently `1`. Used for future migration. |
| Records | List\<ImportRecord\> | All successfully imported files across all runs |

**Persistence**:
- Read at startup into a `HashSet<string>` of `DeviceFileId` values for O(1) lookup.
- Written atomically: serialize to `%APPDATA%\iphoneimport\history.json.tmp`, then rename to `history.json` (overwrites).
- The directory `%APPDATA%\iphoneimport\` is created on first run if absent.

**Example JSON**:
```json
{
  "version": 1,
  "records": [
    {
      "deviceFileId": "IMG_0001.JPG:4194304",
      "originalFileName": "IMG_0001.JPG",
      "destinationPath": "C:\\Photos\\IMG_0001.JPG",
      "importedAt": "2026-06-11T13:00:00Z",
      "fileSize": 4194304
    }
  ]
}
```

---

## State Transitions

```
MediaFile discovered
       │
       ▼
DeviceFileId in history?
  ├─ YES → skip (counted as "already imported")
  └─ NO  → attempt copy
              ├─ Success → write ImportRecord to history → count as "copied"
              └─ Failure → log WARN, do NOT write record → count as "failed"
                           (file will be retried on next run)
```
