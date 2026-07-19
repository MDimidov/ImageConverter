# SVG Security

Phase 8 preserves the hostile-input SVG boundary. SVG is never accepted as an image watermark in the current implementation; presets cannot embed external files or enable remote/file URI loading. Rotation/crop occurs only after secure rasterization.

SVG is input-only and is treated as hostile content.

Before rasterization, the Infrastructure layer performs bounded secure inspection:

- input size is limited to 10 MB by default;
- XML parsing uses `DtdProcessing.Prohibit` and `XmlResolver = null`;
- scripts and event-handler attributes are blocked;
- DTD and entity declarations are blocked;
- external HTTP, HTTPS, and `file://` references are blocked;
- non-fragment `href` references are blocked except `data:` URLs;
- dimensions are resolved with Core rules and checked against width, height, and megapixel limits.

The rasterizer is libvips SVG loading after this validation layer. The boundary is intentionally strict; some SVG files that depend on external fonts, stylesheets, images, scripts, or local files are rejected instead of being partially rendered.

Standalone SVG signature detection now uses a secure, root-element-aware XML reader. It accepts UTF-8 BOMs, leading whitespace, XML declarations, comments, and normal SVG namespace declarations, while rejecting ordinary XML or HTML that only contains a nested `<svg>`. After secure SVG inspection succeeds, the importer discards the detector's intermediate unsupported-signature warning; genuine extension/signature mismatch and dimension fallback warnings remain visible.

Dimension resolution order:

1. explicit raster width and height;
2. width with aspect ratio;
3. height with aspect ratio;
4. intrinsic SVG dimensions;
5. `viewBox` dimensions;
6. fallback canvas of 1920 x 1080.

Scale and DPI are applied after base dimensions are resolved. JPEG output and HEIC output flatten transparency to the configured background when alpha preservation is not supported. Raw SVG XML and comments are not copied into raster metadata.
