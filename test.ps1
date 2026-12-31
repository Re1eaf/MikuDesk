param([switch]$Full)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    & .\build.ps1
    $net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (!(Test-Path -LiteralPath $net)) { $net = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $options = @('/nologo','/platform:anycpu','/optimize+','/codepage:65001','/warn:4',
      '/resource:bin\art.bin,art.bin','/resource:Miku.ico,Miku.ico','/target:exe','/out:bin\Checks.exe','/main:MikuDesk.Studio')
    foreach ($assembly in 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Runtime.Serialization.dll','System.Xml.dll',
        'System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') {
        $options += '/reference:' + (Join-Path $net $assembly)
    }
    $files = @(Get-ChildItem -Path '.\*.cs','.\tests\*.cs' -File | Select-Object -ExpandProperty FullName)
    & (Join-Path $net 'csc.exe') @options @files
    if ($LASTEXITCODE -ne 0) { throw "Compiler exit code $LASTEXITCODE" }
    if ($Full) { & .\bin\Checks.exe full } else { & .\bin\Checks.exe }
    if ($LASTEXITCODE -ne 0) { throw "Checks failed. See bin\checks." }
    & .\tests\upgrade\test.ps1 -Framework $net
} finally { Pop-Location }
