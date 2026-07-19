# Portable self-contained build

Run `scripts/publish-portable.ps1`. It creates `artifacts/releases/ImageConverter-win-x64-portable`, self-contained for Windows x64, with managed/native dependencies, README, licenses, third-party notices, versioned binaries and a manifest. Generated artifacts are ignored by Git.

The distribution contains `portable.mode`. With that marker, settings, presets, history and logs use application-local `Data`; conversion temporaries remain under the system temporary directory. If `Data` cannot be created, the application logs a warning and safely falls back to the user profile. Removing the marker restores profile storage. No global libvips, HEIF or LibRaw installation is required.
