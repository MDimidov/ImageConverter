# Manual HEIC and SVG Test Checklist

Use disposable files only.

## HEIC

- Valid iPhone HEIC imports and shows dimensions using the packaged decoder.
- HEIC to JPEG succeeds.
- HEIC to PNG succeeds.
- JPEG/PNG to HEIC remains unavailable in the current package because no HEVC encoder is distributed.
- Missing HEIC encoder hides HEIC from normal output choices.
- Corrupt HEIC fails per-file without stopping the batch.
- Orientation is visually correct after conversion.
- Transparency behavior produces a warning when alpha is flattened.
- HEIC-to-HEIC replacement remains unavailable while encode capability is false.
- Application starts when HEIC codec probing fails.
- A clean self-contained `win-x64` publish reports the same decode/encode state without globally installed codecs.

## SVG

- Simple SVG converts to PNG.
- Transparent SVG converts to PNG with transparency preserved.
- SVG with intrinsic dimensions uses those dimensions.
- SVG with only `viewBox` uses viewBox dimensions.
- SVG without dimensions uses 1920 x 1080 fallback and warns.
- Explicit width and height are honored.
- Scale and DPI affect output dimensions.
- SVG to JPEG warns when transparency is flattened.
- Script-containing SVG is rejected.
- External image reference is rejected.
- `file://` reference is rejected.
- DTD/entity SVG is rejected.
- Huge dimensions are rejected.
- Cancellation removes temporary output.
- Original SVG remains untouched when replacement is enabled.
- Add Files lists SVG, HEIC, and HEIF under the normal supported-image filter.
- A valid namespaced SVG imports as Ready with no unsupported-signature warning.
