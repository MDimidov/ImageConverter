# Camera RAW support (Phase 6)

Phase 8 applies rotation/crop/watermark only to the derived preview/developed raster. RAW files are never renamed, replaced or used as watermark sources implicitly. Comparison labels embedded-preview use. RAW preparation still occurs once before target-size trials.

Image Converter accepts Nikon `.nef` and Canon `.cr2` as input-only formats. Detection is content based: CR2 requires a TIFF header and the CR2 marker; NEF requires a TIFF header plus Nikon identity data. Ordinary TIFF and renamed JPEG files are not treated as RAW.

## Backend and packaging

The backend is the official LibRaw 0.22.2 Windows x64 CLI distribution. `raw-identify.exe`, `simple_dcraw.exe`, `dcraw_emu.exe`, and `libraw.dll` are copied to `runtimes/win-x64/native/libraw` in build and self-contained publish output. No globally installed program, Windows shell thumbnail, network upload, or cloud service is used. Startup probing checks the complete application-local file set and exposes the backend name, version, path, and per-format inspection/preview/development state. A missing backend does not prevent startup or RAW import.

## Workflows

- **EmbeddedPreview** copies the RAW into a private temporary directory and asks `simple_dcraw -e` for the best embedded camera preview. The extracted preview enters the normal raster pipeline. The result states its actual dimensions, identifies camera-rendered preview processing, and warns when it is smaller than the full RAW dimensions.
- **FullDevelopment** uses `dcraw_emu` to demosaic full sensor data into a temporary TIFF with safe automatic controls and sRGB output. The TIFF then enters the existing resize, metadata, encoder, and verifier pipeline.

Fallback is disabled by default. When explicitly enabled, only a failed or unavailable FullDevelopment may fall back to EmbeddedPreview, and the result reports the requested and actual modes plus a visible warning.

Outputs are JPEG, PNG, WebP, TIFF, and HEIC only when its independent runtime encoder probe succeeds. NEF and CR2 are never output formats. Preserve-original-format mode resolves RAW to the selected raster output.

## Safety and limits

RAW originals are protected by default because replacement is disabled by default. When replacement is explicitly enabled and the verified raster output satisfies the configured size policy, NEF and CR2 use the normal cross-format workflow: the raster output is moved beside the source, verified again, and only then is the RAW source deleted. Enabling backups preserves the original RAW file in the configured backup folder first.

Defaults are 1 GiB input, 30,000 x 30,000, 200 MP, one concurrent full-development job, 180-second process timeout, and 64 KiB captured output. Processes use `ArgumentList`, no shell, bounded redirected output, validated application-local paths, and process-tree termination on cancellation or timeout. Temporary RAW copies and intermediates are cleaned after success, failure, or cancellation.

LibRaw camera support varies by model and compression variant. Full development targets sRGB. Maker notes and embedded RAW thumbnails are not copied blindly, GPS is not logged, and no end-to-end 16-bit preservation claim is made.

Phase 7 target-size JPEG/WebP optimization runs after preview extraction or full development. RAW processing occurs once and trials reuse the prepared raster; replacement is evaluated only after the final raster output is verified.
