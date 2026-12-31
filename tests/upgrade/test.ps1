param([string]$Framework)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\..'
$dir = Join-Path $root ('bin\checks\update test ' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dir | Out-Null
$exe = Join-Path $dir 'MikuDesk.exe'
$next = Join-Path $dir 'next.bin'
$flags = @('/nologo','/platform:anycpu','/optimize+','/codepage:65001','/warn:4','/target:winexe')
foreach ($ref in 'System.Runtime.Serialization.dll','System.Xml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','System.Xaml.dll','WPF\PresentationFramework.dll') {
    $flags += '/reference:' + (Join-Path $Framework $ref)
}
$files = @((Join-Path $root 'AppUpdater.cs'),(Join-Path $root 'UpdateInstaller.cs'),(Join-Path $PSScriptRoot 'Probe.cs'))
foreach ($version in 'old','new') {
    $opts = @($flags) + "/out:$exe"
    if ($version -eq 'new') { $opts += '/define:NEW_BUILD' }
    & (Join-Path $Framework 'csc.exe') @opts @files
    if ($LASTEXITCODE) { throw "Could not build $version test executable" }
    Copy-Item -LiteralPath $exe -Destination (Join-Path $dir "$version.bin")
}
Copy-Item -LiteralPath (Join-Path $dir 'new.bin') -Destination $next
Copy-Item -LiteralPath (Join-Path $dir 'old.bin') -Destination $exe -Force
$process = Start-Process -WindowStyle Hidden -FilePath $exe -WorkingDirectory $dir -PassThru
if (!$process.WaitForExit(20000) -or $process.ExitCode -ne 0) {
    if (Test-Path (Join-Path $dir 'error.txt')) { Get-Content (Join-Path $dir 'error.txt') }
    throw "Test update failed to start in $dir"
}
$marker = Join-Path $dir 'started.txt'
for ($n = 0; $n -lt 200; $n++) {
    $pending = @(Get-ChildItem -LiteralPath $dir -File | Where-Object Name -Like 'MikuDesk-*')
    if ((Test-Path -LiteralPath $marker) -and !$pending.Count) { break }
    Start-Sleep -Milliseconds 100
}
if ($pending.Count -or !(Test-Path $marker) -or (Get-Content -LiteralPath $marker -Raw) -ne '2.10.0' -or
    (Get-FileHash -LiteralPath $exe).Hash -ne (Get-FileHash -LiteralPath $next).Hash) {
    throw "Update restart or cleanup failed in $dir"
}
Write-Output 'Cross-process installation, restart and cleanup OK (2.9.0 -> 2.10.0).'
