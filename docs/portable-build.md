# Portable self-contained build

## Standalone executable

Run `scripts/publish-single-file.ps1`. It creates one self-contained Windows x64 file at `artifacts/releases/ImageConverter-win-x64-single-file/ImageConverter.exe`. The .NET runtime, managed assemblies, native image libraries, `appsettings.json`, and LibRaw tools are bundled into the executable and extracted automatically by the .NET single-file host when required. The target computer does not need the .NET runtime, libvips, ImageMagick, HEIF support, or LibRaw installed globally.

The standalone build stores settings, presets, history, and logs under the current user's `%APPDATA%\ImageConverter` directory. This keeps persistent data outside the temporary extraction directory and lets the executable remain a single movable file. It targets 64-bit Windows 10/11-compatible systems. GitHub Actions runs the Release tests, creates the executable, and uploads it as the `ImageConverter-win-x64-standalone` artifact for pull requests, `main`, version tags, and manual runs.

## Portable folder

Run `scripts/publish-portable.ps1`. It creates `artifacts/releases/ImageConverter-win-x64-portable`, self-contained for Windows x64, with managed/native dependencies, README, licenses, third-party notices, versioned binaries and a manifest. Generated artifacts are ignored by Git.

The distribution contains `portable.mode`. With that marker, settings, presets, history and logs use application-local `Data`; conversion temporaries remain under the system temporary directory. If `Data` cannot be created, the application logs a warning and safely falls back to the user profile. Removing the marker restores profile storage. No global libvips, HEIF or LibRaw installation is required.
