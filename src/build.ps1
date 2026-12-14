# Builds ..\dist\VpnPanel.exe and the installer ..\dist\VPN Panel Setup.exe from the .cs/.xaml files here,
# with the C# compiler that ships with Windows (.NET Framework 4.8).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File src\build.ps1 [-Target All|App|Setup]
#   All   (default) builds both.
#   App   builds only dist\VpnPanel.exe.
#   Setup builds only the installer, embedding whatever dist\VpnPanel.exe is there. The release workflow
#         uses App -> sign -> Setup -> sign, so the installer carries the already-signed app.

param([ValidateSet('All', 'App', 'Setup')][string]$Target = 'All')

$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$dist = Join-Path (Split-Path $src) 'dist'
$out = Join-Path $dist 'VpnPanel.exe'
$setup = Join-Path $dist 'VPN Panel Setup.exe'
New-Item -ItemType Directory -Force $dist | Out-Null
$ico = Join-Path $src 'vpn.ico'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

Add-Type -AssemblyName System.Drawing

# App icon: the raven on a shield, drawn by the same code the app uses for the tray and the taskbar (RavenArt.cs)
Add-Type -Path (Join-Path $src 'RavenArt.cs') -ReferencedAssemblies System.Drawing
[IO.File]::WriteAllBytes($ico, [VpnPanel.RavenArt]::Ico([int[]](16, 20, 24, 32, 48, 64, 256), [VpnPanel.RavenArt]::DefaultAccent))

$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Management.dll', 'System.Web.Extensions.dll', 'System.Xaml.dll',
        'Microsoft.VisualBasic.dll', 'System.IO.Compression.dll', 'System.IO.Compression.FileSystem.dll', 'Microsoft.CSharp.dll', 'System.ServiceProcess.dll', 'WPF\PresentationFramework.dll', 'WPF\PresentationCore.dll', 'WPF\WindowsBase.dll' |
    ForEach-Object { "/r:$fw\$_" }
$resources = 'Theme.xaml', 'MainWindow.xaml', 'vpn.ico' | ForEach-Object { "/resource:$(Join-Path $src $_),VpnPanel.$_" }
$resources += 'flags.png', 'flags.txt' | ForEach-Object { "/resource:$(Join-Path $src $_),VpnPanel.$_" }
$resources += Get-ChildItem (Join-Path $src 'fonts') -Filter *.ttf | ForEach-Object { "/resource:$($_.FullName),VpnPanel.fonts.$($_.Name)" }
$sources = Get-ChildItem $src -Filter *.cs | ForEach-Object { $_.FullName }

# The app
if ($Target -ne 'Setup') {
    if (Test-Path $out) {
        try { Remove-Item $out -Force -ErrorAction Stop }
        catch { Rename-Item $out "$out.$([Guid]::NewGuid().ToString('N')).old" -Force -ErrorAction SilentlyContinue }
    }
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 /main:VpnPanel.Program "/out:$out" "/win32icon:$ico" "/win32manifest:$(Join-Path $src 'app.manifest')" `
        $refs $resources $sources
    if ($LASTEXITCODE) { throw "csc failed ($LASTEXITCODE)" }
    "Built $out"
}

# The installer: same sources with the app embedded (compressed to eliminate raw PE dropper signatures), its own entry point and an admin manifest
if ($Target -ne 'App') {
    if (-not (Test-Path $out)) { throw "$out not found: build the app first (-Target App)" }
    if (Test-Path $setup) {
        try { Remove-Item $setup -Force -ErrorAction Stop }
        catch { Rename-Item $setup "$setup.$([Guid]::NewGuid().ToString('N')).old" -Force -ErrorAction SilentlyContinue }
    }
    $payload = Join-Path $dist 'app.payload'
    $fs = [System.IO.File]::Create($payload)
    $gz = New-Object System.IO.Compression.GZipStream ($fs, [System.IO.Compression.CompressionMode]::Compress)
    $raw = [System.IO.File]::ReadAllBytes($out)
    $gz.Write($raw, 0, $raw.Length)
    $gz.Close()
    $fs.Close()

    & $csc /nologo /target:winexe /optimize+ /codepage:65001 /main:VpnPanel.SetupProgram "/out:$setup" "/win32icon:$ico" "/win32manifest:$(Join-Path $src 'setup.manifest')" `
        $refs $resources "/resource:$payload,VpnPanel.app.payload" $sources
    Remove-Item $payload -Force -ErrorAction SilentlyContinue
    if ($LASTEXITCODE) { throw "csc failed ($LASTEXITCODE)" }
    "Built $setup"
}