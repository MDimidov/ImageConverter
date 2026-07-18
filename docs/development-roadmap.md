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

## Completed: Phase 3 - Safe Original File Replacement

- replacement is disabled by default and requires explicit batch confirmation;
- replacement policy supports replace-only-if-smaller, minimum reduction, backups, timestamp preservation, and transparency-loss rejection;
- same-format/same-extension JPEG, PNG, WebP, and TIFF replacement uses verified output plus Windows `File.Replace`;
- backups are copied to a sibling `Backup` folder with conflict-safe names and verified before replacement;
- rejected replacement keeps the original untouched and retains the converted output in `Converted`;
- cross-format replacement is rejected for this phase.

## Recommended Next Task

Continue Phase 3 hardening:

- real thumbnail generation and caching;
- richer UI validation and manual QA for large batches;
- optional dedicated queue coordinator with pause/resume if needed;
- complete manual safety testing on locked files, read-only files, denied backup folders, and disk-failure scenarios.
