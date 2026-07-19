# Image Converter

Phase 7 adds bounded target-file-size optimization for static JPEG and WebP with Best Effort/Hard Limit policies and explicit optional dimension reduction. See [Advanced optimization](docs/advanced-optimization.md).

Windows desktop batch image converter built with C#, .NET 10, WPF, MVVM, dependency injection, Serilog, xUnit, and NetVips.

## Current Status

This repository implements Phases 1 through 7, including standard raster conversion, safe replacement, HEIC/SVG, animation, NEF/CR2 RAW support, and advanced optimization:

- layered solution structure across App, Core, Infrastructure, and tests;
- signature-based source format detection for JPEG, PNG, WebP, and TIFF;
- file import, folder import, drag and drop, duplicate prevention, and asynchronous inspection;
- real NetVips conversion between JPEG, PNG, WebP, and TIFF;
- one-format-for-all, per-file format, and preserve-original-format modes;
- Maximum Quality, Balanced, and Small File presets;
- optional maximum-long-edge resizing;
- safe temporary output, verification, and final move into a `Converted` subfolder;
- optional original replacement that is disabled by default;
- replace-only-if-smaller and minimum reduction policy checks;
- sibling backup folder creation with conflict-safe backup names;
- explicit confirmation before starting a replacement batch;
- cancellation and per-file success, warning, failure, output-size, and reduction reporting.
- content detection for HEIC, HEIF, and SVG;
- runtime codec diagnostics for libvips, HEIC decode/encode, and SVG rasterization;
- application-local HEIC/HEIF decoding through Magick.NET/ImageMagick with its packaged libheif delegate;
- HEIC output only when runtime probing confirms a packaged encoder (the current distributable has no HEVC encoder, so HEIC output is hidden);
- secure SVG validation before rasterization, with scripts, DTD/entities, event handlers, and external HTTP/HTTPS/file resources blocked;
- configurable SVG rasterization width, height, scale, DPI, transparency, and background color.
- application-local LibRaw 0.22.2 NEF/CR2 inspection, embedded-preview extraction, and full development.

Original source files are never modified unless replacement is explicitly enabled, the user confirms the batch, output verification succeeds, policy checks pass, and backup succeeds when enabled.

## Supported Formats

Input: `.jpg`, `.jpeg`, `.png`, `.webp`, `.tif`, `.tiff`, `.heic`, `.heif`, `.svg`, `.nef`, `.cr2`.

Output: JPEG, PNG, WebP, TIFF, and HEIC only when runtime encoder probing succeeds. SVG is input-only.

The Add Files dialog lists supported images, standard raster images, HEIC/HEIF images, SVG images, and all files. Actual source format is detected from file content where practical. HEIC input does not require Windows Store extensions or globally installed codecs.

## Output Behavior

Converted files are written beside each source in a `Converted` subfolder:

```text
SourceFolder/
  original.jpg
  Converted/
    original_converted.webp
```

Name conflicts are automatically renamed with `_1`, `_2`, and so on. The application verifies temporary output before moving it to the final destination.

## Safe Replacement

Replacement applies only to same-format/same-extension JPEG, PNG, WebP, and TIFF outputs in this phase. Cross-format replacement is rejected and the converted file remains in `Converted`.

When replacement is enabled, the application still encodes to a unique temporary path first, verifies the output, moves it to the normal `Converted` output path, evaluates the replacement policy, optionally creates a verified backup in a sibling `Backup` folder, then uses `File.Replace` to atomically replace the original on Windows.

If any check fails, the original remains untouched and the valid converted output is retained.

## Current Limitations

- thumbnail generation is still a placeholder integration point;
- pause remains unavailable;
- cross-format original replacement, RAW output, target file size, and advanced metadata editing are not implemented;
- HEIC/HEIF decode is packaged through `Magick.NET-Q8-AnyCPU` 14.15.0; HEIC encode is unavailable because that legally distributable runtime does not include an HEVC encoder;
- SVG metadata is not carried into raster outputs, and SVG originals are never replaced;
- metadata support is limited to libvips encoder keep/remove behavior;
- TIFF and WebP support depends on codecs included in the native libvips package.

## Development

Run the standard toolchain from the solution root:

- `dotnet restore ImageConverter.sln`
- `dotnet build ImageConverter.sln`
- `dotnet test ImageConverter.sln`
# Phase 8 productization

Image Converter now includes user presets with safe JSON import/export, local bounded conversion history, bounded before/after previews, deterministic output-only batch rename, rotation/crop, optional text/PNG watermarking, a self-contained portable Windows x64 build and an Inno Setup per-user installer definition. See `docs/manual-phase8-tests.md` for release validation.

Build portable output with `scripts/publish-portable.ps1`; build the installer with `scripts/build-installer.ps1` when Inno Setup 6 is installed. No telemetry, cloud processing, automatic updates, context-menu integration or source renaming is performed.
