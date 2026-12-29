param(
    [switch]$TestManifest
)
# FURY OPTIMIZATOR - Windows build (self-contained single-file .NET 8 exe)
# Requirements: .NET 8 SDK. Lookup order: .\_tools\dotnet  ->  %USERPROFILE%\.dotnet8  -> %DOTNET_ROOT%  -> dotnet on PATH.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "windows\FuryOptimizator.csproj"
$outDir = Join-Path $root "dist\win_build"

$dotnet = $null
$candidates = @(
    (Join-Path $root "_tools\dotnet\dotnet.exe"),
    (Join-Path $env:USERPROFILE ".dotnet8\dotnet.exe")
)
if ($env:DOTNET_ROOT) { $candidates += (Join-Path $env:DOTNET_ROOT "dotnet.exe") }
foreach ($c in $candidates) { if (Test-Path $c) { $dotnet = $c; break } }
if (-not $dotnet) {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { $dotnet = $cmd.Source }
}
if (-not $dotnet) { throw ".NET 8 SDK not found. Install it or set DOTNET_ROOT." }

$env:DOTNET_ROOT = Split-Path -Parent $dotnet
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

$pubArgs = @(
    "publish", $csproj, "-c", "Release", "-r", "win-x64",
    "--self-contained", "true",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:DebugType=none",
    "-p:DebugSymbols=false",
    "-o", $outDir
)
if ($TestManifest) { $pubArgs += "-p:ApplicationManifest=app.test.manifest" }

& $dotnet @pubArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$exe = Join-Path $outDir "FURY_OPTIMIZATOR.exe"
$dest = Join-Path $root "dist\FURY_OPTIMIZATOR.exe"
if ($TestManifest) {
    Write-Host "Test build (asInvoker): $exe"
} else {
    Copy-Item $exe $dest -Force
    $fi = Get-Item $dest
    "{0}  {1:N2} MB  sha256={2}" -f $fi.FullName, ($fi.Length / 1MB), (Get-FileHash $dest -Algorithm SHA256).Hash
}
