# Third-party notices

Cromaleta's folder compositions, application mark and built-in symbol paths (except Tabler) are original contributions under the MIT license. No icons, screenshots or other resources from Folder Feather ship with this project. The conceptual SVG mockups include contributions from Antigravity. Segoe UI, Segoe UI Variable, Segoe Fluent Icons and Segoe MDL2 Assets are referenced by family name on Windows. Fonts are not redistributed.

* [Microsoft .NET and Windows Desktop](https://github.com/dotnet/core/blob/main/license-information.md) provide the runtime for the self-contained Windows distribution. MIT runtime licenses and notices are included under licenses in that distribution.
* [NSIS](https://nsis.sourceforge.io/License) compiles the installer. Its installer engine uses the zlib/libpng license, and its LZMA compressor the Common Public License 1.0 with an exception for installers. The compiler stays outside the application. The distribution includes its notices.
* [xUnit.net](https://github.com/xunit/xunit) is used for testing under Apache-2.0. Test binaries are excluded from release archives.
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
