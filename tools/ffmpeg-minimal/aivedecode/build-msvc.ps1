# D085 §3 — for development only: builds aivedecode.dll with MSVC against a local FFmpeg *shared* build (headers in include\,
# import libraries in lib\) into that build's bin\, beside the DLLs it loads. The release's aivedecode.dll is built by build.sh
# (mingw, the same sources as ffmpeg.exe) in the "Minimal FFmpeg" workflow.
#   pwsh tools/ffmpeg-minimal/aivedecode/build-msvc.ps1 -FfmpegShared C:\path\to\ffmpeg-...-lgpl-shared
param([Parameter(Mandatory)][string]$FfmpegShared)
$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$src = Join-Path $PSScriptRoot 'aivedecode.c'
$out = Join-Path $FfmpegShared 'bin'
$obj = Join-Path ([IO.Path]::GetTempPath()) 'aivedecode-obj'
New-Item -ItemType Directory -Force $obj | Out-Null
$libs = 'avformat.lib avcodec.lib avfilter.lib avutil.lib'
cmd /c "call `"$vcvars`" >nul 2>nul && cl /nologo /O2 /W3 /LD /MD /I`"$FfmpegShared\include`" `"$src`" /Fo`"$obj\\`" /Fe`"$out\aivedecode.dll`" /link /LIBPATH:`"$FfmpegShared\lib`" $libs"
if ($LASTEXITCODE -ne 0) { throw "cl failed ($LASTEXITCODE)" }
Write-Host "Built $out\aivedecode.dll"
