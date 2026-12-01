"""Writes OUT/decoder/THIRD-PARTY-NOTICES.txt for the decoder inside the app (DECISIONS.md D085 §3): the LGPL decode-only FFmpeg
DLLs and aivedecode.dll that build.sh puts in OUT/decoder, the components they contain and the licence texts of OUT/licenses
(reproduced). Run by build.sh after make-notices.py. Deterministic: no dates, only the inputs."""
import argparse
import hashlib
import pathlib
import re

STATUS = 'DRAFT — prepared for review; NOT YET LEGALLY REVIEWED. Not a statement that every obligation is met.'
RULE = '=' * 100
IJG_STATEMENT = 'this software is based in part on the work of the Independent JPEG Group'
# The components of sources.lock linked into the DLLs (x264, x265, SVT-AV1 and nv-codec-headers are not).
COMPONENTS = ('ffmpeg', 'zimg', 'graphengine', 'zlib', 'dav1d')


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def text(path):
    return path.read_text(encoding='utf-8').replace('\r\n', '\n').rstrip()


def section(title, body):
    return f'\n{RULE}\n{title}\n{RULE}\n\n{body}\n'


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--recipe', required=True)
    p.add_argument('--out', required=True)
    p.add_argument('--ffmpeg-src', required=True, help='the configured LGPL FFmpeg source tree (config.h)')
    a = p.parse_args()
    recipe, out = pathlib.Path(a.recipe), pathlib.Path(a.out)
    lic, dec = out / 'licenses', out / 'decoder'

    lock = {}
    for line in (recipe / 'sources.lock').read_text().splitlines():
        if line.strip() and not line.startswith('#'):
            name, kind, version, location, pin, licence, files = line.split('\t')
            lock[name] = (version, pin, licence)
    year = re.search(r'^#define CONFIG_THIS_YEAR (\d{4})$', (pathlib.Path(a.ffmpeg_src) / 'config.h').read_text(), re.M)
    if not year:
        raise SystemExit('CONFIG_THIS_YEAR not found in config.h')

    dlls = sorted(dec.glob('*.dll'), key=lambda f: f.name)
    if not any(f.name == 'aivedecode.dll' for f in dlls):
        raise SystemExit('aivedecode.dll not found in decoder/')
    binaries = '\n'.join(f'  {f.name:<18} {f.stat().st_size:>10} bytes  SHA-256 {sha256(f)}' for f in dlls)
    rows = '\n'.join(f'  {name:<12} {lock[name][0]:<16} {lock[name][1]:<64}  {lock[name][2]}' for name in COMPONENTS)
    ijg = sorted((lic / 'ffmpeg' / 'ijg').glob('*.header.txt'))

    head = f"""\
THIRD-PARTY NOTICES — Boulder Video Editor's decoder: FFmpeg 9.0.2 libraries (LGPL, decoding only) and aivedecode, win64
=========================================================================================================================

*** {STATUS} ***

This file accompanies the DLLs in this folder (DECISIONS.md D085 §3), built for Windows x64 by the recipe tools/ffmpeg-minimal
of https://github.com/Proskagit/boulder-video-editor from the same sources as ffmpeg.exe and ffprobe.exe (../THIRD-PARTY-NOTICES.txt).

{binaries}

LICENCE OF THE FFMPEG LIBRARIES
-------------------------------
avcodec, avformat, avfilter, avutil and swscale were configured without --enable-gpl, --enable-version3 and --enable-nonfree:
they are distributed under the GNU Lesser General Public License, version 2.1 or (at your option) any later version (text below,
licenses/ffmpeg/COPYING.LGPLv2.1). They contain no encoder and no GPL component. Boulder Video Editor uses them through
aivedecode.dll, which links them dynamically: each library is a separate file that can be replaced by a compatible build of
the same FFmpeg version. The complete corresponding source code is published as aive-ffmpeg-minimal-9.0.2-sources.tar next to
these binaries in their release, with the recipe that builds them.

aivedecode.dll is Boulder Video Editor's own code (tools/ffmpeg-minimal/aivedecode/aivedecode.c, under the application's licence).

COPYRIGHT NOTICES
-----------------
  FFmpeg libraries: Copyright (c) 2000-{year.group(1)} the FFmpeg developers
  dav1d: Copyright © 2018-2025, VideoLAN and dav1d authors (licenses/dav1d/COPYING)
  zlib: (C) 1995-2026 Jean-loup Gailly and Mark Adler (licenses/zlib/LICENSE)
  zimg, graphengine: no copyright notice in their sources (WTFPL)
  mingw-w64 runtime: the notices in licenses/mingw-w64-runtime/COPYING.MinGW-w64-runtime.txt

INDEPENDENT JPEG GROUP
----------------------
FFmpeg's libavcodec may contain the Independent JPEG Group's IDCT (libavcodec/jrevdct.c). As its licence requires:

  {IJG_STATEMENT}.

AV1 PATENT LICENSE
------------------
avcodec contains dav1d, an implementation of the AV1 specification; the Alliance for Open Media Patent License 1.0 is reproduced
below, as its section 1.2.1 asks for implementations distributed in binary form.

COMPONENTS INCLUDED IN THE LIBRARIES (name, version, pinned SHA-256 or commit, licence)
---------------------------------------------------------------------------------------
{rows}

TOOLCHAIN RUNTIME LINKED STATICALLY
-----------------------------------
  mingw-w64 runtime 12.0.0 and the GCC 14.2.0 runtime libraries libgcc and libstdc++ (GPL version 3 or later with the GCC
  Runtime Library Exception 3.1; licenses/gcc-runtime/), as in ffmpeg.exe. Windows (win32) threads.

PATENTS
-------
The codecs these libraries decode (among them H.264, HEVC, MPEG-4 Part 2, AV1, VP8, VP9) may be covered by patents in some
countries. This file grants no patent licence and makes no statement about patents.
"""
    parts = [
        head,
        section('GNU LESSER GENERAL PUBLIC LICENSE, Version 2.1 — the licence of the FFmpeg libraries (licenses/ffmpeg/COPYING.LGPLv2.1)',
                text(lic / 'ffmpeg' / 'COPYING.LGPLv2.1')),
        section('FFmpeg 9.0.2 — licence summary (licenses/ffmpeg/LICENSE.md)', text(lic / 'ffmpeg' / 'LICENSE.md')),
        section('zimg and graphengine — WTFPL version 2 (licenses/zimg/COPYING)', text(lic / 'zimg' / 'COPYING')),
        section('zlib 1.3.2 — Zlib licence (licenses/zlib/LICENSE)', text(lic / 'zlib' / 'LICENSE')),
        section('dav1d 1.5.4 — BSD-2-Clause (licenses/dav1d/COPYING)', text(lic / 'dav1d' / 'COPYING')),
        section('Alliance for Open Media Patent License 1.0 — AV1 (licenses/dav1d/AOM-PATENT-LICENSE-1.0.txt)',
                text(lic / 'dav1d' / 'AOM-PATENT-LICENSE-1.0.txt')),
        *[section(f'Independent JPEG Group — licence terms in FFmpeg libavcodec/{h.name.removesuffix(".header.txt")}', text(h)) for h in ijg],
        section('mingw-w64 runtime 12.0.0 — notices (licenses/mingw-w64-runtime/COPYING.MinGW-w64-runtime.txt)',
                text(lic / 'mingw-w64-runtime' / 'COPYING.MinGW-w64-runtime.txt')),
        section('GCC Runtime Library Exception 3.1 — libgcc, libstdc++ (licenses/gcc-runtime/COPYING.RUNTIME)',
                text(lic / 'gcc-runtime' / 'COPYING.RUNTIME')),
    ]
    (dec / 'THIRD-PARTY-NOTICES.txt').write_bytes(''.join(parts).replace('\n', '\r\n').encode('utf-8'))


if __name__ == '__main__':
    main()
