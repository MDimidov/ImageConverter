# Manual HEIC and SVG Test Checklist

Use disposable files only.

## HEIC

- Valid iPhone HEIC imports when decode support is available.
- HEIC to JPEG succeeds.
- HEIC to PNG succeeds.
- JPEG to HEIC succeeds only when encode support is available.
- Missing HEIC encoder hides HEIC from normal output choices.
- Corrupt HEIC fails per-file without stopping the batch.
- Orientation is visually correct after conversion.
- Transparency behavior produces a warning when alpha is flattened.
- HEIC-to-HEIC same-format replacement works only after verification and backup.
- Application starts when HEIC codec probing fails.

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
