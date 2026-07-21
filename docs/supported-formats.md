# Supported Formats

Phase 8 does not add formats. Existing JPEG, PNG, WebP, TIFF, capability-gated HEIC, SVG raster input, GIF/animated WebP and NEF/CR2 behavior is preserved. Rotation/crop/watermark apply to supported raster-derived output; PNG is the only image-watermark input currently accepted.

## Current Phase 7 Scope

Supported input extensions:

- `.jpg`
- `.jpeg`
- `.png`
- `.gif`
- `.webp`
- `.tif`
- `.tiff`
- `.heic`
- `.heif`
- `.svg`
- `.nef`
- `.cr2`

Supported output formats:

- JPEG
- PNG
- WebP
- TIFF
- GIF (static or animated only when runtime probing confirms the required encoder)
- HEIC, only when runtime encoder probing succeeds

The application detects the actual source format from file signatures where practical. A supported extension alone is not treated as proof that the file is valid.

## Conversion Combinations

The conversion service supports JPEG, PNG, WebP, TIFF, HEIC/HEIF, and SVG inputs to JPEG, PNG, WebP, and TIFF. HEIC/HEIF input is decoded by the packaged Magick.NET/ImageMagick libheif delegate. HEIC output is additionally supported only when runtime probing confirms encoder availability; it is unavailable in the current package.

Preserve-original-format mode re-encodes each file to its detected raster format when that output format is supported. SVG and HEIF are input-only and recover to a supported raster output instead of producing `.svg` or `.heif` output.

## Output Folder Behavior

Converted files are placed in a `Converted` subfolder next to the source file. The original base name is preserved and `_converted` is appended:

```text
photo.jpg -> Converted/photo_converted.webp
diagram.svg -> Converted/diagram_converted.png
photo.heic -> Converted/photo_converted.webp
```

When a file already exists, the application automatically renames the output:

```text
photo_converted.webp
photo_converted_1.webp
photo_converted_2.webp
```

The final output path is verified not to match the source path. Originals are not modified by the normal conversion workflow.

When the user explicitly enables and confirms original replacement, the converted output must be verified, size/loss policies must pass, and backup must succeed when enabled. Same-extension replacement remains atomic. Cross-format replacement places the verified new format beside the source and deletes the old source only after the final move and verification succeed.

## Metadata and Codec Limitations

Metadata handling is currently limited to libvips encoder keep/remove behavior from the selected preset. Advanced EXIF, XMP, IPTC, GPS, and profile editing is not implemented.

JPEG does not support transparency. When a transparent source is converted to JPEG, the image is flattened against white and a warning is returned.

TIFF, WebP, and SVG use packaged libvips. HEIC/HEIF input uses the packaged Magick.NET decoder before entering the same NetVips transform/output pipeline. Missing decoder or encoder support is reported as a per-file failure instead of modifying the source file.

The Add Files picker advertises exactly `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, `.tif`, `.tiff`, `.svg`, `.heic`, `.heif`, `.nef`, and `.cr2`. HEIC/HEIF and RAW files remain selectable even if a packaged backend fails capability probing, so the queue can show an accurate codec-unavailable status.

SVG files are rasterized into pixels. Scripts, DTD/entities, event handlers, external images, external stylesheets/fonts, remote URLs, and `file://` references are blocked before rasterization. SVG metadata is not copied into output files.

NEF and CR2 are input-only and require a normal raster output. See `raw-support.md`.

## Out of Scope

Target-size mode supports static JPEG and WebP. HEIC is capability-gated but unavailable in the packaged runtime. PNG, TIFF, GIF and animated outputs return a structured incompatibility. The current phase does not support RAW output, RAW formats other than NEF/CR2, animated target optimization, AVIF, SVG output, raster-to-vector conversion, atomic cross-format source replacement, backup cleanup, cloud services, telemetry, or advanced metadata editor UI. Verified cross-format replacement is supported, but it uses move, re-verification, and source deletion rather than one atomic file-system operation.
