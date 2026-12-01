# Zloží zhasni.exe kompilátorom, ktorý je súčasťou Windowsu. Netreba nič inštalovať.
#   .\build.ps1            zostaví appku a spustí testy
#   .\build.ps1 -Package   navyše zabalí zip na release do dist\
param([switch]$Package)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc = "$fw\csc.exe"
$obj = Join-Path $root 'obj'
New-Item -ItemType Directory -Force $obj | Out-Null

# Fonty a obrázky idú dovnútra exe ako WPF zdroje (kľúče musia byť malými písmenami).
$res = Join-Path $obj 'zhasni.g.resources'
$writer = New-Object System.Resources.ResourceWriter $res
foreach ($dir in 'fonts', 'assets') {
    foreach ($f in Get-ChildItem (Join-Path $root $dir) -File) {
        if ($f.Extension -notin '.ttf', '.png', '.ico') { continue }
        $stream = New-Object System.IO.MemoryStream (, [IO.File]::ReadAllBytes($f.FullName))
        $writer.AddResource("$dir/$($f.Name)".ToLowerInvariant(), $stream)
    }
}
$writer.Close()

$wpf = "$fw\WPF"
& $csc /nologo /codepage:65001 /warn:4 /optimize+ /target:winexe /platform:x64 `
    "/out:$root\zhasni.exe" "/win32icon:$root\assets\icon.ico" "/win32manifest:$root\app.manifest" `
    "/resource:$res,zhasni.g.resources" `
    "/r:$wpf\PresentationFramework.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\WindowsBase.dll" `
    "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\UIAutomationProvider.dll" `
    "/r:$fw\System.Xaml.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "$root\src\*.cs"
if ($LASTEXITCODE) { throw 'Kompilácia appky zlyhala.' }

& $csc /nologo /codepage:65001 /platform:x64 "/out:$obj\tests.exe" `
    "$root\tests\Tests.cs" "$root\src\Engine.cs" "$root\src\Power.cs"
if ($LASTEXITCODE) { throw 'Kompilácia testov zlyhala.' }
& "$obj\tests.exe"
if ($LASTEXITCODE) { throw 'Testy neprešli.' }
"Hotovo: $root\zhasni.exe"

if ($Package) {
    $v = [Diagnostics.FileVersionInfo]::GetVersionInfo("$root\zhasni.exe").FileVersion -replace '\.0$', ''
    $dist = Join-Path $root 'dist'
    $stage = Join-Path $dist 'zhasni'
    if (Test-Path $stage) { Remove-Item $stage -Recurse }
    New-Item -ItemType Directory -Force "$stage\licenses" | Out-Null
    Copy-Item "$root\zhasni.exe", "$root\README.md", "$root\README.sk.md", "$root\LICENSE" $stage
    Copy-Item "$root\fonts\OFL-*.txt" "$stage\licenses"
    Compress-Archive -Path $stage -DestinationPath "$dist\zhasni-v$v.zip" -Force
    "Zabalené: $dist\zhasni-v$v.zip"
}
