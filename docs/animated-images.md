# Animated images

Phase 8 applies rotation, crop and watermark consistently to every composed exported frame. KeepAnimation combinations are accepted only when the native runtime can apply and verify them safely; unsupported combinations fail rather than silently losing animation. Comparison uses a labeled representative static frame.

Phase 5 supports animated GIF and animated WebP input. Detection is content-based: GIF87a/GIF89a signatures and RIFF/WEBP containers are accepted, then libvips inspection determines `n-pages`; one-page GIF/WebP files remain ordinary static images.

RAW preview extraction uses normal queue concurrency, while full RAW development is independently limited to one memory-heavy job. RAW and animation failures remain per-file and do not stop the batch.

## Policies

- `KeepAnimation` uses the explicit multi-page encoder path only after runtime probing confirms it. No first-frame fallback occurs.
- `FirstFrameOnly` exports the visually composed first canvas and returns an animation-loss warning.
- `ExportFrames` writes a verified, deterministic static sequence to `Converted/<name>_converted_frames`; PNG is the safe default. A staging directory provides all-or-nothing finalization.
- `Reject` rejects animated inputs before encoding and does not affect static files.

Runtime capability probing separately reports GIF multi-page decode/encode and WebP multi-page decode/animated encode. Animated GIF→GIF and GIF/WebP→animated WebP are offered only when their relevant probes pass. Preserved output is reopened and its frame count must match the source.

libvips supplies composed page canvases, including GIF/WebP offsets, blend and disposal behavior. Delay and loop metadata are retained by the native loader/saver where supported; a packaged codec may quantize timing or GIF colors. Future animated HEIC/AVIF support can use the same Core policy model but is not implemented.

Safety limits default to 1,000 frames and 500 megapixels of total frame area. Frames are processed and disposed one at a time. ExportFrames never replaces the source. FirstFrameOnly replacement is rejected unless animation loss is explicitly enabled; same-format preserved animation still requires output/frame verification, normal policy checks, and backup success.

Codec-dependent tests may skip only after a real runtime probe, and the skip message must name the missing animated capability.

Phase 7 target-size optimization is static-only. KeepAnimation and ExportFrames are rejected; FirstFrameOnly may optimize only after the user explicitly selects that animation-loss policy.
