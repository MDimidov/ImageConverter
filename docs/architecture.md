# Architecture

## Phase 8

Core owns preset/rename/crop/watermark/history/comparison models and pure validation/planning. Infrastructure owns safe preset JSON, SQLite history, bounded NetVips previews, transforms/watermark rendering and portable filesystem paths. App consumes only abstractions. Final processing order is orientation normalization, RAW/SVG preparation, user rotation/flip, crop, resize, watermark, encode and verification. History is best-effort and cannot fail a conversion.

Phase 7 keeps validation, unit conversion, search/candidate selection and dimension-reduction decisions in Core. Infrastructure owns NetVips trial encoding, measurement, unique temporary paths and cleanup. WPF binds only to Core settings/results and abstractions.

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

## Phase 5 Animated Images

Core owns animation policies, structured decisions, safety limits, frame naming, and replacement rules. Infrastructure owns libvips multi-page loading, composed-frame extraction, delay/loop handling, runtime animated codec probes, animated encoding, and frame-count verification. The App exposes policies through MVVM and retains only metadata in its file rows.

## Phase 3 Safe Replacement

Core owns replacement policy models, structured decisions, failure codes, and pure policy evaluation through `ReplacementPolicyEvaluator`.

Infrastructure owns file-system side effects through `ISafeFileReplacementService`/`SafeFileReplacementService`:

- path normalization and identical-path rejection;
- atomic same-extension replacement and verified cross-extension move/delete replacement;
- backup creation and size verification;
- cancellation check immediately before replacement;
- Windows `File.Replace` as the primary replacement operation.

The App layer exposes safety controls and requires explicit confirmation before starting a replacement batch. ViewModels pass `ReplacementPolicy` through `ConversionSettings`; WPF code-behind does not contain replacement logic.

Same-extension replacement uses Windows `File.Replace`. Cross-format replacement uses a separate, deliberately non-atomic workflow: move the verified output beside the source under a conflict-safe name, verify the moved file, check cancellation, and then delete the old source. This workflow applies to every recognized source format, including RAW and SVG, when replacement is explicitly enabled.

## Phase 6 Camera RAW

Core owns RAW modes, settings, limits, structured capabilities/results/failure codes, fallback intent, input/output rules, and unconditional replacement policy. Infrastructure owns application-local LibRaw probing/process execution, inspection, preview extraction, full development, cancellation/timeouts, bounded diagnostics, and cleanup. Developed JPEG/TIFF data enters the unchanged NetVips transform, encode, and verify pipeline. The App uses MVVM and retains no sensor buffers.

## Phase 4 HEIC and SVG

Core owns the format capability model, SVG security/rasterization settings, and pure SVG dimension resolution. Infrastructure owns native capability probing, the isolated Magick.NET HEIC decoder adapter, NetVips transforms and output encoding, SVG XML inspection, SVG rasterization, and output verification.

`NetVips.Native` 8.18.4 remains the standard raster/SVG backend. Its Windows web build exposes libheif operations but omits HEVC codecs. `Magick.NET-Q8-AnyCPU` 14.15.0 supplies an application-local HEIC/HEIF read delegate; the adapter decodes to PNG memory and hands pixels to NetVips, keeping HEIC-specific native behavior behind Infrastructure interfaces. The current package has no HEIC writer, so HEIC output is not exposed. A future encoder must pass a create-and-reopen probe before the UI can offer it.

SVG is input-only. Signature detection checks the standalone XML root, and secure inspection occurs before libvips sees the file. DTD/entity expansion, scripts, event-handler attributes, and external HTTP/HTTPS/file resources are rejected. A successful secure inspection replaces any intermediate unsupported-signature warning, while genuine mismatch and dimension warnings are retained. The rasterizer is libvips SVG loading after this validation layer.
