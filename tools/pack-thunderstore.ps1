# Script đóng gói mod R.E.P.O. thành file .zip chuẩn Thunderstore.
# Cách dùng:
#   pwsh -File pack-thunderstore.ps1
#   pwsh -File pack-thunderstore.ps1 -Namespace ten_cua_ban -ProjectDir ..\starter-mod
#
# Yêu cầu: đã cài .NET SDK 9+ và file manifest.json nằm trong thư mục project.

param(
    [string]$ProjectDir = (Join-Path $PSScriptRoot "..\starter-mod"),
    [string]$Namespace  = "trann",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$ProjectDir = (Resolve-Path $ProjectDir).Path
$manifestPath = Join-Path $ProjectDir "manifest.json"
if (-not (Test-Path $manifestPath)) { throw "Khong tim thay manifest.json trong $ProjectDir" }

$manifest = Get-Content $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$name = $manifest.name
$version = $manifest.version_number

Write-Host "==> Build $name $version ($Configuration)" -ForegroundColor Cyan
Push-Location $ProjectDir
try {
    dotnet build -c $Configuration --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Build that bai." }
} finally {
    Pop-Location
}

$outDir = Join-Path $ProjectDir "bin\$Configuration\netstandard2.1"
$dll = Join-Path $outDir "$name.dll"
if (-not (Test-Path $dll)) {
    # AssemblyName trong .csproj co the khac manifest.name -> lay .dll duy nhat trong output
    $candidates = @(Get-ChildItem $outDir -Filter *.dll -ErrorAction SilentlyContinue)
    if ($candidates.Count -eq 1) {
        $dll = $candidates[0].FullName
        Write-Host "    (dung $($candidates[0].Name) thay cho $name.dll)" -ForegroundColor DarkGray
    } else {
        throw "Khong tim thay DLL trong $outDir. Kiem tra AssemblyName trong .csproj."
    }
}

$stage = Join-Path ([System.IO.Path]::GetTempPath()) ("repopack_" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $stage | Out-Null

# Cau truc zip chuan: metadata + dll o ngay goc (mod manager se giai nen vao BepInEx/plugins/<Author>-<Name>/)
Copy-Item $dll $stage
foreach ($f in @("manifest.json", "README.md", "CHANGELOG.md", "icon.png")) {
    $src = Join-Path $ProjectDir $f
    if (Test-Path $src) { Copy-Item $src $stage }
    else { Write-Warning "Thieu $f (Thunderstore yeu cau README.md, CHANGELOG.md va icon.png 256x256)" }
}

$dist = Join-Path $ProjectDir "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$zip = Join-Path $dist ("{0}-{1}-{2}.zip" -f $Namespace, $name, $version)
if (Test-Path $zip) { Remove-Item $zip -Force }

Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $stage -Recurse -Force

Write-Host ""
Write-Host "==> Xong: $zip" -ForegroundColor Green
Write-Host "    Kich thuoc: $([math]::Round((Get-Item $zip).Length / 1KB, 1)) KB"
Write-Host "    Upload tai: https://thunderstore.io/c/repo/create/"
