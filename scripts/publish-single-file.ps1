param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$releasesRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'artifacts/releases'))
$output = [System.IO.Path]::GetFullPath((Join-Path $releasesRoot "ImageConverter-$Runtime-single-file"))
$project = Join-Path $repoRoot 'src/ImageConverter.App/ImageConverter.App.csproj'

if (-not $output.StartsWith($releasesRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Unsafe single-file output path: $output"
}

if (Test-Path -LiteralPath $output) {
    Remove-Item -LiteralPath $output -Recurse -Force
}

New-Item -ItemType Directory -Path $output | Out-Null

dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    --output $output `
    /p:PublishSingleFile=true `
    /p:IncludeNativeLibrariesForSelfExtract=true `
    /p:IncludeAllContentForSelfExtract=true `
    /p:EnableCompressionInSingleFile=true `
    /p:DebugType=None `
    /p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "Single-file publish failed with exit code $LASTEXITCODE."
}

$publishedExecutable = Join-Path $output 'ImageConverter.App.exe'
$finalExecutable = Join-Path $output 'ImageConverter.exe'
if (-not (Test-Path -LiteralPath $publishedExecutable -PathType Leaf)) {
    throw 'Single-file publish did not produce ImageConverter.App.exe.'
}

Move-Item -LiteralPath $publishedExecutable -Destination $finalExecutable
$unexpectedFiles = @(Get-ChildItem -LiteralPath $output -File -Recurse | Where-Object FullName -ne $finalExecutable)
if ($unexpectedFiles.Count -ne 0) {
    throw "Single-file publish produced unexpected additional files: $($unexpectedFiles.FullName -join ', ')"
}

$hash = Get-FileHash -LiteralPath $finalExecutable -Algorithm SHA256
Write-Host "Standalone executable created: $finalExecutable"
Write-Host "Size: $((Get-Item -LiteralPath $finalExecutable).Length) bytes"
Write-Host "SHA256: $($hash.Hash)"
