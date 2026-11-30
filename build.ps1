$ErrorActionPreference = 'Stop'

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}

$compiler = Join-Path $framework 'csc.exe'
$references = @(
    'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Xaml.dll',
    'WPF\WindowsBase.dll', 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll',
    'WPF\UIAutomationTypes.dll'
) | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$output = Join-Path $PSScriptRoot 'LoliPet.exe'
$portraits = Join-Path $PSScriptRoot 'assets\portraits.png'
$appIcon = Join-Path $PSScriptRoot 'assets\loli-pet.ico'
$branding = @(
    "/resource:$portraits,LoliPet.Portraits"
    "/resource:$appIcon,LoliPet.Icon"
    "/win32icon:$appIcon"
)
$sources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' |
    ForEach-Object { $_.FullName }

& $compiler /nologo /target:winexe /optimize+ /codepage:65001 ("/out:" + $output) @branding @references @sources
if ($LASTEXITCODE -ne 0) { throw 'LoliPet build failed.' }
Write-Output $output
