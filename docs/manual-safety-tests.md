# Manual Safety Test Checklist

- In target-size Hard Limit mode, verify an oversized candidate is never finalized or used for replacement; Best Effort misses must remain visible and minimum-reduction policy must still reject insufficient savings.
- Cancel during target search and confirm the source hash is unchanged and `%TEMP%/ImageConverter/optimization` contains no job trials.

For animated sources also run `manual-animation-tests.md`: ExportFrames must never replace a source, FirstFrameOnly requires explicit animation-loss approval, and preserved same-format replacement validates frame count.

Run these checks with disposable files only.

- Same-format JPEG replacement creates a backup and replaces the original only after confirmation.
- Replacement is skipped when the output is larger.
- Replacement is skipped when the minimum reduction threshold is not reached.
- Backup folder is created before replacement.
- Existing backup conflict creates `photo_1.jpg`, `photo_2.jpg`, and does not overwrite existing backups.
- Cancellation before replacement preserves the original.
- Locked source file fails safely and preserves the original.
- Read-only source file fails safely or preserves attributes without deleting the original.
- Denied backup folder prevents replacement.
- Disk-write failure, where practical, preserves the original.
- Transparent PNG to JPEG replacement is rejected by default.
- Application restart keeps replacement disabled by default unless saved settings explicitly enable it.
- Malformed settings JSON recovers to safe defaults with replacement disabled.
- SVG source conversion keeps the original SVG untouched even when replacement is enabled.
- HEIC replacement is attempted only for HEIC-to-HEIC when decode and encode are available; HEIF replacement is rejected.
- With global replacement enabled and mixed input, NEF/CR2 must convert to `Converted` without backup or replacement; verify each RAW SHA-256 is unchanged.
# Phase 8 additions

- Import a preset requesting replacement and confirm the batch confirmation cannot be bypassed.
- Test batch rename, transforms and watermarks with source SHA-256 before/after.
- Force history/preset/portable-data failures; conversion sources and verified results must remain safe.
- Cancel during preview, watermark and target-size trials; verify deterministic temporary cleanup.
