param(
    [string]$Version = "2.0.0"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'LiteFinder'
$zip = Join-Path $dist ("LiteFinder-v{0}.zip" -f $Version)

& (Join-Path $root 'build.ps1')

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Copy-Item (Join-Path $root 'LiteFinder.exe') (Join-Path $stage 'LiteFinder.exe') -Force
Copy-Item (Join-Path $root 'README.md') $stage -Force
Copy-Item (Join-Path $root 'README.zh-CN.md') $stage -Force
Copy-Item (Join-Path $root 'LICENSE') $stage -Force
Copy-Item (Join-Path $root 'screenshots') $stage -Recurse -Force

$hash = Get-FileHash (Join-Path $stage 'LiteFinder.exe') -Algorithm SHA256
$sums = "SHA256 (LiteFinder.exe) = $($hash.Hash)"
Set-Content -Path (Join-Path $stage 'SHA256SUMS.txt') -Value $sums -Encoding ASCII

Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

$zipHash = Get-FileHash $zip -Algorithm SHA256
Set-Content -Path (Join-Path $dist 'SHA256SUMS.txt') -Value ("{0}  {1}`n{2}  LiteFinder.exe" -f $zipHash.Hash, (Split-Path $zip -Leaf), $hash.Hash) -Encoding ASCII

Get-Item $zip | Select-Object FullName, Length, LastWriteTime