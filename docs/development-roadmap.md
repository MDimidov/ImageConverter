# Development Roadmap

## Completed: Phase 8 - Final usability and productization

- safe user preset lifecycle/import/export;
- bounded local history and CSV export;
- bounded comparison preview service;
- deterministic output-only batch rename;
- rotation, flip, normalized crop and watermark pipeline;
- portable self-contained publish and Inno Setup packaging.

Explicitly excluded: AVIF/JPEG XL, CLI, watch folders, duplicate detection, Explorer integration, updates, cloud/telemetry/AI, PDF and video.

## Completed: Phase 1 - Project Foundation

- established the initial Core domain model set and service abstractions;
- added Infrastructure implementations for detection, inspection, settings, queue management, import, and placeholder thumbnail services;
- configured WPF startup with Generic Host, dependency injection, Serilog file logging, and JSON configuration;
- built the initial MVVM main window and import workflow;
- added unit tests for detection, mismatch handling, duplicate prevention, validation rules, preset defaults, and invalid settings recovery.

## Completed: Phase 2 First Slice - Standard Raster Conversion

- real conversion pipeline for JPEG, PNG, WebP, and TIFF;
- one-format-for-all, per-file output mode, and preserve-original-format execution;
- output to `Converted` subfolders with `_converted` suffix and conflict renaming;
- built-in preset resolution;
- maximum-long-edge resizing;
- progress reporting, cancellation, result size, and reduction percentage;
- temporary output verification before final move;
- transparent PNG/WebP/TIFF to JPEG flattening against white with a warning;
- source files are never modified.

## Completed: Phase 3 - Safe Original File Replacement

- replacement is disabled by default and requires explicit batch confirmation;
- replacement policy supports replace-only-if-smaller, minimum reduction, backups, timestamp preservation, and transparency-loss rejection;
- same-format/same-extension JPEG, PNG, WebP, and TIFF replacement uses verified output plus Windows `File.Replace`;
- backups are copied to a sibling `Backup` folder with conflict-safe names and verified before replacement;
- rejected replacement keeps the original untouched and retains the converted output in `Converted`;
- the later Phase 8 workflow adds verified, non-atomic cross-format replacement while retaining the Phase 3 atomic same-extension path.

## Completed: Phase 4 - HEIC and SVG

- added HEIC/HEIF/SVG content detection;
- added runtime libvips codec diagnostics;
- enabled HEIC/HEIF input when decode support is available;
- enabled HEIC output only when encoder probing succeeds;
- added secure SVG inspection and rasterization to JPEG, PNG, WebP, TIFF, and HEIC when available;
- added SVG rasterization controls for width, height, scale, DPI, transparency, and background;
- kept SVG input-only and blocked original replacement for SVG sources.

## Completed: Phase 5 - Animated Images

- GIF87a/GIF89a and animated WebP detection and inspection;
- KeepAnimation, FirstFrameOnly, ExportFrames, and Reject policies;
- runtime-probed animated GIF/WebP capabilities and frame-count verification;
- bounded, cancellable frame export and strict animation-loss replacement safety.

## Completed: Phase 6 - Camera RAW

- Nikon NEF and Canon CR2 input-only content detection;
- packaged LibRaw 0.22.2 inspection, preview extraction, and automatic full development;
- explicit fallback, conservative limits, cancellation, diagnostics, and one-job full-development concurrency;
- unconditional Core and Infrastructure RAW replacement rejection.

## Current release-validation task

Phase 7 is implemented: explicit Fixed Quality/Target File Size modes, bounded JPEG/WebP quality search, optional proportional dimension reduction, structured results, cancellation, cleanup and strict Hard Limit behavior. HEIC remains capability-gated and unavailable in the current package. Phase 8 is also implemented as summarized above.

Run the documented Phase 6/7 licensed real-camera matrices and the Phase 8 clean-machine, portable, installer, safety, history, comparison, preset, rename, transform, watermark, animation, and optimization validation matrices before release.
