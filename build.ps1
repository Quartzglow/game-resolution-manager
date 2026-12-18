$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

$sources = Get-ChildItem -Path $root -Filter '*.cs' | ForEach-Object { $_.FullName }
$exe = Join-Path $root 'GameResolutionManager.exe'
$icon = Join-Path $root 'app.ico'
$manifest = Join-Path $root 'app.manifest'

& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 `
    /out:"$exe" /win32icon:"$icon" /win32manifest:"$manifest" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.Runtime.Serialization.dll /r:System.Xml.dll $sources

if ($LASTEXITCODE -ne 0) { throw "Build failed with code $LASTEXITCODE" }

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\GameResolutionManager'
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
Copy-Item $exe (Join-Path $installDir 'GameResolutionManager.exe') -Force
Copy-Item $icon (Join-Path $installDir 'app.ico') -Force
$readme = Join-Path $root 'README.md'
if (Test-Path $readme) { Copy-Item $readme (Join-Path $installDir 'README.md') -Force }

$desktop = [Environment]::GetFolderPath('Desktop')
$shortcutPath = Join-Path $desktop 'Game Resolution Manager.lnk'
$ws = New-Object -ComObject WScript.Shell
$shortcut = $ws.CreateShortcut($shortcutPath)
$shortcut.TargetPath = Join-Path $installDir 'GameResolutionManager.exe'
$shortcut.WorkingDirectory = $installDir
$shortcut.IconLocation = (Join-Path $installDir 'GameResolutionManager.exe') + ',0'
$shortcut.Description = 'Auto resolution switcher for games'
$shortcut.Save()

Write-Host "Built: $exe"
Write-Host "Installed: $installDir"
Write-Host "Shortcut: $shortcutPath"
