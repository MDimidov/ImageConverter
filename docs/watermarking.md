# Watermarking

Phase 8 supports text and alpha-capable PNG image watermarks. Settings cover text/font/size, opacity, nine anchors or normalized custom position, margins, rotation, image scale, shadow and outline flags. Rendering runs in Infrastructure without WPF dependencies and occurs after resize, before encoding and verification.

Text is bounded to 500 Unicode characters and uses an installed font with a deterministic fallback expectation. Image paths must be local plain paths; HTTP, HTTPS and `file://` references are rejected. The current implementation accepts PNG image watermarks only; SVG watermarks are deliberately not accepted. Missing files and render failures are explicit. The source watermark file is read-only and presets never embed it. Animation frame export and every target-size trial use the same watermark.

Known limitation: shadow/outline are persisted and validated but the current NetVips renderer does not yet draw these effects.
