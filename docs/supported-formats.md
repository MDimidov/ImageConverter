# Supported Formats

## Current Phase 3 Scope

Supported input extensions:

- `.jpg`
- `.jpeg`
- `.png`
- `.webp`
- `.tif`
- `.tiff`

Supported output formats:

- JPEG
- PNG
- WebP
- TIFF

The application detects the actual source format from file signatures where practical. A supported extension alone is not treated as proof that the file is valid.

## Conversion Combinations

The current conversion service supports JPEG, PNG, WebP, and TIFF to any of JPEG, PNG, WebP, and TIFF, subject to native codec availability in the packaged libvips build.

Preserve-original-format mode re-encodes each file to its detected raster format. For example, a PNG remains PNG and a WebP remains WebP.

## Output Folder Behavior

Converted files are placed in a `Converted` subfolder next to the source file. The original base name is preserved and `_converted` is appended:

```text
photo.jpg -> Converted/photo_converted.webp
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

TIFF and WebP availability depends on the native libvips package. Missing decoder or encoder support is reported as a conversion failure instead of modifying the source file.

## Out of Scope

The current phase does not support RAW, HEIC, SVG rasterization, GIF or animated output, target file size, cross-format source replacement, backup cleanup, cloud services, telemetry, or advanced metadata editor UI.
