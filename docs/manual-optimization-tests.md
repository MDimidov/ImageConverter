# Manual Phase 7 optimization checklist

Use generated or licensed non-personal assets. Record source SHA-256 hashes before and after cancellation and replacement tests.

- JPEG: achievable target; unrealistic 10 KB target; Best Effort; Hard Limit; dimension reduction enabled/disabled; quality/minimum-dimension bounds; metadata preserve/remove; transparency flattening; replacement accepted/rejected.
- WebP: achievable and low targets; alpha; quality bounds; dimension reduction.
- HEIC: confirm current encoder-unavailable diagnostics and disabled controls; on a capable future package test target, verification and publish-folder behavior.
- RAW/SVG: NEF preview to target JPEG, CR2 full development to target WebP and SVG to target JPEG; originals must remain unchanged and preparation must occur once.
- Animation: KeepAnimation and ExportFrames rejected; FirstFrameOnly explicitly accepted; no silent animation loss.
- Reliability: cancellation, timeout, mixed-success batch, no trial/zero-byte files, repeated output conflicts, settings persistence and malformed recovery.
- Publish self-contained `win-x64`; start from that folder and test JPEG, WebP, impossible Hard Limit and cancellation without global codecs.
