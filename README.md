# Image Converter

Windows desktop batch image converter built with C#, .NET 10, WPF, MVVM, dependency injection, Serilog, xUnit, and NetVips.

## Current Status

This repository implements the project foundation and the first part of Phase 2 standard raster conversion:

- layered solution structure across App, Core, Infrastructure, and tests;
- signature-based source format detection for JPEG, PNG, WebP, and TIFF;
- file import, folder import, drag and drop, duplicate prevention, and asynchronous inspection;
- real NetVips conversion between JPEG, PNG, WebP, and TIFF;
- one-format-for-all, per-file format, and preserve-original-format modes;
- Maximum Quality, Balanced, and Small File presets;
- optional maximum-long-edge resizing;
- safe temporary output, verification, and final move into a `Converted` subfolder;
- cancellation and per-file success, warning, failure, output-size, and reduction reporting.

Original source files are never modified, moved, deleted, replaced, or overwritten in this phase.

## Supported Formats

Input: `.jpg`, `.jpeg`, `.png`, `.webp`, `.tif`, `.tiff`.

Output: JPEG, PNG, WebP, TIFF.

Actual source format is detected from file content where practical. Codec availability depends on the packaged libvips/NetVips build.

## Output Behavior

Converted files are written beside each source in a `Converted` subfolder:

```text
SourceFolder/
  original.jpg
  Converted/
    original_converted.webp
```

Name conflicts are automatically renamed with `_1`, `_2`, and so on. The application verifies temporary output before moving it to the final destination.

## Current Limitations

- thumbnail generation is still a placeholder integration point;
- pause remains unavailable;
- source-file replacement, deletion, backup workflows, RAW, HEIC, SVG, animated output, target file size, and advanced metadata editing are not implemented;
- metadata support is limited to libvips encoder keep/remove behavior;
- TIFF and WebP support depends on codecs included in the native libvips package.

## Development

Run the standard toolchain from the solution root:

- `dotnet restore ImageConverter.sln`
- `dotnet build ImageConverter.sln`
- `dotnet test ImageConverter.sln`
