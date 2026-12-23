# Package only the enumerated release files. Does not install or launch anything.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $root = (Get-Location).Path
    $out = Join-Path $root 'dist'
    [void][IO.Directory]::CreateDirectory($out)
    $full = [ordered]@{ 'Setup.exe'='build/Setup.exe'; 'CodexTilt.exe'='build/CodexTilt.exe'; 'README.txt'='tools/windows.txt'; 'LICENSE'='LICENSE' }
    $art = [ordered]@{ 'README.txt'='tools/cursors.txt'; 'LICENSE'='LICENSE' }
    $inputs = @(Get-ChildItem -LiteralPath 'cursors' -File | Where-Object { $_.Name -match '^\d\d-[A-Za-z]+(-(Large|Small))?\.(cur|ani)$' } | Sort-Object Name)
    $paired = @($inputs | Where-Object { $_.BaseName -like '*-Large' })
    if ($inputs.Count -ne 23 -or $paired.Count -ne 6) { throw 'Expected 17 roles and six arrow pairs.' }
    foreach ($pair in $paired) {
        if ($pair.Name.Replace('-Large','-Small') -notin $inputs.Name) { throw "Missing alternate size for $pair" }
    }
    foreach ($f in $inputs) {
        $relative = 'cursors/' + $f.Name
        $full[$relative] = $relative
        # Offer complete folders for manual installation. Keep size suffixes
        # in the previews, and one unambiguous file per role in each scheme.
        foreach ($size in 'Large','Small') {
            if ($f.BaseName -match '-(Large|Small)$' -and $Matches[1] -ne $size) { continue }
            $manual = $f.Name -replace '-(Large|Small)\.','.'
            $art.Add("cursors/$size/$manual", $relative)
        }
        $role = $f.BaseName.Substring(3) -replace '-Large$',''
        $art["PNG/256px/$($f.BaseName).png"] = "docs/art/$role.png"
        $art["PNG/48px/$($f.BaseName).png"] = "docs/art/native/$role.png"
    }

    foreach ($size in 'Large','Small') {
        if (@($art.Keys | Where-Object { $_ -like "cursors/$size/*" }).Count -ne 17) { throw "Incomplete $size set" }
    }
    function New-VerifiedPackage([string]$Name, $Map) {
        $stage = Join-Path $out ($Name + '.' + [guid]::NewGuid().ToString('N') + '.tmp')
        $zip = [IO.Compression.ZipFile]::Open($stage, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($pair in $Map.GetEnumerator()) {
                $inputPath = Join-Path $root $pair.Value
                $entry = $zip.CreateEntry($pair.Key, [IO.Compression.CompressionLevel]::Optimal)
                $entry.LastWriteTime = [DateTimeOffset]::new(2026,12,23,0,0,0,[TimeSpan]::Zero)
                $from = [IO.File]::OpenRead($inputPath)
                try {
                    $to = $entry.Open()
                    try { $from.CopyTo($to) } finally { $to.Dispose() }
                } finally { $from.Dispose() }
            }
        } finally { $zip.Dispose() }
        $zip = [IO.Compression.ZipFile]::OpenRead($stage)
        try {
            if ($zip.Entries.Count -ne $Map.Count) { throw 'Entry count mismatch.' }
            foreach ($pair in $Map.GetEnumerator()) {
                $stream = $zip.GetEntry($pair.Key).Open()
                try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
                finally { $stream.Dispose() }
                if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $root $pair.Value) -Algorithm SHA256).Hash) {
                    throw "Mismatch in $($pair.Key)"
                }
            }
        } finally { $zip.Dispose() }
        $dest = Join-Path $out $Name
        if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($dest)) -ne $out -or
            [IO.Path]::GetDirectoryName((Resolve-Path -LiteralPath $stage).Path) -ne $out) {
            throw 'Unexpected archive location.'
        }
        Move-Item -LiteralPath $stage -Destination $dest -Force
        $hash = (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $Name"
    }
    $lines = @(
        New-VerifiedPackage 'Codex-Shadow-Windows-x64.zip' $full
        New-VerifiedPackage 'Codex-Shadow-Cursors.zip' $art
    )
    [IO.File]::WriteAllLines((Join-Path $out 'SHA256SUMS.txt'), [string[]]$lines, [Text.Encoding]::ASCII)
    $lines
} finally { Pop-Location }
