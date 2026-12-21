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
  <source media="(prefers-color-scheme: light)" srcset="docs/images/1.2-atelier-light-en.png">
  <img src="docs/images/1.2-design-library-en.png" alt="The Atelier library in Cromaleta 1.2 with tactile folder designs">
</picture>

Cromaleta is a free, open-source folder icon editor for Windows. Design icons offline, preview them at actual size and undo changes from **History**. Your icons stay visible after you close the app. No account, telemetry or background service.

## Get Cromaleta

[![Get it from Microsoft Store](https://get.microsoft.com/images/en-us%20dark.svg)](https://apps.microsoft.com/detail/9P7XBX272WJV)

[**Version 1.3.0**](https://github.com/sleepyyhctrr/cromaleta/releases/tag/v1.3.0) · Windows 11 x64 and Windows 10 x64 (1809 or later) · English, Spanish and Simplified Chinese

**The Trust Update** keeps every change reversible. Undo follows folders you rename or move on the same drive, folder dates stay in order, and you can return any folder to the standard Windows icon. You can also restore a backup of your history.

**Atelier** is where you design. Start from Home, adjust a gradient directly on the folder and layer up to eight stickers. Press `F` in the studio to focus or `Space` on a library design for Quick Look. Compare the result in four simulated Explorer views before applying it.

Upgrading? Choose **Explore Atelier** or **Keep my layout**. You can switch back to Classic in Settings. Save presets to retain work across sessions. Back up new designs before downgrading, as older editors can drop extra stickers when saving. [See the changes](CHANGELOG.md).

**Guides & press** · [How to change a folder icon in Windows 11 safely](https://sleepyyhctrr.github.io/cromaleta/guides/change-folder-icon-windows-11/) · [Press room & media kit](https://sleepyyhctrr.github.io/cromaleta/press/) · [简体中文官网](https://sleepyyhctrr.github.io/cromaleta/zh/)

- **[Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV)** · Microsoft signs and updates this edition. Check the version and system requirements on the Store listing before installing. Use **My folders** or `Ctrl+N` to create a styled folder. The classic Explorer context menu is unavailable in this edition.
- **[Installer](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.3.0/Cromaleta-1.3.0-win-x64-Setup.exe)** · Install for your Windows account without administrator rights. Already using the GitHub installer edition? Update from the app. To run Setup again, close Cromaleta and uninstall the previous version first. Local history is retained.
- **[Portable ZIP](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.3.0/Cromaleta-1.3.0-win-x64-Portable.zip)** · Extract to a new folder. To keep settings and history in the adjacent `data` folder, create an empty `portable.flag` next to `Cromaleta.exe` **before the first launch**. Otherwise Cromaleta uses `%LOCALAPPDATA%\Cromaleta`. Switching modes does not migrate existing data.

> [!IMPORTANT]
> **Both GitHub downloads are unsigned.** Before running either, compare its SHA-256 hash from PowerShell’s `Get-FileHash` with [SHA256SUMS.txt](https://github.com/sleepyyhctrr/cromaleta/releases/download/v1.3.0/SHA256SUMS.txt).

<details>
<summary>Updates and Windows compatibility</summary>

Both GitHub packages include .NET and the `cromactl` command-line tool. You can turn off update checks in **Settings**. Downloads require your approval. Cromaleta verifies the hash and tests the new version in a separate folder before activating it. You can switch back to the previous version.

Testing took place on Windows 11. Windows 10 presentation checks ran on that same host. Testing on a Windows 10 machine is still pending. See [test results and limitations](docs/QA.md).

</details>

## Try it on one folder

1. Drag a new, empty local folder into Cromaleta.
2. Pick a design in **Library**. Press `Ctrl+P` to preview it in light and dark Explorer views.
3. Select **Apply changes**, review the destination and any warnings, then confirm.
4. Open **History** and choose **Restore** to bring back the original icon.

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

- Use local folders you own and run Cromaleta without administrator rights. Press `Esc` to stop between folders. Completed changes remain in **History**. Restore the latest change to each folder first.
- Automatic restore checks the original folder’s identity and path. Return a moved folder to its original location. If the icon or `desktop.ini` changed externally, keep both versions and compare them privately.
- Backups contain unencrypted paths. Keep them private and maintain independent backups of your files.
- In Git repositories, Cromaleta may add `desktop.ini` and `cm-*.ico` to `.git/info/exclude`. It preserves existing entries and leaves `.gitignore` untouched. These local rules remain after undo.

</details>

## Make a set of your own

- **Start with a silhouette.** Each of the 70 library designs has a distinct shape. The editor offers **85 shapes**, **13 materials** and **355 searchable symbols**.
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
