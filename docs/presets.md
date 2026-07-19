# User-defined presets

Phase 8 stores user presets as JSON in the active application data directory. Schema version 1 contains an application version and an array of presets with stable GUID, trimmed name, description and supported `ConversionSettings`. Built-ins have fixed IDs, are immutable, and are never written to the user file.

Names are case-insensitively unique (80 characters maximum); descriptions are limited to 500 characters. Import accepts unknown JSON fields, rejects malformed/future schemas and invalid values, never deserializes runtime types, and never executes or automatically applies a preset. Conflicts support Skip, Import as Copy and Replace Existing User Preset; built-ins cannot be replaced. Replacement settings imported from a preset still require the normal explicit confirmation.

Image watermark presets store a path reference only. They do not embed files, permit URLs, or make a referenced file executable.
