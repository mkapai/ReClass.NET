param(
    [Parameter(Mandatory)][ValidateSet('Debug', 'Release')][string]$Configuration
)

$ErrorActionPreference = 'Stop'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'Install the Visual Studio C++ desktop tools and Windows SDK to build NativeCore.' }
$root = Split-Path $PSScriptRoot
& $msbuild "$PSScriptRoot/Windows/NativeCore.vcxproj" /nologo /v:minimal "/p:SolutionDir=$root/" "/p:Configuration=$Configuration" /p:Platform=x64 /p:PlatformTarget=x64
exit $LASTEXITCODE
