# Build locally using the Windows .NET Framework compiler. No network or package restore.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path -LiteralPath $net)) { $net = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $output = Join-Path $PSScriptRoot 'bin'
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $parts = @(Import-Csv -LiteralPath .\art\parts.tsv -Encoding UTF8 -Delimiter ([char]9))
    $assetDir = Join-Path $PSScriptRoot 'art'
    $stream = [IO.MemoryStream]::new()
    $writer = [IO.BinaryWriter]::new($stream)
    $seen = @{}
    try {
        $writer.Write([int]$parts.Length)
        foreach ($p in $parts) {
            if ($p.file -notmatch '^\d+/\d+\.png$' -or $seen.ContainsKey($p.key)) { throw "Invalid layer $($p.key)" }
            $seen[$p.key] = $true
            $png = [IO.File]::ReadAllBytes((Join-Path $assetDir $p.file))
            if ($png.Length -lt 32 -or $png[0] -ne 137 -or $png[1] -ne 80) { throw "Invalid PNG $($p.file)" }
            $width = [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($png,16))
            $height = [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($png,20))
            if ($width -ne [int]$p.width -or $height -ne [int]$p.height) { throw "Check size in art/parts.tsv for $($p.file)" }
            foreach ($v in $p.key,$p.x,$p.y,$width,$height,$png.Length) { $writer.Write([int]$v) }
            $writer.Write($png)
        }
        $writer.Flush()
        [IO.File]::WriteAllBytes((Join-Path $output 'art.bin'),$stream.ToArray())
    } finally {
        $writer.Dispose()
        $stream.Dispose()
    }

    $options = @('/nologo','/platform:anycpu','/optimize+','/codepage:65001','/warn:4',
        '/win32manifest:app.manifest','/win32icon:Miku.ico','/resource:bin\art.bin,art.bin',
        '/resource:Miku.ico,Miku.ico','/target:winexe','/out:bin\MikuDesk.exe','/main:MikuDesk.Program')
    foreach ($assembly in 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Runtime.Serialization.dll','System.Xml.dll',
        'System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') {
        $options += '/reference:' + (Join-Path $net $assembly)
    }
    $files = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' -File | Select-Object -ExpandProperty FullName)
    & (Join-Path $net 'csc.exe') @options @files
    if ($LASTEXITCODE -ne 0) { throw "Compiler exit code $LASTEXITCODE" }
    Write-Output "Built $output\MikuDesk.exe"
} finally {
    Pop-Location
}
