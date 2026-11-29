# Chép mod đã build vào thư mục BepInEx/plugins de test nhanh, khong can mod manager.
#
# Cach dung:
#   pwsh -File install-local.ps1 -Target "C:\Program Files (x86)\Steam\steamapps\common\REPO"
#   pwsh -File install-local.ps1 -Target "$env:APPDATA\r2modmanPlus-local\REPO\profiles\Mod Dev" -IsProfile
#
# -IsProfile: Target la thu muc profile cua r2modman/Gale (script tu noi them \BepInEx\plugins)

param(
    [Parameter(Mandatory = $true)][string]$Target,
    [string]$ProjectDir = (Join-Path $PSScriptRoot "..\starter-mod"),
    [string]$Configuration = "Release",
    [switch]$IsProfile
)

$ErrorActionPreference = "Stop"
$ProjectDir = (Resolve-Path $ProjectDir).Path
$manifest = Get-Content (Join-Path $ProjectDir "manifest.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$name = $manifest.name

Push-Location $ProjectDir
try {
    dotnet build -c $Configuration --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Build that bai." }
} finally { Pop-Location }

$dll = Join-Path $ProjectDir "bin\$Configuration\netstandard2.1\$name.dll"
if (-not (Test-Path $dll)) { throw "Khong thay $dll" }

$pluginsDir = Join-Path $Target "BepInEx\plugins"
if (-not (Test-Path (Join-Path $Target "BepInEx"))) {
    throw "Khong thay thu muc BepInEx trong '$Target'. Hay cai BepInExPack truoc (hoac chay game 1 lan sau khi cai)."
}

$destDir = Join-Path $pluginsDir $name
New-Item -ItemType Directory -Force -Path $destDir | Out-Null
Copy-Item $dll $destDir -Force

Write-Host "==> Da cai $name.dll vao $destDir" -ForegroundColor Green
Write-Host "    Mo game va xem log: $(Join-Path $Target 'BepInEx\LogOutput.log')"
