$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "C# compiler not found: $csc" }

$sources = Get-ChildItem (Join-Path $root 'src\*.cs') | ForEach-Object { $_.FullName }
$refs = @(
  'System.dll',
  'System.Core.dll',
  'System.Drawing.dll',
  'System.Windows.Forms.dll',
  'System.Web.Extensions.dll'
) | ForEach-Object { "/r:$_" }

$out = Join-Path $root 'LiteFinder.exe'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
  "/win32icon:$(Join-Path $root 'assets\app.ico')" `
  "/win32manifest:$(Join-Path $root 'src\app.manifest')" `
  "/resource:$(Join-Path $root 'assets\app.png'),app.png" `
  "/out:$out" `
  $refs $sources

if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
Get-Item $out | Select-Object FullName, Length, LastWriteTime