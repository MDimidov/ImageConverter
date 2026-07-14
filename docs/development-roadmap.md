# Development Roadmap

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

## Recommended Next Task

Continue Phase 2 hardening:

- real thumbnail generation and caching;
- richer UI validation and manual QA for large batches;
- optional dedicated queue coordinator with pause/resume if needed.
