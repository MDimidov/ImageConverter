param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'publish-portable.ps1') -Configuration $Configuration
$compiler = Get-Command iscc.exe -ErrorAction SilentlyContinue
if ($null -eq $compiler) { throw 'Installer build failure: Inno Setup 6 compiler (iscc.exe) is not installed or not on PATH.' }
& $compiler.Source (Join-Path $repoRoot 'installer/ImageConverter.iss')
if ($LASTEXITCODE -ne 0) { throw "Installer build failure: ISCC exited with $LASTEXITCODE." }
