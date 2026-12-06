# Bat / tat TOAN BO mod cua R.E.P.O. chi bang 1 lenh.
#
# Co che: BepInEx 5 (Mono) duoc nap qua file proxy `winhttp.dll` dat o thu muc goc game.
# Doi ten file do -> game chay vanilla sach, khong mod nao duoc nap.
# Doi ten lai -> mod hoat dong tro lai. Khong xoa gi, khong mat config.
#
# Cach dung:
#   powershell -ExecutionPolicy Bypass -File toggle-mods.ps1 -Action Status
#   powershell -ExecutionPolicy Bypass -File toggle-mods.ps1 -Action Off
#   powershell -ExecutionPolicy Bypass -File toggle-mods.ps1 -Action On
#   powershell -ExecutionPolicy Bypass -File toggle-mods.ps1 -Action Off -GamePath "D:\Steam\steamapps\common\REPO"
#
# Luu y: script nay CHI dung cho ban cai BepInEx truc tiep vao thu muc game.
# Neu ban dung r2modman / Gale thi khong can script nay - bam "Start vanilla" trong mod manager.

param(
    [ValidateSet("Status", "Off", "On")][string]$Action = "Status",
    [string]$GamePath = ""
)

$ErrorActionPreference = "Stop"

# Cac ten file proxy ma BepInEx / doorstop co the dung
$ProxyNames = @("winhttp.dll", "version.dll")

function Find-RepoFolder {
    $steamDirs = @()

    foreach ($key in @("HKCU:\Software\Valve\Steam", "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam", "HKLM:\SOFTWARE\Valve\Steam")) {
        try {
            $sp = (Get-ItemProperty -Path $key -ErrorAction Stop).SteamPath
            if ($sp) { $steamDirs += ($sp -replace '/', '\') }
        } catch { }
    }

    $libs = @()
    foreach ($steam in $steamDirs) {
        $libs += $steam
        $vdf = Join-Path $steam "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            $txt = Get-Content $vdf -Raw
            [regex]::Matches($txt, '"path"\s+"([^"]+)"') | ForEach-Object {
                $libs += ($_.Groups[1].Value -replace '\\\\', '\')
            }
        }
    }

    foreach ($lib in ($libs | Select-Object -Unique)) {
        foreach ($name in @("REPO", "R.E.P.O.", "R.E.P.O")) {
            $candidate = Join-Path $lib "steamapps\common\$name"
            if (Test-Path $candidate) { return $candidate }
        }
    }
    return $null
}

function Show-PluginList([string]$root) {
    $plugins = Join-Path $root "BepInEx\plugins"
    if (-not (Test-Path $plugins)) { return }

    $dlls = Get-ChildItem -Path $plugins -Filter *.dll -Recurse -ErrorAction SilentlyContinue
    Write-Host ("    Mod dang cai : {0} file .dll" -f $dlls.Count)
    foreach ($d in $dlls) {
        $rel = $d.FullName.Substring($plugins.Length).TrimStart('\')
        Write-Host ("      - {0}" -f $rel)
    }
}

# ---------------------------------------------------------------- resolve

if (-not $GamePath) {
    $GamePath = Find-RepoFolder
    if (-not $GamePath) {
        Write-Host "Khong tim thay thu muc game R.E.P.O." -ForegroundColor Yellow
        Write-Host "Hay truyen duong dan thu cong:" -ForegroundColor Yellow
        Write-Host '  -GamePath "D:\Steam\steamapps\common\REPO"'
        exit 1
    }
}

if (-not (Test-Path $GamePath)) {
    throw "Khong thay thu muc: $GamePath"
}

$GamePath = (Resolve-Path $GamePath).Path
$hasBepInEx = Test-Path (Join-Path $GamePath "BepInEx")

Write-Host ""
Write-Host "Thu muc game : $GamePath"
Write-Host ""

# ---------------------------------------------------------------- status

if ($Action -eq "Status") {
    if (-not $hasBepInEx) {
        Write-Host "Khong co thu muc BepInEx -> game nay dang la ban goc (hoac mod do mod manager quan ly)." -ForegroundColor Green
    }

    $active = @()
    $disabled = @()
    foreach ($n in $ProxyNames) {
        if (Test-Path (Join-Path $GamePath $n)) { $active += $n }
        if (Test-Path (Join-Path $GamePath "$n.disabled")) { $disabled += $n }
    }

    if ($active.Count -gt 0) {
        Write-Host ("Trang thai   : DANG BAT MOD ({0})" -f ($active -join ", ")) -ForegroundColor Yellow
    } elseif ($disabled.Count -gt 0) {
        Write-Host ("Trang thai   : DA TAT MOD ({0})" -f ($disabled -join ", ")) -ForegroundColor Green
    } else {
        Write-Host "Trang thai   : khong thay file proxy -> game chay vanilla" -ForegroundColor Green
    }

    Show-PluginList $GamePath

    $profiles = Join-Path $env:APPDATA "r2modmanPlus-local\REPO\profiles"
    if (Test-Path $profiles) {
        Write-Host ""
        Write-Host "Profile r2modman/Gale:" -ForegroundColor Cyan
        Get-ChildItem $profiles -Directory | ForEach-Object {
            $modCount = 0
            $pd = Join-Path $_.FullName "BepInEx\plugins"
            if (Test-Path $pd) { $modCount = (Get-ChildItem $pd -Filter *.dll -Recurse -ErrorAction SilentlyContinue).Count }
            Write-Host ("      - {0} ({1} file .dll)" -f $_.Name, $modCount)
        }
        Write-Host "    -> Muon choi vanilla qua mod manager: chon profile trong, bam 'Start vanilla'."
    }

    Write-Host ""
    exit 0
}

# ---------------------------------------------------------------- on / off

if (-not $hasBepInEx) {
    Write-Host "Khong co thu muc BepInEx trong thu muc game." -ForegroundColor Yellow
    Write-Host "=> Ban dang dung r2modman/Gale. Hay doi profile trong mod manager, khong can script nay."
    exit 1
}

if ($Action -eq "Off") {
    $changed = 0
    foreach ($n in $ProxyNames) {
        $src = Join-Path $GamePath $n
        $dst = Join-Path $GamePath "$n.disabled"
        if (Test-Path $src) {
            if (Test-Path $dst) { Remove-Item $dst -Force }
            Move-Item $src $dst -Force
            Write-Host ("  da tat: {0} -> {0}.disabled" -f $n) -ForegroundColor Green
            $changed++
        }
    }

    if ($changed -eq 0) {
        Write-Host "  khong co file proxy nao dang bat (mod da tat tu truoc)." -ForegroundColor Yellow
    } else {
        Write-Host ""
        Write-Host "==> Mod DA TAT. Vao Steam bam Play la choi vanilla." -ForegroundColor Green
        Write-Host "    Bat lai bang: -Action On"
    }
}

if ($Action -eq "On") {
    $changed = 0
    foreach ($n in $ProxyNames) {
        $src = Join-Path $GamePath "$n.disabled"
        $dst = Join-Path $GamePath $n
        if (Test-Path $src) {
            if (Test-Path $dst) { Remove-Item $dst -Force }
            Move-Item $src $dst -Force
            Write-Host ("  da bat: {0}.disabled -> {0}" -f $n) -ForegroundColor Green
            $changed++
        }
    }

    if ($changed -eq 0) {
        Write-Host "  khong thay file .disabled nao de bat lai." -ForegroundColor Yellow
    } else {
        Write-Host ""
        Write-Host "==> Mod DA BAT lai." -ForegroundColor Green
    }
}

Show-PluginList $GamePath
Write-Host ""
