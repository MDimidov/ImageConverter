param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$output = Join-Path $repoRoot "artifacts/releases/ImageConverter-$Runtime-portable"
$project = Join-Path $repoRoot 'src/ImageConverter.App/ImageConverter.App.csproj'
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
New-Item -ItemType Directory -Path $output | Out-Null
dotnet publish $project --configuration $Configuration --runtime $Runtime --self-contained true --output $output /p:PublishSingleFile=false
if ($LASTEXITCODE -ne 0) { throw "Portable publish failed with exit code $LASTEXITCODE." }
New-Item -ItemType File -Path (Join-Path $output 'portable.mode') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repoRoot 'README.md') -Destination (Join-Path $output 'README.md')
Copy-Item -LiteralPath (Join-Path $repoRoot 'LICENSE.txt') -Destination (Join-Path $output 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $repoRoot 'THIRD-PARTY-NOTICES.txt') -Destination (Join-Path $output 'THIRD-PARTY-NOTICES.txt')
$manifest = Get-ChildItem -LiteralPath $output -File -Recurse | ForEach-Object { [pscustomobject]@{ Path = $_.FullName.Substring($output.Length + 1); Bytes = $_.Length } }
$manifest | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'release-manifest.json') -Encoding utf8
Write-Host "Portable release created: $output"
