# Advanced optimization and target file size (Phase 7)

Phase 8 prepares orientation/rotation/crop once and includes the same watermark in every target-size trial. Hard Limit remains based on the verified final file and is never weakened by presets, rename or history behavior.

Phase 7 adds an explicit mode alongside unchanged fixed-quality presets. Target-size mode supports static JPEG and WebP. HEIC participates only when the packaged encoder probe reports encoding support; the current package reports it unavailable. PNG, TIFF, GIF and animated output are deliberately unsupported because this runtime has no tested predictable lossy size control for them.

Sizes use binary units: 1 KB = 1,024 bytes and 1 MB = 1,048,576 bytes. Valid targets are 10 KB through 2 GB. Settings are sanitized on load and checked overflow conversion is used.

The optimizer performs deterministic bounded binary quality search (defaults 35–95, 10 attempts per dimension) and measures each actual temporary output. It tracks all attempts because encoder size is not assumed perfectly monotonic. The highest-quality compliant candidate wins. Best Effort may retain the closest safe result with an explicit warning; Hard Limit fails without finalizing an oversized file.

If explicitly enabled, dimensions are reduced proportionally by 0.90 without upscaling, down to a 640-pixel long edge. Defaults cap work at five dimension stages, 50 trials and 120 seconds. Cancellation is checked between attempts.

RAW development and SVG rasterization occur once. Orientation, preset resize, metadata policy and transparency behavior remain consistent across trials. Unique files under `%TEMP%/ImageConverter/optimization/<job-id>` are removed after success, failure or cancellation. The chosen candidate still passes existing reopen, format, dimensions, frame and safe-path verification.

Target mode rejects animation preservation and frame export. FirstFrameOnly is accepted only as an explicit existing animation-loss choice. Replacement remains downstream of target policy, final verification, backup, same-format, minimum-reduction, transparency, animation and RAW safety rules.
