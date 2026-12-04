# Cross-build the Linux x64 core on Windows using Zig's Clang and Linux sysroot.
param([string]$Zig = 'zig', [ValidateSet('Debug','Release')][string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$compiler = (Get-Command $Zig).Source
$kind = $Configuration.ToLowerInvariant()
$obj = Join-Path $PSScriptRoot "Unix/obj/$kind/zig-x64"
$out = Join-Path $PSScriptRoot "Unix/build/$kind/x64"
New-Item -ItemType Directory -Force $obj, $out | Out-Null
$common = @('-target', 'x86_64-linux-gnu.2.28', '-fPIC', '-DRECLASSNET64=1', "-I$PSScriptRoot/Dependencies/distorm/include")
$common += if ($Configuration -eq 'Release') { '-O2' } else { '-g' }
$cSources = (Get-ChildItem "$PSScriptRoot/Dependencies/distorm/src/*.c").FullName
$cppSources = (Get-ChildItem "$PSScriptRoot/Unix/*.cpp").FullName
Push-Location -LiteralPath $obj
try {
    $objects = foreach ($source in $cSources) {
        $object = [IO.Path]::GetFileNameWithoutExtension($source) + '.o'
        & $compiler cc @common -c $source -o $object
        if ($LASTEXITCODE) { throw "Could not compile $source." }
        $object
    }
    & $compiler c++ @common -std=c++17 -shared '-Wl,--no-undefined' -o "$out/NativeCore.so" @cppSources "$PSScriptRoot/Shared/DistormHelper.cpp" @objects
    if ($LASTEXITCODE) { throw 'Linux native core compilation failed.' }
}
finally { Pop-Location }
