# HEIC and HEIF Support

Phase 8 leaves capability-gated HEIC behavior unchanged. Transforms and watermarks run only after successful packaged decode and before the existing verified encoder; no global codec fallback is introduced.

Phase 5 does not implement animated HEIC/HEIF. HEIC may be used only as a static first-frame or frame-export target when the existing encoder probe succeeds.

HEIC and HEIF are detected from ISO BMFF `ftyp` brands, not only from file extensions. Recognized brands include `heic`, `heix`, `hevc`, `hevx`, `heim`, `heis`, `mif1`, and `msf1`; generic MP4/BMFF files are rejected.

RAW-derived rasters may target HEIC only when the independent HEIC encoder probe succeeds; RAW capability never implies HEIC encode capability.

Runtime support is capability-driven:

- HEIC/HEIF input requires decode capability.
- HEIC output requires encode capability.
- HEIF is input-only in the current UI.

The Windows package uses `Magick.NET-Q8-AnyCPU` 14.15.0 and its application-local ImageMagick/libheif delegate for HEIC/HEIF decoding. Decoded pixels are passed into the existing NetVips conversion pipeline; no Windows Store extension or globally installed codec is used. Startup probing decodes an embedded upstream `libheif` test image, rather than inferring decode support from the presence of a `heifload` operation.

The original `NetVips.Native.win-x64` 8.18.4 package is the project-maintained web build. It contains libheif container operations but intentionally omits HEVC codec backends. The official libvips Windows “all” build also excludes HEVC-related dependencies because of patent and redistribution risk. The selected Magick.NET runtime provides HEVC decode but advertises no HEIC write delegate. Therefore the current packaged state is:

- HEIC/HEIF decode: available;
- HEIC encode: unavailable;
- HEIC output selector option: hidden.

Capability diagnostics include the resolved libvips path, libvips HEIF loader/saver operation presence, the selected HEIC decoder, and concise failure reasons. Operation presence is diagnostic only; the real decode probe remains authoritative. HEIC output is never silently changed to another format when invoked programmatically; stale persisted HEIC output settings recover to WebP in the UI.

HEIC output uses the selected preset quality. Alpha is flattened to white unless alpha-capable HEIC encoding is explicitly confirmed in a future implementation, and a warning is returned.

HEIC-to-HEIC replacement is dormant until a packaged encoder passes probing and all existing verification, size, backup, transparency, and path checks pass. With such an encoder, eligible HEIF-to-HEIC and other cross-format replacements follow the verified non-atomic cross-format workflow; HEIF output remains unsupported.

The committed capability asset is `rainbow-451x461.heic` from the LGPL-licensed `strukturag/libheif` test suite (SHA-256 `4B2CE727F093944975F143BA2B39C4C64511B766D94552F8D51A755916E7F983`). Magick.NET/ImageMagick and libheif are distributed under their respective open-source licenses; HEVC patent obligations remain a deployment-specific legal consideration.

A clean self-contained `win-x64` publish was verified with both `libvips-42.dll` and `Magick.Native-Q8-x64.dll` resolved from the application folder. It reports libvips 8.18.4, HEIC decode available, HEIC encode unavailable, and SVG rasterization available. Standard raster, SVG, and real HEIC conversions are covered by the same Release integration suite; generated publish output remains ignored and is not committed.

Target-file-size HEIC output is capability-gated in Phase 7 and disabled in this packaged runtime. No fallback format is selected silently.
