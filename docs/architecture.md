# Architecture

## Solution Layers

- `ImageConverter.App`
  WPF presentation layer. Hosts the Generic Host, resolves view models through dependency injection, and contains UI concerns such as dialogs, commands, behaviors, converters, and views.
- `ImageConverter.Core`
  Domain layer. Contains enums, models, presets, validation rules, pure conversion decisions, and service abstractions. It does not reference WPF, NetVips, Infrastructure, or platform-specific UI types.
- `ImageConverter.Infrastructure`
  Implementation layer. Contains file inspection, signature-based detection, settings persistence, queue storage, placeholder thumbnail support, NetVips raster conversion, output verification, and dependency injection registration.
- `tests/*`
  Verification layer for Core rules, Infrastructure behavior, and real generated-asset conversion scenarios.

## Phase 1 Design

Phase 1 established the application shell:

- file import is asynchronous and cancellation-aware for folder scanning;
- duplicate paths are prevented in the queue manager;
- unsupported or mismatched files are reported as warnings instead of crashing the app;
- file detection uses content signatures first and extension as a secondary hint;
- settings load from JSON and fall back to defaults when missing or invalid;
- the main window binds to a single MVVM view model and avoids business logic in code-behind.

## Phase 2 Standard Raster Conversion

The first Phase 2 slice converts JPEG, PNG, WebP, and TIFF only.

Core owns pure decisions:

- output-mode resolution;
- built-in preset values;
- maximum-long-edge resize calculations;
- output extension mapping;
- `Converted` subfolder path generation and conflict renaming;
- reduction percentage calculation.

Infrastructure owns all NetVips/native work:

- source loading and EXIF autorotation;
- high-quality resizing;
- JPEG alpha flattening against white with a warning;
- encoder option mapping;
- temporary output creation;
- verification by reopening the output and checking format and dimensions;
- final move into the generated destination path;
- cleanup on failure or cancellation.

View models depend on Core abstractions and do not contain image-processing code.

## Remaining Extension Points

- replace `PlaceholderThumbnailService` with cached low-resolution thumbnails;
- add a dedicated queue coordinator if pause/resume or retry becomes more complex;

## Phase 3 Safe Replacement

Core owns replacement policy models, structured decisions, failure codes, and pure policy evaluation through `ReplacementPolicyEvaluator`.

Infrastructure owns file-system side effects through `ISafeFileReplacementService`/`SafeFileReplacementService`:

- path normalization and identical-path rejection;
- same-extension enforcement for Phase 3;
- backup creation and size verification;
- cancellation check immediately before replacement;
- Windows `File.Replace` as the primary replacement operation.

The App layer exposes safety controls and requires explicit confirmation before starting a replacement batch. ViewModels pass `ReplacementPolicy` through `ConversionSettings`; WPF code-behind does not contain replacement logic.

Cross-format replacement is intentionally rejected in this phase because the current safe operation replaces the existing source path atomically and does not provide a tested transaction that changes the final extension while removing the old source.

## Phase 4 HEIC and SVG

Core owns the format capability model, SVG security/rasterization settings, and pure SVG dimension resolution. Infrastructure owns libvips probing, HEIC/HEIF decode and HEIC encode calls, SVG XML inspection, SVG rasterization, and output verification.

HEIC output is only exposed when runtime probing confirms `heifsave` can create and reopen a file. SVG is input-only. SVG files are inspected with a secure XML reader before libvips sees them; DTD/entity expansion, scripts, event-handler attributes, and external HTTP/HTTPS/file resources are rejected. The current rasterizer is libvips SVG loading after this validation layer.
