param([string]$OutputName = 'PulseControllerStudio.exe')
$ErrorActionPreference = 'Stop'

$sdkVersion = (& dotnet --version 2>$null | Out-String).Trim()
Write-Host "Detected .NET SDK version: '$sdkVersion'"
if ($sdkVersion -notmatch '^10\.') {
    throw '.NET 10 SDK bulunamadı. .NET 10 SDK kurup betiği yeniden çalıştır.'
}

$installerPath = Join-Path $env:TEMP 'viiper-windows-amd64.exe'
$installerUrl = 'https://github.com/Alia5/VIIPER/releases/download/v0.9.0/viiper-windows-amd64.exe'
$expectedSha256 = '142c144f6abee8b8a5f6a1abbc7018683444de71d2e45102cde6aaab9b2223e6'

Write-Host 'Resmî VIIPER kurulum bileşeni indiriliyor...' -ForegroundColor Cyan
Invoke-WebRequest -Uri $installerUrl -OutFile $installerPath
$actualSha256 = (Get-FileHash -LiteralPath $installerPath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualSha256 -ne $expectedSha256) {
    Remove-Item -LiteralPath $installerPath -Force -ErrorAction SilentlyContinue
    throw 'VIIPER kurulum bileşeninin SHA-256 doğrulaması başarısız oldu.'
}

$publishDir = Join-Path $env:TEMP 'PulseControllerStudio-publish'
if (Test-Path -LiteralPath $publishDir) { Remove-Item -LiteralPath $publishDir -Recurse -Force }
$project = Join-Path $PSScriptRoot 'PulseControllerStudio.csproj'
& dotnet publish $project --configuration Release --runtime win-x64 --self-contained true `
    --output $publishDir `
    '-p:PublishSingleFile=true' `
    '-p:IncludeNativeLibrariesForSelfExtract=true' `
    '-p:IncludeAllContentForSelfExtract=true' `
    '-p:EnableCompressionInSingleFile=true' `
    "-p:ViiperInstallerPath=$installerPath"
if ($LASTEXITCODE -ne 0) { throw "Tek EXE derlemesi başarısız oldu (kod $LASTEXITCODE)." }

$output = Join-Path $PSScriptRoot $OutputName
Copy-Item -LiteralPath (Join-Path $publishDir 'PulseControllerStudio.exe') -Destination $output -Force
Write-Host "Hazır (uygulama, .NET çalışma zamanı ve VIIPER kurulum bileşeni tek EXE içinde): $output" -ForegroundColor Green
