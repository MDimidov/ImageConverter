# Supported Formats

## Current Phase 4 Scope

Supported input extensions:

- `.jpg`
- `.jpeg`
- `.png`
- `.webp`
- `.tif`
- `.tiff`
- `.heic`
- `.heif`
- `.svg`

Supported output formats:

- JPEG
- PNG
- WebP
- TIFF
- HEIC, only when runtime encoder probing succeeds

The application detects the actual source format from file signatures where practical. A supported extension alone is not treated as proof that the file is valid.

## Conversion Combinations

The conversion service supports JPEG, PNG, WebP, TIFF, HEIC/HEIF, and SVG inputs to JPEG, PNG, WebP, and TIFF. HEIC output is additionally supported only when runtime probing confirms encoder availability.

Preserve-original-format mode re-encodes each file to its detected raster format when that output format is supported. SVG and HEIF are input-only and recover to a supported raster output instead of producing `.svg` or `.heif` output.

## Output Folder Behavior

Converted files are placed in a `Converted` subfolder next to the source file. The original base name is preserved and `_converted` is appended:

```text
photo.jpg -> Converted/photo_converted.webp
diagram.svg -> Converted/diagram_converted.png
photo.heic -> Converted/photo_converted.webp
photo.jpg -> Converted/photo_converted.heic
```

When a file already exists, the application automatically renames the output:

```text
photo_converted.webp
photo_converted_1.webp
photo_converted_2.webp
```

The final output path is verified not to match the source path. Originals are not modified by the normal conversion workflow.

When the user explicitly enables and confirms original replacement, only same-format/same-extension JPEG, PNG, WebP, and TIFF replacement is considered. The converted output must be verified, policy checks must pass, and backup must succeed when enabled. Cross-format replacement such as PNG to JPEG is rejected in Phase 3 and the converted output remains in `Converted`.

## Metadata and Codec Limitations

Metadata handling is currently limited to libvips encoder keep/remove behavior from the selected preset. Advanced EXIF, XMP, IPTC, GPS, and profile editing is not implemented.

JPEG does not support transparency. When a transparent source is converted to JPEG, the image is flattened against white and a warning is returned.

TIFF, WebP, HEIC/HEIF, and SVG availability depends on the native libvips package. Missing decoder or encoder support is reported as a per-file failure instead of modifying the source file.

SVG files are rasterized into pixels. Scripts, DTD/entities, event handlers, external images, external stylesheets/fonts, remote URLs, and `file://` references are blocked before rasterization. SVG metadata is not copied into output files.

## Out of Scope

The current phase does not support RAW, GIF or animated output, target file size, SVG output, raster-to-vector conversion, cross-format source replacement, backup cleanup, cloud services, telemetry, or advanced metadata editor UI.
