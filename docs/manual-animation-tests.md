# Manual animation tests

Run each scenario in a clean self-contained Windows x64 publish and confirm the UI remains responsive.

- Import a static GIF and static WebP: Animated must be No and Frames must be 1.
- Import animated GIF and WebP with unequal delays and loop metadata: verify Animated, Frames, duration, and loop diagnostics.
- KeepAnimation to GIF/WebP: unsupported combinations must be unavailable or fail clearly; supported outputs must reopen with matching frame count.
- FirstFrameOnly to PNG and JPEG: confirm the composed first canvas; confirm animation warning and, for transparent JPEG, one distinct transparency warning.
- ExportFrames to PNG: confirm zero-padded order, correct composed canvases, exact frame count, and conflict-safe directory suffix.
- Reject: animated item fails without touching its source while later queue items continue.
- Cancel during frame export: confirm no final sequence and no staging directory remains.
- Test transparent animation, corrupt GIF/WebP, more than 1,000 frames, and more than 500 megapixels total frame area.
- Enable replacement: ExportFrames must never replace; FirstFrameOnly must require AllowAnimationLoss; preserved same-format animation must require backup and frame-count verification.
- Temporarily remove/disable an animated encoder and confirm KeepAnimation is unavailable and never emits a static output.
