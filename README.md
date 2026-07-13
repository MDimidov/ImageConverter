# Image Converter

Windows desktop batch image converter built with C#, .NET 10, WPF, MVVM, dependency injection, Serilog, xUnit, and NetVips.

## Phase 1 status

This repository currently implements the Project Foundation milestone:

- layered solution structure across App, Core, Infrastructure, and tests;
- signature-based source format detection for JPEG, PNG, WebP, TIFF, and GIF;
- lightweight file import and inspection pipeline;
- WPF Generic Host startup with dependency injection, Serilog, and JSON configuration;
- invalid settings recovery to safe defaults;
- MVVM main window with file import, folder import, drag and drop, duplicate prevention, and asynchronous inspection;
- queue and conversion service placeholders for later phases.

## Current limitations

- actual image conversion and encoding are intentionally not implemented yet;
- thumbnail generation is a placeholder integration point;
- queue execution, pause, and cancel are currently UI-safe placeholders outside folder scanning.

## Development

Run the standard toolchain from the solution root:

- `dotnet restore`
- `dotnet build`
- `dotnet test`
