<p align="center">
  <img src="docs/images/banner-en.png" width="100%" alt="Cromaleta — Your folders, your way.">
</p>

<p align="center">
  <strong>English</strong> · <a href="README.es.md">Español</a> · <a href="docs/GUIDE.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <a href="#get-cromaleta"><strong>Download for Windows</strong></a> ·
  <a href="https://sleepyyhctrr.github.io/cromaleta/">Try the live demo</a> ·
  <a href="#community-packs">Community packs</a> ·
  <a href="#build-and-contribute">Build from source</a>
</p>

<picture>
  <source media="(prefers-color-scheme: light)" srcset="docs/images/1.4-studio-light-en.png">
  <img src="docs/images/1.4-studio-dark-en.png" alt="A folder made of glass in the Cromaleta Studio">
</picture>

Cromaleta is a free, open-source folder icon editor for Windows. Design icons offline, preview them at actual size and undo changes from the **Time machine**. Your icons stay visible after you close the app. No account, telemetry or background service.

## New in 1.4.0 · The Material Update

Cromaleta remains focused strictly on folder icons, with Atelier as the interface; 1.x designs and stickers keep rendering as before unless you choose an illuminated matter.

- **Nine illuminated matters** for folders (`Satin`, `Glass`, `Steel`, `Leather`, `Magma`, `Wax`, `Wood`, `Porcelain`, `Paper`) across all 109 shapes, rendered locally on CPU with live lighting and available in `cromactl` as `<id>+<matter>`.
- **Your own photos**: drop an image in the Studio to fill the front of a folder, rise above it as a cut-out, or become one of its eight stickers. Everything runs on your computer.
- **4,200+ stickers and every emoji**: search in your language, stick up to eight on a folder. They all work offline.
- **24 new folder designs**: a treasure chest, a cat, a camper van, a guitar, a hot air balloon and more.
- **13 offline languages**: Spanish, English, Simplified and Traditional Chinese, German, French, Italian, Brazilian Portuguese, Polish, Turkish, Japanese, Korean and Russian.
- **My folders shelf & before-and-after review**: manage hundreds of folders smoothly with Explorer-style selection, pinned designs, and miniature before → after previews with clear safety notices before writing anything.
- **Dress all**: choose one folder and get a matching design for each folder inside it, in any of six styles. Review it first, change any folder and take it all off at once.
- **Time Machine** for folders: browse every past batch on a timeline without writing anything, return to any point or **Leave it all as before**, always asking for confirmation first and respecting folders changed by other programs.
- **Ideas**: three local, offline ways to start a folder design — a **Phrase** in Spanish, English or Simplified Chinese, a **Family** of evolving folder variations, and **Rings** drawn from the last modification dates of a folder's files on demand.
- **Not yet verified**: physical Windows 10, screen readers, Windows high contrast enabled on a live desktop, multiple monitors with different scaling factors, FAT/exFAT drives, and Microsoft Store installation/uninstallation. See [QA.md](docs/QA.md).

## Get Cromaleta

[![Get it from Microsoft Store](https://get.microsoft.com/images/en-us%20dark.svg)](https://apps.microsoft.com/detail/9P7XBX272WJV)

[**Version 1.5.0**](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.5.0) · Windows 11 x64 and Windows 10 x64 (1809 or later) · 13 languages

**The Trust Update** keeps every change reversible. Undo follows folders you rename or move on the same drive, folder dates stay in order, and you can return any folder to the standard Windows icon. You can also restore a backup of your history.

**Atelier** is where you design. Start from Home, adjust a gradient directly on the folder and layer up to eight stickers. Press `F` in the studio to focus or `Space` on a library design for Quick Look. Compare the result in four simulated Explorer views before applying it.

Save presets to retain work across sessions. Back up new designs before downgrading, as older editors can drop extra stickers when saving. [See the changes](CHANGELOG.md).

**Guides & press** · [How to change a folder icon in Windows 11 safely](https://sleepyyhctrr.github.io/cromaleta/guides/change-folder-icon-windows-11/) · [Press room & media kit](https://sleepyyhctrr.github.io/cromaleta/press/) · [简体中文官网](https://sleepyyhctrr.github.io/cromaleta/zh/)

- **[Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV)** · Microsoft signs and updates this edition. Check the version and system requirements on the Store listing before installing. Use **My folders** or `Ctrl+N` to create a styled folder. The classic Explorer context menu is unavailable in this edition.
- **[Installer](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-win-x64-Setup.exe)** · Install for your Windows account without administrator rights. Already using the GitHub installer edition? Update from the app. If you have 1.4.0, run this installer: close Cromaleta first and it replaces the earlier version by itself. Your library and history are kept.
- **[Portable ZIP](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-win-x64-Portable.zip)** · Extract to a new folder. To keep settings and history in the adjacent `data` folder, create an empty `portable.flag` next to `Cromaleta.exe` **before the first launch**. Otherwise Cromaleta uses `%LOCALAPPDATA%\Cromaleta`. Switching modes does not migrate existing data.
- **Linux x64 (beta)** · [AppImage](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.AppImage), [.deb](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.deb), [.rpm](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.rpm) or [.tar.gz](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/Cromaleta-1.5.0-linux-x64.tar.gz) · The same studio and Time Machine for the folders of GNOME, KDE, Cinnamon, MATE and Xfce. Try it first on a folder that you do not mind. [What works on each desktop](docs/BEYOND_WINDOWS.md).

> [!IMPORTANT]
> **The GitHub downloads are unsigned.** Before running either, compare its SHA-256 hash from PowerShell’s `Get-FileHash` with [SHA256SUMS.txt](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.5.0/SHA256SUMS.txt).

<details>
<summary>Updates and Windows compatibility</summary>

Both GitHub packages include .NET and the `cromactl` command-line tool. You can turn off update checks in **Settings**. Downloads require your approval. Cromaleta verifies the hash and tests the new version in a separate folder before activating it. You can switch back to the previous version.

Testing took place on Windows 11. Windows 10 presentation checks ran on that same host. Testing on a Windows 10 machine is still pending. See [test results and limitations](docs/QA.md).

</details>

## Try it on one folder

1. Drag a new, empty local folder into Cromaleta.
2. Pick a design in **Library**. Press `Ctrl+P` to preview it in light and dark Explorer views.
3. Select **Apply changes**, review the destination and any warnings, then confirm.
4. Open **Time machine**, choose the moment before the change and press **Go back here** to bring back the original icon.

<p align="center">
  <img src="docs/images/shell-before.png" alt="Original yellow folder">
  &nbsp; → &nbsp;
  <img src="docs/images/shell-applied.png" alt="Custom violet folder with a sparkle">
  &nbsp; → &nbsp;
  <img src="docs/images/shell-restored.png" alt="Restored yellow folder">
  <br>
  <em>One folder in Explorer, from the original icon to a custom design and back.</em>
</p>

Cromaleta backs up the folder’s metadata, saves a hidden ICO file and updates `desktop.ini`. **Keep the local history to undo changes.** If the folder moves or another app edits its icon files, follow the [recovery guide](SECURITY.md#recovery).

<details>
<summary>Batch cancellation, backups and Git repositories</summary>

- Use local folders you own and run Cromaleta without administrator rights. Press `Esc` to stop between folders. Completed changes remain in the **Time machine**. Restore the latest change to each folder first.
- Automatic restore follows a folder renamed or moved on the same drive using its file identity. If the folder was deleted, its drive is disconnected, or another app changed the icon or `desktop.ini`, undo stops without touching another folder so you can compare both versions privately.
- Backups contain unencrypted paths. Keep them private and maintain independent backups of your files.
- In Git repositories, Cromaleta may add `desktop.ini` and `cm-*.ico` to `.git/info/exclude`. It preserves existing entries and leaves `.gitignore` untouched. These local rules remain after undo.

</details>

## Make a set of your own

- **Start with a silhouette.** Each of the 94 library designs has a distinct shape. The editor offers **109 shapes**, **13 textures**, **9 lit materials** and **more than 4,200 searchable symbols**.
- **Match a collection.** Pull colors from a photo, spread a palette across folders or use album artwork as the front cover. Import PNG, JPEG, ICO or static SVG and export PNG or multi-size ICO.
- **Style a project tree.** Preview rules based on names, file types or project markers such as `package.json` and `Cargo.toml`. Review the batch before applying it.
- **Skip the full editor.** Open Quick Paint with `Ctrl+Q`, create a styled folder with `Ctrl+N` or use the [command line](docs/GUIDE.md#cli).

<details>
<summary>Watch the walkthrough and explore the studio</summary>

![Animated walkthrough of Cromaleta](docs/images/demo.gif)

[Editor](docs/images/editor.png) · [Layers](docs/images/layers.png) · [Color wheel](docs/images/wheel.png) · [Shapes](docs/images/models.png) · [Quick Paint](docs/images/quick.png) · [New folder](docs/images/new-folder.png)

[Compact mode](docs/images/floating.png) · [Super Dock](docs/images/superdock.png) · [Nirela Sand theme](docs/images/arena.png) · [Updates](docs/images/updates.png) · [History](docs/images/history-moved-en.png)

</details>

## Community packs

<p align="center">
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/estudio-esencial/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/estudio-esencial/preview/02.png" alt="Studio Essentials — camera"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dia-a-dia/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dia-a-dia/preview/07.png" alt="Everyday Life — sketchpad"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/hogar-y-bienestar/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/hogar-y-bienestar/preview/01.png" alt="Home and Wellbeing — plant"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dev-stack/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/dev-stack/preview/05.png" alt="Dev Stack — blueprint"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/pixel-vinilo/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/pixel-vinilo/preview/01.png" alt="Pixel and Vinyl — game cartridge"></a>
  <a href="https://sleepyyhctrr.github.io/cromaleta/packs/packs/fiestas/"><img width="14%" src="https://sleepyyhctrr.github.io/cromaleta/packs/packs/fiestas/preview/03.png" alt="Celebrations — birthday cake"></a>
</p>

**Use a pack.** Select an icon above or [browse the public gallery](https://sleepyyhctrr.github.io/cromaleta/packs/). Download a trusted `.cromapack`, then choose **Presets → Import pack** and review the designs.

**[Share a pack](https://sleepyyhctrr.github.io/cromaleta/packs/#share).** Save your designs with `Ctrl+S` and export them from **Presets**. The gallery checks the file in your browser and prepares a GitHub issue. Attach your pack and submit the issue for maintainer review. Only include artwork you have permission to publish.

Open the gallery from **Library** or **Presets** with **Community packs**.

## Build and contribute

<details>
<summary>Build, test and run on Windows 11 x64</summary>

Use PowerShell 7 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) selected by [global.json](global.json). Run these commands from the repository root. The first restore needs NuGet access or a populated cache.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
dotnet run --project tools/Studio.QA -c Release
dotnet run --project src/Studio.App -c Release
```

[Architecture](docs/ARCHITECTURE.md) · [Performance](docs/PERFORMANCE.md) · [Packaging](docs/RELEASE.md) · [Research](docs/RESEARCH.md)

</details>

[Contributing](CONTRIBUTING.md) · [Report a bug](https://github.com/sleepyyhctrr/cromaleta/issues) · [Roadmap](docs/ROADMAP.md) · [Changelog](CHANGELOG.md) · [All releases](https://github.com/sleepyyhctrr/cromaleta/releases)

Thanks to [@yaoiyiXu](https://github.com/yaoiyiXu) for the [Simplified Chinese interface and multilingual search in PR #5](https://github.com/sleepyyhctrr/cromaleta/pull/5) and the [Explorer preview fix report](https://github.com/sleepyyhctrr/cromaleta/issues/6).

Cromaleta is released under the [MIT license](LICENSE). The symbol library includes [Tabler Icons](https://github.com/tabler/tabler-icons) by Paweł Kuna. See [third-party notices](THIRD_PARTY.md).

[![Support Cromaleta on Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20Cromaleta-FF5E5B?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/sleepyyhctrr)
