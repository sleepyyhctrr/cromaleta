# Third-party notices

Cromaleta's folder compositions, application mark and built-in symbol paths (except Tabler) are original contributions under the MIT license. No icons, screenshots or other resources from Folder Feather ship with this project. The conceptual SVG mockups include contributions from Antigravity. Segoe UI, Segoe UI Variable, Segoe Fluent Icons and Segoe MDL2 Assets are referenced by family name on Windows and their font files are not redistributed. Selawik and Cromaleta Icons ship with non-Windows builds under the licenses below.

* [Microsoft .NET and Windows Desktop](https://github.com/dotnet/core/blob/main/license-information.md) provide the runtime for the self-contained Windows distribution. MIT runtime licenses and notices are included under licenses in that distribution.
* [NSIS](https://nsis.sourceforge.io/License) compiles the installer. Its installer engine uses the zlib/libpng license, and its LZMA compressor the Common Public License 1.0 with an exception for installers. The compiler stays outside the application. The distribution includes its notices.
* [xUnit.net](https://github.com/xunit/xunit) is used for testing under Apache-2.0. Test binaries are excluded from release archives.
* [Avalonia](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md) draws the interface on Linux and macOS under the MIT license, with [MicroCom](https://github.com/kekekeks/MicroCom) and [Tmds.DBus](https://github.com/tmds/Tmds.DBus), also MIT. It is not part of the Windows builds.
* [SkiaSharp and HarfBuzzSharp](https://github.com/mono/SkiaSharp/blob/main/LICENSE.md) draw the icons and shape text on Linux and macOS. The bindings are MIT, [Skia](https://skia.org) is BSD-3-Clause and [HarfBuzz](https://github.com/harfbuzz/harfbuzz/blob/main/COPYING) uses the Old MIT license.
* Cromaleta Sans is [Selawik](https://github.com/microsoft/Selawik) with other line metrics, renamed as its SIL Open Font License 1.1 requires.
* [FFmpeg](https://ffmpeg.org/legal.html) encodes the documentation demo locally. No FFmpeg binary or library is bundled.

## U²-Net

`src/Studio.Art/Subject.net` finds the subject of a photo. It holds the weights of u2netp, from [U-2-Net](https://github.com/xuebinqin/U-2-Net) by Xuebin Qin, Zichen Zhang, Chenyang Huang, Masood Dehghan, Osmar R. Zaiane and Martin Jagersand, under Apache-2.0. They were changed to half precision and to a format of our own by `tools/subject/convert.py`. The code that runs them is ours. The license is in [licenses/U-2-Net.txt](licenses/U-2-Net.txt).

## Tabler Icons

Selected outline and filled path data in `src/Studio.Art/Tabler.txt` comes from [Tabler Icons v3.58.0](https://github.com/tabler/tabler-icons/tree/v3.58.0) by Paweł Kuna. Extracted from the verified `@tabler/icons` archive, stripped of SVG wrappers and translated into Spanish.

MIT License

Copyright (c) 2020-2026 Paweł Kuna

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

## Selawik

Selawik v1.01 text fonts in `beyond/Assets/Fonts/` (`Selawik-Regular.ttf`, `Selawik-SemiBold.ttf` and `Selawik-Bold.ttf`) come unmodified from [Microsoft Selawik 1.01](https://github.com/microsoft/Selawik/releases/tag/1.01), release archive `Selawik_Release.zip`. The license below is included in `beyond/Assets/Fonts/Selawik-LICENSE.txt`.

SIL Open Font License, Version 1.1

Copyright 2015, Microsoft Corporation (www.microsoft.com), with Reserved Font Name Selawik.  All Rights Reserved.  Selawik is a trademark of Microsoft Corporation in the United States and/or other countries.

This Font Software is licensed under the SIL Open Font License, Version 1.1.
This license is copied below, and is also available with a FAQ at:
http://scripts.sil.org/OFL

-----------------------------------------------------------
SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007
-----------------------------------------------------------
PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide
development of collaborative font projects, to support the font creation
efforts of academic and linguistic communities, and to provide a free and
open framework in which fonts may be shared and improved in partnership
with others.

The OFL allows the licensed fonts to be used, studied, modified and
redistributed freely as long as they are not sold by themselves. The
fonts, including any derivative works, can be bundled, embedded,
redistributed and/or sold with any software provided that any reserved
names are not used by derivative works. The fonts and derivatives,
however, cannot be released under any other type of license. The
requirement for fonts to remain under this license does not apply
to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright
Holder(s) under this license and clearly marked as such. This may
include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the
copyright statement(s).

"Original Version" refers to the collection of Font Software components as
distributed by the Copyright Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting,
or substituting -- in part or in whole -- any of the components of the
Original Version, by changing formats or by porting the Font Software to a
new environment.

"Author" refers to any designer, engineer, programmer, technical
writer or other person who contributed to the Font Software.

PERMISSION & CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining
a copy of the Font Software, to use, study, copy, merge, embed, modify,
redistribute, and sell modified and unmodified copies of the Font
Software, subject to the following conditions:

1) Neither the Font Software nor any of its individual components,
in Original or Modified Versions, may be sold by itself.

2) Original or Modified Versions of the Font Software may be bundled,
redistributed and/or sold with any software, provided that each copy
contains the above copyright notice and this license. These can be
included either as stand-alone text files, human-readable headers or
in the appropriate machine-readable metadata fields within text or
binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font
Name(s) unless explicit written permission is granted by the corresponding
Copyright Holder. This restriction only applies to the primary font name as
presented to the users.

4) The name(s) of the Copyright Holder(s) or the Author(s) of the Font
Software shall not be used to promote, endorse or advertise any
Modified Version, except to acknowledge the contribution(s) of the
Copyright Holder(s) and the Author(s) or with their explicit written
permission.

5) The Font Software, modified or unmodified, in part or in whole,
must be distributed entirely under this license, and must not be
distributed under any other license. The requirement for fonts to
remain under this license does not apply to any document created
using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are
not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE
COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.

## Fluent System Icons

Selected outlines in `beyond/Assets/Fonts/CromaletaIcons.ttf` are derived from [Microsoft Fluent System Icons](https://github.com/microsoft/fluentui-system-icons) at commit `acc9fdaa5aa29883ff9acf9b5c944c18d2eb7331` (files `FluentSystemIcons-Regular.ttf` and `FluentSystemIcons-Filled.ttf`), mapped to Cromaleta's private-use code points and rescaled and repositioned to match Segoe Fluent Icons metrics. The four window-button glyphs (U+E921, U+E922, U+E923 and U+E8BB) are original simple line drawings added for Cromaleta. The script `beyond/Assets/Fonts/build_icons.py` rebuilds the font; `beyond/Assets/Fonts/Fluent-LICENSE.txt` and `Fluent-NOTICE.txt` accompany it.

MIT License

Copyright (c) 2020 Microsoft Corporation

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
