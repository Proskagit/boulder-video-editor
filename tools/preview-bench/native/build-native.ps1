# Phase 65 / D085 §1: builds the prototype shim aivedec.dll (variant B, NOT product code) with MSVC against an FFmpeg *shared*
# build (headers in include\, import libraries in lib\), into that build's bin\ (next to the avcodec / avformat DLLs it loads).
#   pwsh tools/preview-bench/native/build-native.ps1 -FfmpegShared C:\path\to\ffmpeg-n9.1-latest-win64-lgpl-shared-9.1
param([Parameter(Mandatory)][string]$FfmpegShared)
$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$src = Join-Path $PSScriptRoot 'aivedec.c'
$out = Join-Path $FfmpegShared 'bin'
$obj = Join-Path ([IO.Path]::GetTempPath()) 'aivedec-obj'
New-Item -ItemType Directory -Force $obj | Out-Null
$libs = 'avformat.lib avcodec.lib avfilter.lib avutil.lib'
cmd /c "call `"$vcvars`" >nul && cl /nologo /O2 /W3 /LD /MD /I`"$FfmpegShared\include`" `"$src`" /Fo`"$obj\\`" /Fe`"$out\aivedec.dll`" /link /LIBPATH:`"$FfmpegShared\lib`" $libs"
if ($LASTEXITCODE -ne 0) { throw "cl failed ($LASTEXITCODE)" }
Write-Host "Built $out\aivedec.dll"
