# Manual Camera RAW test checklist

Use legally licensed, non-personal files with recorded source, license, SHA-256, and camera model. Hash every RAW before and after each test and require byte-for-byte equality.

- Import valid Nikon NEF and Canon CR2; confirm format, make/model, full and preview dimensions, and capabilities.
- Run EmbeddedPreview to JPEG/PNG/WebP/TIFF and capability-probed HEIC; confirm actual dimensions and camera-rendered warning.
- Compare preview and full dimensions; test a RAW with no embedded preview.
- Run NEF FullDevelopment to TIFF and CR2 FullDevelopment to JPEG; inspect white balance, exposure, highlights, demosaic, sRGB color, and orientation.
- Test portrait and landscape orientation in both modes without double rotation.
- Test resize and metadata preserve-all, essential, and remove policies; confirm GPS is not logged.
- Test fallback enabled and disabled; requested and actual modes must be truthful and fallback must never be silent.
- Test corrupt NEF/CR2, renamed JPEG, ordinary TIFF named `.cr2`, unsupported camera, missing preview, and unavailable backend; later items must continue.
- Cancel inspection, preview extraction, and development; confirm process-tree termination, no final output, and no temporary files.
- Enable global replacement with mixed raster and RAW input; RAW must write only to `Converted`, create no backup, and retain its original hash.
- Test size/dimension/megapixel limits, malformed settings recovery, zero-byte prevention, static-format verification, and safe output paths.
- Publish self-contained `win-x64`; on a clean machine confirm all LibRaw files are application-local and no global dependency is loaded.
