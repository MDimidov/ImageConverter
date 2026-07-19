# Safe Original File Replacement

Phase 8 presets, batch rename, transforms and watermarking do not weaken replacement. Imported destructive settings still require explicit confirmation. For cross-format replacement, the verified smaller output is moved beside the source under a conflict-safe name, verified again, and only then is the old source deleted. Backup completes first when enabled. RAW sources are never renamed or replaced.

Phase 3 adds optional original replacement for JPEG, PNG, WebP, and TIFF.

Replacement is disabled by default. Enabling it requires explicit confirmation before the batch starts.

Phase 7 does not bypass these rules. Hard Limit must be satisfied by the verified final file before replacement is evaluated. Best Effort misses remain explicit warnings, and minimum-reduction rules still apply.

## Supported Replacement Scope

Supported:

- same-format/same-extension JPEG replacement;
- same-format/same-extension PNG replacement;
- same-format/same-extension WebP replacement;
- same-format/same-extension TIFF replacement.
- same-format/same-extension HEIC replacement only when HEIC decode and encode support are both available and every existing verification, backup, and policy check passes.

Animation rules:

- ExportFrames never replaces the source;
- FirstFrameOnly replacement requires explicit `AllowAnimationLoss` and confirmation;
- preserved same-format animation requires successful multi-frame verification before normal size/backup checks.

Rejected in this phase:

- RAW files;
- SVG;
- HEIF-to-HEIC or HEIC-to-HEIF replacement;
- GIF or animated inputs;
- unsupported formats;
- transparent input converted to JPEG unless transparency loss is explicitly allowed;
- any output that cannot be verified.

## Algorithm

1. Validate source path and source format.
2. Capture original file size and timestamps.
3. Encode to a unique temporary file.
4. Close and release image resources.
5. Verify the temporary output exists, is non-empty, reopens, has valid dimensions, and matches the expected format.
6. Move the verified file to the normal `Converted` output path.
7. Evaluate replacement policy.
8. If rejected, retain the converted output and leave the original untouched.
9. If accepted and backups are enabled, copy the source to a backup path and verify backup size.
10. Check cancellation immediately before replacement.
11. Use Windows `File.Replace(converted, original, null, ignoreMetadataErrors: true)`.
12. Verify the final source path exists and is non-empty.
13. Restore timestamps when configured.

## Backup Behavior

The default backup mode is a sibling folder named `Backup`.

```text
SourceFolder/
  photo.jpg
  Backup/
    photo.jpg
```

Existing backups are never overwritten. Conflicts are renamed:

```text
photo.jpg
photo_1.jpg
photo_2.jpg
```

Backups are not automatically deleted in Phase 3.

## Atomicity and Limitations

The replacement service uses Windows `File.Replace`, which is the primary safe same-volume operation available through .NET for replacing an existing file path. It avoids delete-then-move as the primary algorithm.

Phase 3 does not claim cross-platform replacement guarantees. Cross-extension replacement is rejected because changing the final extension and removing the old source cannot be guaranteed with the same tested atomic operation in the current workflow.

If backup creation, verification, cancellation, path validation, output verification, or replacement fails, the original source file is preserved.

NEF and CR2 receive stronger Phase 6 protection: Core rejects detected RAW formats regardless of global settings or caller hints, Infrastructure rejects `.nef`/`.cr2` defensively before backup, and raster output remains only in `Converted`. No RAW-only backup is created because replacement is never attempted.
