# HEIC and HEIF Support

HEIC and HEIF are detected from ISO BMFF `ftyp` brands, not only from file extensions. Recognized brands include `heic`, `heix`, `hevc`, `hevx`, `heim`, `heis`, `mif1`, and `msf1`; generic MP4/BMFF files are rejected.

Runtime support depends on the packaged NetVips/libvips native build:

- HEIC/HEIF input requires decode capability.
- HEIC output requires encode capability.
- HEIF is input-only in the current UI.

The application probes codec capability at startup without crashing on probe failure. Missing decode or encode support is exposed as unavailable and reported as a per-file error. HEIC output is never silently changed to another format when invoked programmatically; stale persisted HEIC output settings recover to WebP in the UI.

HEIC output uses the selected preset quality. Alpha is flattened to white unless alpha-capable HEIC encoding is explicitly confirmed in a future implementation, and a warning is returned.

Safe replacement remains same-format only. HEIC-to-HEIC replacement is allowed only when decode and encode support exist and all existing verification, size, backup, transparency, and path checks pass. HEIF replacement is rejected.
