# Image Converter — Development Specification

## 1. Document Purpose

This document defines the functional, technical, architectural, and quality requirements for a Windows desktop application for batch image conversion, optimization, resizing, and safe file replacement.

The application is intended primarily for personal use, but the architecture should remain clean enough to allow future expansion into a distributable desktop product.

---

## 2. Product Summary

### 2.1 Product Name

Working title: **Image Converter**

### 2.2 Product Type

Windows desktop application.

### 2.3 Primary Goal

Provide a fast and reliable way to:

- import one or more image files;
- convert all selected files to one common output format;
- assign a different output format to each individual file;
- keep each file in its original format while optimizing it;
- reduce file size while preserving acceptable visual quality;
- optionally reduce image resolution;
- safely replace original files only when the converted file is smaller;
- preserve relevant metadata and color information where possible;
- process standard raster images, animated images, vector images, HEIC images, and camera RAW files.

### 2.4 Target User

A Windows user who frequently needs to convert and optimize image files without relying on online tools.

---

## 3. Recommended Technology Stack

### 3.1 Core Stack

- Language: **C#**
- Runtime: **Current supported .NET LTS version**
- Desktop UI: **WPF**
- Architecture: **MVVM**
- IDE: **Visual Studio Community or higher**
- Dependency management: **NuGet**
- Version control: **Git**

### 3.2 Image Processing

Primary image-processing engine:

- **NetVips**
- Native backend: **libvips**

Additional components:

- **LibRaw** or another compatible RAW decoding layer for NEF and CR2;
- SVG rasterization through the SVG support available in the selected libvips build or a dedicated SVG renderer;
- optional external RAW processing integration through a CLI-compatible tool if LibRaw integration is insufficient.

### 3.3 Configuration Storage

Preferred initial implementation:

- JSON configuration files stored under the user profile.

Possible future implementation:

- SQLite for conversion history, presets, statistics, and large persistent job queues.

### 3.4 Testing

- Unit tests: xUnit
- Mocking: Moq or equivalent
- Integration tests for native image processing
- Snapshot or golden-file image tests where practical

---

## 4. Supported Platforms

### 4.1 Initial Platform

- Windows 10 64-bit
- Windows 11 64-bit

### 4.2 Architecture

- x64 required for the first stable release
- ARM64 may be considered later

### 4.3 Deployment

The application should support at least one of the following publication modes:

- self-contained Windows x64 deployment;
- installer-based deployment;
- portable build, if native dependencies can be packaged reliably.

The application must include or install all required native image-processing libraries.

---

## 5. Supported Input Formats

The application should support the following input formats:

- `.jpeg`
- `.jpg`
- `.png`
- `.gif`
- `.heic`
- `.heif`
- `.nef`
- `.cr2`
- `.webp`
- `.tif`
- `.tiff`
- `.svg`

Support may depend on the native codecs included in the selected libvips build.

The application should detect the actual file type from file content where possible instead of relying only on the extension.

---

## 6. Supported Output Formats

Initial output formats:

- JPEG
- PNG
- WebP
- TIFF
- HEIC, if encoder support is available
- GIF, where appropriate
- original format optimization

Optional later formats:

- AVIF
- BMP
- JPEG XL, if stable encoder support is available
- animated WebP
- animated AVIF

RAW formats such as NEF and CR2 are input-only and must not be used as output formats.

SVG should be treated primarily as an input format.

Raster-to-SVG conversion is outside the initial scope because embedding a raster image inside an SVG container is not true vectorization.

---

## 7. Main User Workflows

## 7.1 Add Files

The user can add files through:

- an “Add Files” button;
- an “Add Folder” button;
- drag and drop;
- optional recursive folder scanning;
- optional Windows Explorer context-menu integration in a later release.

The application should ignore unsupported files and show a summary of skipped items.

## 7.2 Review Imported Files

Each imported file should appear in a table or list with:

- thumbnail;
- file name;
- full path;
- source format;
- source file size;
- dimensions;
- megapixel count;
- animation status;
- transparency status;
- metadata availability;
- assigned output format;
- assigned preset;
- estimated output path;
- processing status;
- result size;
- size reduction percentage;
- warning or error message.

## 7.3 Select Output Mode

The application must support three output-mode strategies.

### Mode A: One Format for All

All selected files are converted to one chosen output format.

Example:

- PNG + JPG + HEIC + TIFF → JPG

### Mode B: Format Per File

Each file can have an independently selected output format.

Example:

- file1.png → WebP
- file2.jpg → JPG
- file3.heic → PNG

### Mode C: Preserve Original Format

Each file stays in its original format and is recompressed or optimized.

Examples:

- JPG → optimized JPG
- PNG → optimized PNG
- WebP → optimized WebP
- TIFF → optimized TIFF

RAW files cannot be saved back as RAW and must require a raster output format.

---

## 8. Conversion Presets

The application should include built-in presets.

## 8.1 Maximum Quality

Typical behavior:

- preserve original resolution;
- high image quality;
- preserve ICC profile where possible;
- preserve selected metadata;
- minimal visual degradation;
- larger output size accepted.

Suggested defaults:

- JPEG quality: 92
- WebP quality: 90
- HEIC quality: 90
- no resize
- metadata preserved
- ICC profile preserved

## 8.2 Balanced

Typical behavior:

- good visual quality;
- meaningful file-size reduction;
- optional resolution limit;
- preserve essential metadata only.

Suggested defaults:

- JPEG quality: 85
- WebP quality: 82
- HEIC quality: 82
- maximum long edge: 3840 pixels
- preserve orientation and capture date
- remove embedded thumbnails where safe

## 8.3 Small File

Typical behavior:

- prioritize file size;
- reduce dimensions;
- remove nonessential metadata.

Suggested defaults:

- JPEG quality: 76
- WebP quality: 72
- HEIC quality: 72
- maximum long edge: 1920 pixels
- remove EXIF, XMP, IPTC, and thumbnails
- preserve orientation by applying it to pixels before export

## 8.4 Custom

The user can control:

- output format;
- quality;
- lossless or lossy mode;
- resize strategy;
- metadata policy;
- color profile policy;
- animation policy;
- transparency background;
- filename policy;
- overwrite policy;
- output folder;
- replacement rules.

The user should be able to save custom presets.

---

## 9. Resize Options

The application must support the following resize modes:

- no resizing;
- percentage;
- exact width;
- exact height;
- maximum width;
- maximum height;
- maximum long edge;
- maximum short edge;
- fit within bounding box;
- maximum megapixel count;
- target approximate file size.

Aspect ratio should be preserved by default.

Optional future behavior:

- crop to fit;
- fill to fit;
- smart crop;
- face-aware crop.

### 9.1 Resampling

Use a high-quality resampling filter.

The default implementation should favor image quality over absolute speed.

The application may expose an advanced setting for:

- nearest neighbor;
- bilinear;
- bicubic;
- Lanczos.

Lanczos or the best high-quality libvips-supported filter should be the default.

---

## 10. Target File Size Mode

The user may define a target such as:

- under 500 KB;
- under 1 MB;
- under 5 MB.

The application should attempt iterative encoding.

Suggested strategy:

1. Apply the selected maximum resolution.
2. Encode at an initial quality.
3. Compare output size with target.
4. Adjust quality using binary search.
5. Repeat until:
   - the target is reached;
   - the minimum allowed quality is reached;
   - the maximum iteration count is reached.
6. If the target still cannot be reached, optionally reduce resolution further.
7. Report whether the target was achieved.

The application must not perform unlimited retries.

Suggested maximum:

- 8 quality iterations;
- 3 optional resolution-reduction passes.

---

## 11. Metadata Handling

The application should provide metadata policies.

### 11.1 Preserve All Supported Metadata

Attempt to preserve:

- EXIF;
- XMP;
- IPTC;
- capture date;
- camera model;
- GPS;
- copyright;
- orientation;
- color profile.

Unsupported or unsafe metadata should be skipped without failing the entire conversion.

### 11.2 Preserve Essential Metadata

Preserve:

- capture date;
- camera model;
- orientation after normalization;
- color profile;
- copyright.

Optional GPS preservation toggle.

### 11.3 Remove Metadata

Remove:

- EXIF;
- XMP;
- IPTC;
- GPS;
- embedded thumbnails;
- comments.

The application should clearly explain that removing metadata can reduce file size and improve privacy.

---

## 12. EXIF Orientation

The application must correctly handle EXIF orientation.

Required behavior:

1. Read the orientation tag.
2. Rotate or mirror the pixel data accordingly.
3. Export the image in its visually correct orientation.
4. Reset or remove the orientation tag.
5. Prevent double rotation in future viewers.

This behavior should be enabled by default.

---

## 13. Color Management

The application should preserve visual color consistency.

Required behavior:

- preserve embedded ICC profiles where output format supports them;
- convert to sRGB when the destination format or selected profile requires it;
- warn when converting wide-gamut or high-bit-depth images to a more limited format;
- avoid silently discarding color profiles unless the active preset explicitly allows it.

Advanced future settings:

- preserve source profile;
- convert to sRGB;
- convert to Display P3;
- strip color profile.

---

## 14. Transparency Handling

Some input formats support transparency, while JPEG does not.

When converting an image with alpha transparency to a format without alpha support, the user must be able to choose a background:

- white;
- black;
- custom color;
- checkerboard preview only;
- automatic background detection, optional later feature.

The default should be white.

The application must warn the user before transparency is permanently removed.

---

## 15. GIF and Animated Image Handling

The application must detect animated images.

Supported animation policies:

- keep animation where output format supports it;
- convert only the first frame;
- export each frame as an individual file;
- reject unsupported animated conversion with a clear message.

Examples:

- animated GIF → animated WebP, if supported;
- animated GIF → JPG first frame;
- animated GIF → sequence of PNG files.

The user should be warned when a conversion will discard animation.

---

## 16. SVG Handling

SVG is a vector image format.

Supported workflow:

- SVG → PNG
- SVG → JPEG
- SVG → WebP
- SVG → TIFF
- SVG → HEIC, if supported

The user must select or accept a rasterization size.

SVG rasterization settings:

- width;
- height;
- scale factor;
- DPI;
- transparent or solid background.

Default behavior:

- use intrinsic SVG dimensions where available;
- otherwise use a reasonable fallback canvas such as 1920 × 1080;
- preserve transparency when the output format supports it.

Out of scope for the initial version:

- raster image tracing;
- true vectorization;
- raster → editable SVG paths.

---

## 17. RAW File Handling

RAW formats include:

- NEF
- CR2

Possible future expansion:

- CR3
- ARW
- DNG
- RAF
- ORF
- RW2

The application should support two RAW workflows.

### 17.1 Fast Preview Extraction

Use the embedded JPEG preview when available.

Advantages:

- fast;
- lower CPU and memory usage;
- visually close to the camera preview.

Disadvantages:

- may use lower resolution;
- may contain camera-applied processing;
- does not use the full RAW data.

### 17.2 Full RAW Development

Decode the RAW sensor data.

Controls may include:

- white balance;
- exposure;
- highlights;
- shadows;
- contrast;
- saturation;
- noise reduction;
- sharpening;
- demosaicing quality;
- output color profile.

For the initial release, full RAW development may use safe automatic defaults.

RAW source files must never be overwritten by default.

The “replace original” option must be disabled for RAW files unless the application stores the converted file separately and leaves the RAW file untouched.

---

## 18. Output Folder Rules

The user must be able to choose:

- same folder as source;
- one custom output folder;
- preserve source folder structure;
- create a new subfolder;
- one output folder per source folder.

Suggested default subfolder:

`Converted`

Optional structure example:

```text
SourceFolder/
├── image1.jpg
├── image2.png
└── Converted/
    ├── image1.webp
    └── image2.webp
```

---

## 19. File Naming Rules

Supported filename strategies:

- keep original base name;
- add suffix;
- add prefix;
- include output dimensions;
- include date;
- include format;
- include preset name;
- sequential numbering.

Default suffix:

`_converted`

Example:

`holiday_photo_converted.webp`

### 19.1 Name Conflicts

When a destination file already exists:

- overwrite;
- skip;
- rename automatically;
- ask once for the current batch.

Automatic rename example:

- `photo.webp`
- `photo_1.webp`
- `photo_2.webp`

---

## 20. Original File Replacement

The application must support an optional safe replacement workflow.

### 20.1 Replacement Conditions

The user may enable:

- replace original after successful conversion;
- replace only if output is smaller;
- replace only if output is smaller by at least a chosen percentage;
- never replace RAW files;
- never replace animated files when animation is lost;
- never replace transparent files when transparency is lost;
- create backup before replacement.

### 20.2 Safe Replacement Algorithm

Required sequence:

1. Create output in a temporary location.
2. Complete the encoder operation.
3. Flush and close the file stream.
4. Verify that the output exists.
5. Verify that the output size is greater than zero.
6. Reopen and decode the output.
7. Confirm width, height, and expected format.
8. Compare output size with original size.
9. Apply replacement policy.
10. If replacement is allowed:
    - optionally create backup;
    - atomically replace or move the original;
    - preserve file timestamps if configured.
11. If replacement is rejected:
    - retain or delete the converted output depending on user settings;
    - record the reason.
12. Remove temporary files.

The application must never directly encode into the source file path.

### 20.3 Backup Policy

Backup options:

- no backup;
- copy to sibling `Backup` folder;
- copy to configurable backup folder;
- append `.bak`;
- keep backups for a configurable number of days.

Backups must not be automatically deleted in the first release unless the user explicitly enables cleanup.

---

## 21. Processing Queue

The application should use a queue-based conversion pipeline.

Each queue item should have a state:

- Pending
- Validating
- Reading
- Decoding
- Transforming
- Encoding
- Verifying
- Replacing
- Completed
- Skipped
- Failed
- Cancelled

The user must be able to:

- start the queue;
- pause the queue;
- resume the queue;
- cancel the current item;
- cancel all;
- retry failed items;
- remove completed items;
- export a result log.

---

## 22. Parallel Processing

The application should support parallel conversion, but concurrency must be limited.

Suggested defaults:

- 2 concurrent jobs on low-memory systems;
- 4 concurrent jobs on typical systems;
- configurable maximum.

The application should consider:

- CPU core count;
- available RAM;
- image dimensions;
- RAW processing cost;
- native library thread usage.

The UI must remain responsive during processing.

All processing must run outside the UI thread.

---

## 23. Progress Reporting

The UI should display:

- current file;
- overall progress;
- per-file status;
- completed count;
- failed count;
- skipped count;
- elapsed time;
- estimated remaining time, optional;
- bytes before;
- bytes after;
- total space saved;
- average reduction percentage.

Progress estimates should be labeled as approximate.

---

## 24. Error Handling

The application must handle errors without stopping the entire batch.

Possible errors:

- unsupported format;
- corrupted file;
- missing codec;
- file access denied;
- file locked by another process;
- invalid SVG;
- unsupported RAW camera;
- disk full;
- destination path too long;
- destination file already exists;
- metadata write failure;
- color profile conversion failure;
- encoder failure;
- verification failure;
- replacement failure.

Every failed item must show:

- user-friendly error;
- technical error details available on demand;
- source file path;
- conversion settings used;
- suggested action where possible.

The application should continue processing remaining files unless the error is fatal to the whole system.

---

## 25. Logging

The application should provide structured logging.

Recommended library:

- Serilog or equivalent

Log levels:

- Trace
- Debug
- Information
- Warning
- Error
- Fatal

Logs should include:

- application version;
- operating system;
- native library versions;
- input file path;
- source format;
- destination format;
- conversion settings;
- processing time;
- source and output sizes;
- exceptions;
- replacement decisions.

Sensitive metadata such as GPS coordinates should not be written to logs by default.

---

## 26. User Interface

## 26.1 Main Window

Suggested layout:

### Top Toolbar

- Add Files
- Add Folder
- Remove Selected
- Clear List
- Start
- Pause
- Cancel

### Left or Top Settings Panel

- output mode;
- output format;
- preset;
- resize options;
- output folder;
- metadata policy;
- replacement options.

### Main File Table

Columns:

- selection checkbox;
- thumbnail;
- file name;
- format;
- dimensions;
- original size;
- output format;
- preset;
- status;
- output size;
- reduction.

### Bottom Status Area

- overall progress bar;
- item count;
- completed;
- failed;
- skipped;
- total bytes saved.

## 26.2 File Details Panel

Selecting a file should show:

- larger preview;
- original metadata;
- original dimensions;
- color profile;
- alpha support;
- animation details;
- assigned conversion settings;
- warnings;
- output path.

## 26.3 Settings Window

Application settings:

- theme;
- language-ready architecture;
- maximum concurrent jobs;
- default preset;
- default output folder;
- filename conflict behavior;
- default metadata behavior;
- backup behavior;
- log retention;
- update checks, optional future feature.

---

## 27. UX Requirements

- Drag and drop must work over the main file list.
- Unsupported files must not crash the application.
- Destructive actions must require clear confirmation.
- Replacing originals must be disabled by default.
- Backup creation should be strongly recommended when replacement is enabled.
- Settings that cause data loss must show warnings.
- Long operations must not freeze the UI.
- The application should remember the last-used non-sensitive settings.
- The user must be able to reset settings to defaults.
- The application should support keyboard shortcuts for common operations.

Suggested shortcuts:

- Ctrl+O: Add files
- Ctrl+Shift+O: Add folder
- Delete: Remove selected
- Ctrl+Enter: Start conversion
- Escape: Cancel current operation
- Ctrl+, : Open settings

---

## 28. Accessibility

The UI should support:

- keyboard navigation;
- visible focus indicators;
- screen-reader-friendly control names;
- sufficient contrast;
- scalable interface;
- Windows display scaling;
- status text in addition to color indicators.

The application should not rely only on red, yellow, or green colors to communicate status.

---

## 29. Architecture

Suggested solution structure:

```text
ImageConverter.sln
│
├── src/
│   ├── ImageConverter.App/
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   ├── Controls/
│   │   ├── Converters/
│   │   ├── Behaviors/
│   │   ├── Resources/
│   │   └── App.xaml
│   │
│   ├── ImageConverter.Core/
│   │   ├── Models/
│   │   ├── Enums/
│   │   ├── Interfaces/
│   │   ├── Conversion/
│   │   ├── Validation/
│   │   ├── Metadata/
│   │   ├── Presets/
│   │   ├── Queue/
│   │   └── Results/
│   │
│   ├── ImageConverter.Infrastructure/
│   │   ├── Imaging/
│   │   │   ├── LibVips/
│   │   │   ├── Raw/
│   │   │   ├── Svg/
│   │   │   └── Metadata/
│   │   ├── FileSystem/
│   │   ├── Configuration/
│   │   ├── Logging/
│   │   └── DependencyInjection/
│   │
│   └── ImageConverter.Cli/
│       └── Optional future command-line interface
│
├── tests/
│   ├── ImageConverter.Core.Tests/
│   ├── ImageConverter.Infrastructure.Tests/
│   └── ImageConverter.IntegrationTests/
│
├── docs/
│   ├── dev-specification.md
│   ├── architecture.md
│   └── supported-formats.md
│
└── build/
    ├── scripts/
    └── installer/
```

---

## 30. Core Domain Models

### 30.1 ConversionJob

Suggested properties:

```csharp
public sealed class ConversionJob
{
    public Guid Id { get; init; }
    public string SourcePath { get; init; } = string.Empty;
    public string? DestinationPath { get; set; }
    public ImageFormat SourceFormat { get; set; }
    public ImageFormat OutputFormat { get; set; }
    public ConversionSettings Settings { get; set; } = new();
    public ConversionStatus Status { get; set; }
    public long SourceSizeBytes { get; set; }
    public long? OutputSizeBytes { get; set; }
    public int? SourceWidth { get; set; }
    public int? SourceHeight { get; set; }
    public int? OutputWidth { get; set; }
    public int? OutputHeight { get; set; }
    public bool HasTransparency { get; set; }
    public bool IsAnimated { get; set; }
    public bool IsRaw { get; set; }
    public string? ErrorMessage { get; set; }
}
```

### 30.2 ConversionSettings

Suggested properties:

```csharp
public sealed class ConversionSettings
{
    public ImageFormat OutputFormat { get; set; }
    public int Quality { get; set; } = 85;
    public bool UseLosslessEncoding { get; set; }
    public ResizeSettings Resize { get; set; } = new();
    public MetadataPolicy MetadataPolicy { get; set; }
    public ColorProfilePolicy ColorProfilePolicy { get; set; }
    public AnimationPolicy AnimationPolicy { get; set; }
    public string TransparencyBackground { get; set; } = "#FFFFFF";
    public ReplacementPolicy ReplacementPolicy { get; set; } = new();
    public FileNamingPolicy FileNamingPolicy { get; set; } = new();
}
```

### 30.3 ConversionResult

```csharp
public sealed class ConversionResult
{
    public bool Success { get; init; }
    public bool Skipped { get; init; }
    public string? OutputPath { get; init; }
    public long? OutputSizeBytes { get; init; }
    public double? ReductionPercentage { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];
}
```

---

## 31. Core Interfaces

Suggested abstractions:

```csharp
public interface IImageDecoder
{
    bool CanDecode(ImageFormat format);
    Task<DecodedImage> DecodeAsync(
        string sourcePath,
        DecodeOptions options,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IImageEncoder
{
    bool CanEncode(ImageFormat format);
    Task EncodeAsync(
        ProcessedImage image,
        string destinationPath,
        EncodeOptions options,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IImageConversionService
{
    Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IOutputVerificationService
{
    Task<VerificationResult> VerifyAsync(
        string outputPath,
        VerificationExpectations expectations,
        CancellationToken cancellationToken);
}
```

```csharp
public interface ISafeFileReplacementService
{
    Task<FileReplacementResult> ReplaceAsync(
        string originalPath,
        string convertedPath,
        ReplacementPolicy policy,
        CancellationToken cancellationToken);
}
```

```csharp
public interface IMetadataService
{
    Task<ImageMetadata> ReadAsync(
        string sourcePath,
        CancellationToken cancellationToken);

    Task ApplyAsync(
        string destinationPath,
        ImageMetadata metadata,
        MetadataPolicy policy,
        CancellationToken cancellationToken);
}
```

---

## 32. Conversion Pipeline

The recommended pipeline:

1. Validate source file.
2. Detect actual file format.
3. Read basic image information.
4. Read metadata.
5. Select decoder.
6. Decode image.
7. Apply EXIF orientation.
8. Process RAW data if applicable.
9. Handle animation policy.
10. Convert color space if required.
11. Apply resize.
12. Apply transparency background if required.
13. Encode into a temporary file.
14. Apply metadata policy.
15. Verify output file.
16. Compare file sizes.
17. Apply output naming policy.
18. Apply replacement policy.
19. Move temporary file to final destination.
20. Return structured result.
21. Dispose all native and managed resources.

Every stage should respect cancellation tokens.

---

## 33. Dependency Injection

Use `Microsoft.Extensions.DependencyInjection`.

Suggested registrations:

- conversion service;
- decoder registry;
- encoder registry;
- metadata service;
- file replacement service;
- output verification service;
- preset service;
- settings service;
- thumbnail service;
- logging;
- queue manager.

Avoid static global services except where required by a native library.

---

## 34. Native Resource Management

libvips and RAW libraries may allocate unmanaged memory.

Requirements:

- dispose native image objects immediately after use;
- avoid retaining full-resolution decoded images in UI models;
- generate separate low-resolution thumbnails;
- limit parallel jobs;
- use `using` or deterministic disposal;
- perform memory-stress testing with large batches;
- log native-library initialization failures clearly.

The application should not preload full image data for every imported file.

---

## 35. Thumbnail Generation

Thumbnail generation must be separate from full conversion.

Requirements:

- use embedded thumbnails where appropriate;
- generate low-resolution previews;
- cache thumbnails;
- invalidate cache when source file changes;
- avoid blocking the UI;
- display a placeholder while loading;
- tolerate thumbnail-generation failure.

Suggested cache directory:

```text
%LocalAppData%/ImageConverter/ThumbnailCache
```

---

## 36. Configuration

Suggested configuration path:

```text
%AppData%/ImageConverter/settings.json
```

Suggested configuration sections:

```json
{
  "general": {
    "theme": "System",
    "maxConcurrentJobs": 4,
    "rememberLastSettings": true
  },
  "conversion": {
    "defaultPreset": "Balanced",
    "defaultOutputMode": "OneFormatForAll",
    "defaultOutputFormat": "WebP"
  },
  "files": {
    "defaultOutputLocation": "Subfolder",
    "defaultSubfolderName": "Converted",
    "nameConflictBehavior": "AutoRename"
  },
  "safety": {
    "replaceOriginals": false,
    "replaceOnlyIfSmaller": true,
    "createBackup": true
  }
}
```

The settings loader must recover gracefully from invalid JSON and restore defaults.

---

## 37. Security and Privacy

- All conversions must occur locally.
- No image should be uploaded to a server.
- No telemetry should be enabled by default.
- GPS and personal metadata must not appear in logs.
- Temporary files must be cleaned after success, failure, or cancellation.
- The application must avoid executing content embedded in SVG files.
- SVG parsing should use a secure renderer with external resource loading disabled.
- Remote URLs, scripts, and external entities in SVG should be blocked.
- File paths should be validated before replacement or deletion.

---

## 38. Performance Requirements

Target behavior for the first stable release:

- importing 1,000 ordinary images should not freeze the UI;
- thumbnail loading should be incremental;
- batch processing should continue after individual errors;
- memory usage should remain bounded through limited concurrency;
- cancellation should respond within a reasonable stage boundary;
- ordinary JPEG, PNG, and WebP files should begin processing without noticeable startup delay.

No hard universal conversion-time target is required because performance depends heavily on image size, format, hardware, and RAW processing.

---

## 39. Testing Strategy

## 39.1 Unit Tests

Test:

- format detection;
- preset resolution;
- output naming;
- destination path generation;
- file conflict handling;
- replacement rules;
- resize calculations;
- target-size search logic;
- metadata-policy decisions;
- animation-policy decisions;
- transparency warnings;
- validation rules.

## 39.2 Integration Tests

Use real test files for:

- JPEG;
- PNG with alpha;
- animated GIF;
- HEIC;
- WebP;
- TIFF;
- SVG;
- NEF;
- CR2;
- corrupted file;
- zero-byte file;
- large image;
- wide-gamut image;
- EXIF-rotated image.

## 39.3 Safety Tests

Verify:

- source is never deleted after failed encoding;
- source is never replaced by zero-byte output;
- source is never replaced by an unreadable output;
- “replace only if smaller” works correctly;
- backup is created before replacement;
- cancellation does not remove source files;
- temporary files are removed safely;
- RAW files are not overwritten.

## 39.4 UI Tests

Test:

- drag and drop;
- file removal;
- output-mode switching;
- per-file format selection;
- preset changes;
- start, pause, resume, and cancel;
- warning dialogs;
- accessibility labels;
- settings persistence.

---

## 40. Acceptance Criteria

The first production-ready version is accepted when:

1. The application runs on supported Windows x64 systems.
2. The user can add multiple image files.
3. The user can add folders.
4. The user can choose one output format for all files.
5. The user can choose an output format per file.
6. The user can preserve and optimize original formats.
7. JPEG, PNG, WebP, and TIFF conversion works reliably.
8. HEIC decoding works when the packaged codec supports it.
9. SVG can be rasterized with configurable dimensions.
10. NEF and CR2 can be converted through at least one RAW workflow.
11. The application can resize images while preserving aspect ratio.
12. Built-in quality presets work.
13. Metadata policy can be selected.
14. EXIF orientation is handled correctly.
15. Transparency loss produces a warning.
16. Animated image loss produces a warning.
17. Output files are verified after encoding.
18. Original replacement is disabled by default.
19. Replacement never occurs when the new file is larger and the relevant option is enabled.
20. Failed files do not stop the entire queue.
21. The UI remains responsive during conversion.
22. The user can cancel processing.
23. Logs are available for troubleshooting.
24. No image data is uploaded externally.

---

## 41. Initial Development Roadmap

## Phase 1 — Project Foundation

Deliverables:

- solution structure;
- WPF MVVM foundation;
- dependency injection;
- logging;
- settings;
- file import;
- basic file table;
- thumbnail loading;
- format detection.

## Phase 2 — Standard Raster Conversion

Formats:

- JPEG
- PNG
- WebP
- TIFF

Deliverables:

- one-format-for-all mode;
- per-file output mode;
- preserve-original-format mode;
- output folder rules;
- filename rules;
- quality presets;
- resizing;
- basic metadata handling;
- progress reporting;
- cancellation.

## Phase 3 — Safe Replacement

Deliverables:

- temporary output workflow;
- output verification;
- file-size comparison;
- replace-only-if-smaller;
- backup support;
- detailed replacement logs;
- destructive-action warnings.

## Phase 4 — HEIC and SVG

Deliverables:

- HEIC decoding;
- HEIC encoding if supported;
- SVG secure rasterization;
- SVG dimensions and DPI settings;
- codec-availability diagnostics.

## Phase 5 — Animated Images

Deliverables:

- animation detection;
- first-frame conversion;
- frame export;
- animated WebP or GIF output where supported;
- animation-loss warnings.

## Phase 6 — RAW Support

Deliverables:

- NEF decoding;
- CR2 decoding;
- embedded-preview mode;
- full RAW development mode;
- automatic development defaults;
- RAW-specific warnings;
- RAW source-protection rules.

## Phase 7 — Advanced Optimization

Deliverables:

- target file size;
- iterative quality search;
- megapixel limits;
- advanced color management;
- detailed space-saving statistics;
- user-defined presets.

## Phase 8 — Optional Enhancements

Possible features:

- AVIF;
- Windows Explorer context menu;
- command-line interface;
- watch-folder mode;
- duplicate detection;
- before-and-after comparison;
- visual quality comparison;
- batch rename;
- watermarking;
- image rotation;
- image cropping;
- preset import and export;
- conversion history;
- portable build;
- installer;
- automatic update checks.

---

## 42. Out of Scope for the Initial Release

- cloud conversion;
- online accounts;
- image hosting;
- true raster-to-vector conversion;
- professional manual RAW editor;
- full photo library management;
- AI upscaling;
- AI denoising;
- object removal;
- photo retouching;
- video conversion;
- PDF conversion;
- macOS and Linux support;
- mobile applications.

---

## 43. Coding Standards

- Enable nullable reference types.
- Treat warnings as errors in release builds where practical.
- Use asynchronous APIs for file and conversion operations.
- Pass `CancellationToken` through all long-running operations.
- Keep ViewModels independent of concrete image libraries.
- Avoid business logic in code-behind.
- Use immutable result objects where possible.
- Use explicit error types or error codes.
- Validate all public method arguments.
- Dispose unmanaged resources deterministically.
- Add XML documentation to public interfaces and complex services.
- Use consistent naming and formatting through `.editorconfig`.
- Keep native library calls isolated inside the Infrastructure layer.

---

## 44. Definition of Done

A feature is complete when:

- implementation is finished;
- unit tests are added;
- integration behavior is tested with real files where relevant;
- error handling is included;
- cancellation is supported where relevant;
- logging is included;
- UI state is updated correctly;
- documentation is updated;
- no known source-file-loss scenario exists;
- code review requirements are satisfied;
- the feature works in a clean self-contained build.

---

## 45. Suggested First Milestone

The first milestone should intentionally exclude RAW, SVG, HEIC encoding, and animated output.

### Milestone 1 Scope

Input:

- JPG
- JPEG
- PNG
- WebP
- TIFF

Output:

- JPG
- PNG
- WebP
- TIFF

Features:

- add files;
- add folders;
- drag and drop;
- thumbnails;
- one output format for all;
- output format per file;
- preserve original format;
- Maximum Quality, Balanced, and Small File presets;
- resize by long edge;
- metadata preserve or remove;
- output to `Converted` subfolder;
- automatic conflict rename;
- progress;
- cancellation;
- result-size comparison;
- safe temporary-file workflow;
- replace only if smaller;
- optional backup.

This milestone should establish the complete architecture and safety model before adding complex codecs.

---

## 46. Implementation Priority

Priority order:

1. Source-file safety
2. Correct output
3. Reliable batch processing
4. Responsive UI
5. Image quality
6. File-size reduction
7. Performance
8. Advanced format support
9. Advanced user customization
10. Packaging and distribution

The application must never prioritize file-size reduction over source-file safety.
