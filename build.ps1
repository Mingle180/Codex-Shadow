[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) { throw 'The x64 .NET Framework C# compiler is required.' }
    $out = Join-Path $PSScriptRoot 'build'
    [void][IO.Directory]::CreateDirectory($out)
    $cursors = @(Get-ChildItem -LiteralPath .\cursors -File | Where-Object { $_.Extension -in '.ani','.cur' } | Sort-Object Name)
    if ($cursors.Count -ne 17) { throw 'Expected 17 Windows cursors.' }
    $rows = $cursors | ForEach-Object { '"' + (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash + '"' }
    $manifest = 'namespace CodexTilt { internal static class CursorManifest { internal static readonly string[] Hashes = {' + ($rows -join ',') + '}; } }'
    [IO.File]::WriteAllText((Join-Path $out 'CursorManifest.cs'), $manifest, [Text.Encoding]::ASCII)
    $base = @('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Windows.Forms.dll','/r:System.Drawing.dll')
    $app = @('/target:winexe','/win32manifest:src\app.manifest','/win32icon:src\assets\tray.ico')
    $tilt = @('/resource:src\assets\frames.bin,tilt.frames','src\Motion.cs','src\Language.cs')
    $setup = @('/r:System.Runtime.Serialization.dll','src\Language.cs','src\Scheme.cs','build\CursorManifest.cs')
    & $csc @base @app /out:build\CodexTilt.exe @tilt src\Engine.cs src\App.cs
    if ($LASTEXITCODE -ne 0) { throw 'CodexTilt build failed.' }
    & $csc @base @app /out:build\Setup.exe /resource:src\assets\strip.png,strip.png @setup src\Setup.cs
    if ($LASTEXITCODE -ne 0) { throw 'Setup build failed.' }
    if ($Test) {
        & $csc @base /target:exe /out:build\MotionTests.exe @tilt test\MotionTests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Motion test build failed.' }
        & $csc @base /target:exe /out:build\SchemeTests.exe @setup test\SchemeTests.cs
        if ($LASTEXITCODE -ne 0) { throw 'Scheme test build failed.' }
        & .\build\SchemeTests.exe
        if ($LASTEXITCODE -ne 0) { throw 'Setup tests failed.' }
        & .\build\MotionTests.exe
        if ($LASTEXITCODE -ne 0) { throw 'Tilt tests failed.' }
    }
    Write-Output 'Built build\Setup.exe and build\CodexTilt.exe.'
} finally { Pop-Location }
