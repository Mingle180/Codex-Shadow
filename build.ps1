[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) { throw 'The x64 .NET Framework C# compiler is required.' }
    $out = Join-Path $PSScriptRoot 'build'
    [void][IO.Directory]::CreateDirectory($out)
    $files = @(Get-ChildItem -LiteralPath .\cursors -File | Where-Object { $_.Extension -in '.ani','.cur' } | Sort-Object Name)
    $cursors = @($files | Where-Object { $_.BaseName -notlike '*-Small' })
    if ($files.Count -ne 23 -or $cursors.Count -ne 17) { throw 'Expected 17 Windows roles and six arrow pairs.' }
    $rows = @()
    $small = @()
    $pairs = @()
    for ($i = 0; $i -lt $cursors.Count; $i++) {
        $f = $cursors[$i]
        if ($f.Name -notmatch '^\d\d-[A-Za-z]+(-Large)?\.(cur|ani)$' -or [int]$f.Name.Substring(0,2) -ne $i+1) {
            throw "Unexpected cursor at slot $i"
        }
        $rows += '"' + (Get-FileHash -LiteralPath $f.FullName).Hash + '"'
        if ($f.BaseName -like '*-Large') {
            $peer = $f.Name.Replace('-Large','-Small')
            $small += '"' + (Get-FileHash -LiteralPath (Join-Path 'cursors' $peer)).Hash + '"'
            $pairs += "/resource:cursors\$($f.Name),arrow.$i.Large", "/resource:cursors\$peer,arrow.$i.Small"
        } else { $small += 'null' }
    }
    if ($pairs.Count -ne 12) { throw 'Missing arrow pairs.' }
    $manifest = 'namespace CodexTilt { internal static class CursorManifest { internal static readonly string[] Hashes = {' + ($rows -join ',') + '}; internal static readonly string[] SmallHashes = {' + ($small -join ',') + '}; } }'
    [IO.File]::WriteAllText((Join-Path $out 'CursorManifest.cs'), $manifest, [Text.Encoding]::ASCII)
    $base = @('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
    $common = @('src\Language.cs','src\Arrows.cs','src\Profile.cs','build\CursorManifest.cs')
    $app = @('/target:winexe','/win32manifest:src\app.manifest','/win32icon:src\assets\tray.ico')
    $tilt = $pairs + @('/resource:src\assets\frames.bin,tilt.frames','/resource:src\assets\frames-small.bin,tilt.small','src\Motion.cs') + $common
    $setup = @('/r:System.Runtime.Serialization.dll','src\Scheme.cs') + $common
    & $csc @base @app /out:build\CodexTilt.exe @tilt src\Engine.cs src\App.cs
    if ($LASTEXITCODE -ne 0) { throw 'CodexTilt build failed.' }
    & $csc @base @app /out:build\Setup.exe /resource:src\assets\strip.png,strip.png /resource:src\assets\strip-small.png,strip-small.png @setup src\Setup.cs
    if ($LASTEXITCODE -ne 0) { throw 'Setup build failed.' }
    if ($Test) {
        & $csc @base /target:exe /out:build\MotionTests.exe @tilt test\MotionTests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Motion test build failed.' }
        & $csc @base /target:exe /out:build\SchemeTests.exe @pairs @setup test\SchemeTests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Scheme test build failed.' }
        & .\build\SchemeTests.exe
        if ($LASTEXITCODE -ne 0) { throw 'Setup tests failed.' }
        & .\build\MotionTests.exe
        if ($LASTEXITCODE -ne 0) { throw 'Tilt tests failed.' }
    }
    Write-Output 'Built build\Setup.exe and build\CodexTilt.exe.'
} finally { Pop-Location }
