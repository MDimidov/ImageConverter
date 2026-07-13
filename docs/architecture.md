# Architecture

## Solution layers

- `ImageConverter.App`
  WPF presentation layer. Hosts the Generic Host, resolves view models through dependency injection, and contains only UI concerns such as dialogs, commands, behaviors, converters, and views.
- `ImageConverter.Core`
  Domain layer. Contains enums, models, presets, validation rules, and service abstractions. It does not reference WPF, NetVips, or Infrastructure.
- `ImageConverter.Infrastructure`
  Implementation layer. Contains file inspection, signature-based detection, settings persistence, queue storage, placeholder thumbnail support, placeholder conversion support, and dependency injection registration.
- `tests/*`
  Verification layer for Core rules and Infrastructure behavior.

## Phase 1 design

Phase 1 establishes the application shell without conversion logic:

- file import is asynchronous and cancellation-aware for folder scanning;
- duplicate paths are prevented in the queue manager;
- unsupported or mismatched files are reported as warnings instead of crashing the app;
- file detection uses content signatures first and extension as a secondary hint;
- settings load from JSON and fall back to defaults when the file is missing or invalid;
- the main window binds to a single MVVM view model and avoids business logic in code-behind.

## Extension points for Phase 2

- replace `PlaceholderImageConversionService` with the real raster conversion pipeline;
- replace `PlaceholderThumbnailService` with cached low-resolution thumbnails;
- extend `ConversionJob` and `ConversionResult` with processing outputs and verification data;
- add per-file output editing and active queue execution state.
