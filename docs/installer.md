# Windows installer

Phase 8 uses Inno Setup 6 because it reliably packages the existing self-contained native tree and supports non-admin per-user installation. Run `scripts/build-installer.ps1`; it first creates the portable payload and then invokes `iscc.exe`. Output goes to `artifacts/installer` and is not committed.

The installer targets Windows 10/11 x64, defaults to `%LocalAppData%/Programs/ImageConverter`, adds Start Menu and optional Desktop shortcuts, registers Add/Remove Programs, and supports repair by rerunning the same installer. AppId/version provide versioned upgrades. It installs no update service, telemetry or Explorer integration. Normal upgrade/uninstall preserves profile data; uninstall asks whether settings, presets, history and logs should be removed.

Known limitation: per-machine installation is not exposed in this phase. Downgrade behavior must be manually confirmed with the selected Inno Setup compiler before release signing.
