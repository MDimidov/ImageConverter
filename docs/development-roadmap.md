# Development Roadmap

## Completed: Phase 1 - Project Foundation

- established the initial Core domain model set and service abstractions;
- added Infrastructure implementations for detection, inspection, settings, queue management, import, and placeholder conversion services;
- configured WPF startup with Generic Host, dependency injection, Serilog file logging, and JSON configuration;
- built the initial MVVM main window and import workflow;
- added unit tests for detection, mismatch handling, duplicate prevention, validation rules, preset defaults, and invalid settings recovery.

## Recommended next task

Implement Phase 2 - Standard Raster Conversion:

- real conversion pipeline for JPEG, PNG, WebP, and TIFF;
- one-format-for-all, per-file format, and preserve-original-format execution;
- output path rules and filename conflict handling;
- progress reporting tied to real queue execution;
- real thumbnail generation and caching.
