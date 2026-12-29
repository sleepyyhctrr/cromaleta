# Changelog

## 1.5.1 · 2026-12-29

- **Windows:** after restoring the Windows icon, the preview of what is inside the folder comes back at once. It could take many seconds ([#25](https://github.com/sleepyyhctrr/cromaleta/issues/25)).
- **Linux:** Dolphin shows a new folder icon, and its undo, in a window that is already open. Before, it had to be reloaded.
- **Linux:** the folder picker starts in your home folder instead of an empty list.

## 1.5.0 · 2026-12-29

- **Cromaleta for Linux (beta).** The same studio, My folders, photo tools, Ideas, Dress all and Time Machine for GNOME, KDE, Cinnamon, MATE and Xfce, on x64. As AppImage, `.deb`, `.rpm` and `.tar.gz`.
- **Undo checks the previous icon** before using it again. If another program left a different file with that name, the file is kept and you are told.
- **Time Machine** can return to icons made by versions 1.0 to 1.2.
- Undo tells you about a read-only `desktop.ini` before changing anything.
- Long network paths open correctly, and the history remembers the code page of each folder.
- Styling and undoing many folders is faster: the history no longer reads again from the disk what it has just written.
- Clearer messages when a folder icon cannot be saved, in all 13 languages.

## 1.4.2 · 2026-12-25

- **Chinese and Korean** now use their own Windows font. Simplified Chinese was drawn with Japanese character shapes ([#20](https://github.com/sleepyyhctrr/cromaleta/issues/20)).
- `Delete` removes the selected sticker in the studio.
- Right-click a sticker on the canvas to **duplicate** or remove it, or press `Ctrl D`. It works with symbols, emojis and photos stuck as stickers.
- An emoji added from **Layers** can now be moved, turned and resized: the studio goes to the Sticker tool with it selected. Before, its handles did not appear.
- The **Obsidian** and **Orbit** layouts can also hold and edit several stickers.
- The Microsoft Store package now includes the icons without a background plate that Windows uses in the taskbar.
- **New folder with Cromaleta** now works on the root of a drive.
- **Ideas** says that a folder without permission could not be read, instead of taking it for an empty one, and goes on counting the rest.
- **Time machine** shows the name of the style in your language for the folders dressed from now on, instead of “objetos”.

## 1.4.1 · 2026-12-24

- Fixed the window going black, freezing or closing when opening **Settings**, **My folders** or any page with a slider or a scroll bar ([#18](https://github.com/sleepyyhctrr/cromaleta/issues/18)). The 1.4.0 packages lacked a Windows interface file that those controls need. Nothing in your library, history or folders was affected.
- In 1.4.0 the update button is inside Settings, so it may not be reachable: run the 1.4.1 installer, or extract the portable ZIP in a new folder (copy your `data` folder and `portable.flag` if you use them). Your library, history and folder icons are kept.
- The installer now replaces an earlier installation by itself. Before, you had to uninstall it first. If you had the right-click menu on, turn it on again in **Settings**.
- The package checks now open every page and studio tool of the packaged app, not only its first window.

## 1.4.0 · The Material Update · 2026-12-24

### New designs

- Added 24 tactile folder designs, from a treasure chest to a camper van. The library now has 94 designs and the editor 109 shapes.

### Reliability and updates

- Updates from GitHub now need a signature made with a key kept outside GitHub. A download without it is rejected.
- Undo touches only the folder you choose, even when two folders shared a path, and **Leave it all as before** no longer skips changes that were interrupted.
- The destination folder can no longer be swapped for another one halfway through a change, and a full disk no longer blocks the recovery.
- Closing a window with `Esc` while folders are being written no longer leaves a folder half done.
- A rule with an expression that takes too long no longer stops the other rules.
- Photos keep the colors of their embedded profile, and transparent holes no longer turn black when the background is removed.
- Lit materials draw faster with the same pixels.

### Library size

- The library now holds up to 128 MiB (it was 32 MiB), enough for 256 presets with pictures of typical weight, and says so when it is too large. Going back to 1.3.0 with a library over 32 MiB opens it read-only there; nothing is lost.

### Materials and folder rendering

- Added `Studio.Lumen` and `Relief.cs`: nine illuminated CPU-rendered matters (`Satin`, `Glass`, `Steel`, `Leather`, `Magma`, `Wax`, `Wood`, `Porcelain`, `Paper`) across all 109 shapes, with live directional lighting (`LiveLight`) in the studio and matching deterministic export.
- Preserved 1.x rendering: designs without an illuminated matter render identically to 1.3.0, and stickers, symbols and text continue to be painted with the 1.3 renderer on top of illuminated folders.
- Added matter syntax (`<id>+<matter>`, e.g. `camera+leather`) to `cromactl apply` and `cromactl export`.

### Your own photos

- Added **Photo** to the Studio. Drop, paste or choose an image, then let it **fill** the front of the folder, **rise above** it, or become a **sticker**. A plain background comes off on its own; any other photo stays whole, with the border of a print.
- Backgrounds come off by themselves: pets, cars, flowers or objects. A small model does it on your computer, with no connection. Landscapes stay whole.
- Photo stickers are die-cut like the others and count towards the same limit of eight.
- Opens HEIC photos from phones when Windows has its HEIF extension.
- The Studio always shows the folder at the real size it will have in Explorer.

### More to stick, more to color

- More than 4,200 symbols, up from 355, and every emoji in color. All of them are die-cut stickers, and all work offline. Search in any language or paste an emoji.
- Added conic gradients and a swatch with your current Windows color.
- Select several presets with `Ctrl`, `Shift` or `Ctrl+A`. Export them as a pack, PNG or ICO.

### My folders and languages

- Redesigned **My folders** as a virtualized Explorer-style folder shelf with neutral selection, click / `Ctrl` / `Shift` / `Ctrl+A` / `Del` / arrow / `Space` / marquee selection, type-ahead, pinned per-folder designs, duplicate-name parent subtitles, and lazy hover before-and-after previews.
- Replaced text-only confirmation lists with visual **before → after** miniature sheets across Review, Result, and **Use the standard Windows icon**, showing distinct multi-glyph notices for foreign icons, Internet `desktop.ini` settings, blocked folders, and Git repositories.
- Added 10 offline interface languages (`de`, `fr`, `it`, `pt-BR`, `pl`, `tr`, `ja`, `ko`, `zh-Hant`, `ru`), bringing the total to **13 languages** (1,465 UI entries per file).
- Preserved `Zone.Identifier` in `Engine.Reset` when a downloaded `desktop.ini` retains other non-icon settings, fixed `ShellIcon` COM release, and serialized concurrent `AddFolders` / `FolderPictures` work.

### Dress all

- Added **Dress all** to **My folders**. Pick a folder and Cromaleta proposes a design for each folder inside it, based on its name. Folders it does not recognize, or whose names touch on something sensitive, stay plain.
- Switch the whole set between six styles, change any single folder, and take everything off at once.
- Folders styled by another program and folders whose settings came from the Internet are left alone.

### Explorer menu

- With the Explorer shortcut turned on, right-clicking a folder shows a **Cromaleta** submenu that applies up to eight favorites and presets, or brings back the Windows icon, without opening the app; it keeps history and Undo, and never replaces an icon Cromaleta did not set.

### Retired

- Removed the Classic workspace layout and the layout-choice prompt. Existing 1.x libraries open in Atelier preserving their designs, history and preferences; Atelier, Obsidian and Orbit remain available.
- Removed the flat white symbol and its effects from the editor. Existing designs that use it still open and look the same. Ready-made symbols are now added as die-cut stickers.

### Folder Time Machine

- Added **Time machine**, which takes the place of History. Walk the line to see how your folders looked at any moment, without changing anything, and go back with one button.
- Press a folder to follow and return only that one. Folders you renamed or moved appear with their current name.
- Folders changed by another program are left alone.
- **Rules** moved from the menu to **My folders**.

### Ideas

- Added the **Ideas** page in Atelier, with three offline ways to create folder designs:
  - **Phrase** (`Phrase`): local grammar in Spanish, English and Simplified Chinese using OKLCH, with transparent interpretation and correction.
  - **Family** (`Breeding`): explore evolving generations of folder designs from one or two parents and take any chosen design to the Studio.
  - **Rings** (`Rings`, `FolderStory`): folder growth rings drawn on demand from the last modification dates of a folder's files, without replacing an existing custom image or touching folders whose current icon cannot be recreated safely.

## 1.3.0 · The Trust Update · 2026-12-21

### Folders and history

- Fixed Cromaleta reporting success for icons that Windows then ignored. Since the [June 2026 update](https://support.microsoft.com/en-us/topic/custom-folder-icons-or-localized-folder-names-might-not-appear-after-installing-the-june-2026-windows-security-update-f105e47a-3bfb-4e64-b757-767cfcdce07a), Windows skips a `desktop.ini` that came from the Internet. The review now marks those folders and replaces the file with a clean one. Undo brings the original back.
- Undo keeps working after you rename or move a folder, or its parent, within the same drive.
- Folder dates are preserved. Undo restores the exact date.
- Added **Use the standard Windows icon** for any folder, including copies and folders styled by another program.
- Added **Back to original** to undo every change to a folder at once. Restyling no longer leaves old icons inside the folder.
- Added **Restore backup**. It adds missing history and library items without replacing anything.
- The Microsoft Store edition keeps its history in `%USERPROFILE%\.cromaleta`, so it survives uninstalling the app. Existing history is copied on first start.
- **Include subfolders** skips hidden folders, tool folders that start with a dot, `node_modules`, `bower_components`, `__pycache__` and Python environments. You can still choose one by hand.
- Folders whose `desktop.ini` uses the system's older text encoding can be styled.
- Several windows or scripts can apply designs at the same time without failing.

### Icons and interface

- Icons include 13 sizes, up from 7, to match Explorer at 100, 125, 150, 175 and 200 % scaling.
- Pale folders get a thin outline at small sizes, so they stay visible on a white background. Cutouts, Home, Personal, Rain and Day Calendar have new colors that are easier to tell apart.
- After applying, you see what Windows shows before and after, with a button to open the folder in Explorer.
- History and folder checks no longer block the window.
- Library settings from newer versions are preserved, and a copy is kept before the first save by a different version.
- Quick Paint opens at once and includes every favorite. New folder no longer checks the disk on each key.
- Errors explain what happened and what to do in your language. Cromaleta follows the Windows high contrast colors, and notices reach screen readers.
- Opening several folders from Explorer brings them to one window.

### Installer, updates and command line

- Uninstalling removes the Explorer menu completely. A menu left by an earlier uninstall or a moved portable copy can be repaired or removed in Settings.
- The installer and uninstaller stop before changing anything if Cromaleta is open. An interrupted uninstall can be repaired by installing again.
- Extracting a newer portable ZIP over an older one now starts the newer version. Damaged update files no longer block the app or `cromactl`.
- An update is tested with a copy of your library before it is activated. If it does not start, the next launch returns to the previous version. Unused copies are removed.
- `cromactl` adds `--json`, `--dry-run`, `-h` and `--replace-untrusted`, and rejects unknown options. `undo` without `--yes` shows a preview.
- The updater can require a release signature that does not depend on GitHub. It is off until the project publishes its key.

## 1.2.0 · The Design Update · 2026-12-21

- New profiles open on Home in Atelier with an AMOLED canvas and a red accent. Existing profiles can try Atelier or keep their layout. Closing the invitation postpones the choice. Switch among Atelier, Obsidian, Orbit and Classic in Settings.
- Home brings together the current design, session work, presets, favorites and folder creation. Save a preset to keep a design across sessions.
- Adjust gradients directly on the folder, preview materials, compare seven icon sizes and simulate four Explorer views. Use `F` in the studio for Focus and `Space` on a library design for Quick Look in the new layouts.
- Place up to eight stickers in the symbol group. Edit their color, size, rotation, order and position locks. Older releases can discard extra stickers when saving, so back up new designs before downgrading.
- Choose from seven interface accents independently of the artwork. Includes the Explorer refresh and distribution checks from [#8](https://github.com/sleepyyhctrr/cromaleta/pull/8).

## 1.1.1 · 2026-12-19

- Fixed Explorer continuing to show a folder's cached content preview in Medium and Large icons after applying a design, for example in folders with videos or images. Cromaleta now asks the Shell to re-read the folder immediately after writing `desktop.ini`, and verifies and restores the exact INI bytes and folder/file attributes. Thanks to [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/issues/6) for the detailed report and reproduction.

## 1.1.0 · 2026-12-18

- Added Simplified Chinese and multilingual design and symbol search, contributed by [@yaoiyiXu](https://github.com/sleepyyhctrr/cromaleta/pull/5) and adapted to the 1.0 catalog. Existing language preferences and custom names are preserved.
- Added a **Community packs** button to Library and Presets. It opens the [gallery](https://sleepyyhctrr.github.io/cromaleta/packs/) in your browser on request.
- Fixed favorites, presets and rule order appearing to change after a failed save, including conflicts between two app instances.
- If both the browser and clipboard are unavailable, external links are shown for manual copying.

## 1.0.0 · 2026-12-18

Cromaleta’s first stable release brings a new tactile library to Windows File Explorer. The previous public version was 0.4.0.

### Design and workflow

- Choose from **70 distinct library designs**. Each has a different silhouette. Finance uses a cash envelope, Invoices a stamped folder and Savings a piggy bank.
- The editor has **85 shapes**. The 37 new objects include a paint palette, a confetti popper, a camera lens and a snow globe. Together with 30 classic tactile models, 8 handcrafted models and 10 base shapes, they work with 13 materials and 355 searchable symbols. Saved designs can still use the 30 retired symbols.
- Browse the [pack gallery](https://sleepyyhctrr.github.io/cromaleta/packs/) in English or [Spanish](https://sleepyyhctrr.github.io/cromaleta/packs/es/).
- Filtering reflows matching tiles without gaps. Thumbnails load as they become visible. The studio creates dropdown rows on demand, reuses brushes and limits repeated file scans. In a paired Windows 11 benchmark, eight searches with UI updates took 8.71 ms versus 53.11 ms previously. See [measurements and limitations](docs/PERFORMANCE.md).

### Reliability and distribution

- File Explorer refreshes the icon immediately after apply and undo. History disables automatic restoration when a folder moves or another folder takes its place. Returning the original folder to its original path allows another attempt.
- Cromaleta can append `desktop.ini` and `cm-*.ico` to the local Git exclude file. It preserves existing rules, skips unsafe metadata and leaves the shared ignore file untouched. These local patterns remain after undo.
- Settings now includes help, feedback and Store-specific guidance. The issue draft contains the app version, distribution channel and Windows build. You can review it before posting.
- The installer and portable ZIP are self-contained and unsigned. The [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) edition uses Store updates and has a separate certification cycle. Use **My folders** or **Ctrl+N** for new styled folders in that edition.
- Windows 10 x64 build 17763 and later are targeted alongside Windows 11 x64. Windows 10 title bars, icons and Explorer instructions were tested using build policies on Windows 11. Native Windows 10 verification is pending.

### Verification

All 142 automated tests passed on Windows 11 x64. We checked the Spanish and English WPF interface, isolated setup and removal, a tampered download, update and rollback, and the unsigned MSIX manifest. See [QA](docs/QA.md).

## 0.4.0 · 2026-12-14

- **Studio UI redesign with own identity:** refined zero-clutter borderless gallery canvas, official 3D Cromaleta logo preserved, unified centered command trigger (`Ctrl+K`, removing duplicate sidebar search), micro-lift tile hover animations, and live Explorer backdrop (`Auto / Dark / Light`) + scale (`256 / 48 / 32 / 16 px`) toggles directly inside the Inspector preview stage.
- **5 curated themes + System & Living Chroma:** *Carbon* (obsidian dark), *Alabaster* (crisp Kintsugi light), *Nirela Sand* (warm studio paper), *Midnight Indigo*, and *Forest*, plus toggleable **Living Chroma** (`Croma vivo`) ambient halo and selection ring dynamically harmonized to the active folder with guaranteed readable contrast.
- **Configurable Studio Floating, Hover Sidebar & Super Dock:** browser-style top-right compact toggle (`Ctrl+B`) switching to rounded floating islands with a `58 px` icon rail, **auto-expanding floating sidebar on mouse hover** (zero grid reflow), optional panoramic **Super Dock** capsule at the bottom center hiding the right inspector, and a top-right **Quick UI Settings** popover alongside full Settings controls.
- **30 new tactile storytelling folder models (`TactileModels` · 48 physical models · 110 built-in designs):** *Code Heatmap, Zipper Archive, Express Parcel, Spiral Notes, Screen Crop, Kintsugi Glass, Cinema Clapper, Vinyl Sleeve, Instant Photo, Swatch Deck, Mixtape Deck, Sketchpad, Boarding Pass, Card Vault, Market Basket, Day Calendar, Blueprint Grid, Hardcover Book, Shell Console, Circuit Board, Server Rack, Game Cartridge, Armored Vault, Cloud Sync, Executive Case, Airmail Pouch, Lab Graduated, Botanical Press, Pill Capsule,* and *Folded Origami* — 100% procedural, frozen geometries, colorable with any hue/material/finish and verified distinct at 24×24 px + 7-frame ICO.
- **New Styled Folder creation (`--new "%V"`, `Ctrl+N`, Explorer background menu):** per-user `HKCU\Software\Classes\Directory\Background\shell\CromaletaNew` ("New folder with Cromaleta" on folder/Desktop right-click) + instant `NewFolderWindow` with Presets first, Tactile/Craft/Classics tabs, 8 quick chroma dots, strict Windows name validation, atomic `CreateDirectoryW` (never overwrites existing folders), Explorer `SHCNE_MKDIR` refresh, and full History/Undo tracking.
- **Performance & verification:** `118/118` automated tests passing, `Search 8` at `6.39 ms` (`190.2 KiB`), `Edit 20` at `0.40 ms` (`51.4 KiB`), `115.5 MiB` private memory, full `Studio.QA` + `--motion` + `--bench` + isolated package & updater cycle verified.

## 0.3.2 · 2026-12-14

- **Performance & de-bloat pass:** enabled hardware GPU rendering for normal runs (`SoftwareOnly` kept only for `--smoke-test`), added frozen brush/transform/geometry caches and bounded LRU caches for `Painter.Draw` and `Painter.Ico`, shared a single `DrawingGroup` across large ICO resolutions (`48–256 px`), replaced 7-pass shadow loop with a single smooth radial shadow, rewrote image palette extraction without LINQ (`stackalloc` histogram), fixed `WrapPanel.ItemHeight` and in-place favorite toggling in Library (`Search 8` 52× faster / 10× fewer allocations; `Edit 20` 78× faster; `Grain 20` >700× faster), and stripped `.pdb` debug symbols from packaged releases.
- **8 tactile physical folder models (`CraftModels`):** Vault, Folio, Pouch, Tray, Satchel, Clip, Buckle and Prism — 100% original, colorable with any hue/gradient and combinable with all 364 symbols.
- **8 high-resolution procedural surface materials (`Materials`):** Volcanic Magma, Arctic Frost, Stellar Nebula, Wood Grain, Pebbled Leather, Brushed Metal, Carbon Fiber and Boreal Aurora.
- **16 featured Craft & Elemental presets** at the top of the Library (80 distinct built-in designs total) plus refined first-run onboarding hint verified in Spanish and English (`116/116` tests passing).

## 0.3.1 · 2026-12-14

- Updated the Cromaleta logo in the Windows app, command line executable, installer and README. Folder designs and application behavior are unchanged.

## 0.3.0 · 2026-12-13

- Added **300 MIT Tabler Icons** translated to Spanish/English (364 searchable symbols total), adaptive small-size contrast, outline/filled styles and simplified legibility at 16–24 px.
- Added **Windows 11 native clean silhouette** plus Binder, Envelope, Notebook and Minimal models, enlarged folder proportions to match native Explorer icons, and a 1-click clean single-color base.
- Added an interactive **Color Wheel & Harmony Palettes** studio (Monochromatic, Analogous, Complementary, Triadic, Tetradic; 2–12 editable swatches; saved palettes; batch color distribution across folders).
- Added a reusable **Personal Icon Library** (*Mis iconos*) to store imported PNG/JPG/ICO/SVG assets independently of source files, and expanded the static SVG sandbox to support local gradients and transforms.
- Added **Smart Rules 2.0** (14 project-stack detectors by top-level markers + rule suggestions), a virtualized **Folder Tree Explorer**, and a verified **Global Theme Switcher** with external-change protection.
- Added an **integrated self-updater** (`Studio.Updates`) with startup/12h checks (toggleable), titlebar badge, SHA-256 verification, isolated slot startup self-test and 1-click rollback.
- Added native Windows 11 rounded window corners (`DWMWCP_ROUND`), refined titlebar controls and lightweight pixel-only animations with **System / Fluid / Reduced** selector in Settings.
- Expanded automated tests to **115 passing cases**, added `scripts/Test-Update.ps1` and verified `--bench` / `--motion` / full UI QA.

## 0.2.0 · 2026-12-13

- Added **Cover Art mode** (`CoverArt`) clipping imported artwork into the front folder panel with pan/scale/rotation support and automatic dominant-color tab tinting.
- Added **Auto-covers** batch scanning in My Folders and `cromactl cover` CLI command (detects `cover`/`poster`/`folder` artwork or high-res `.exe` icons safely without modifying folders until confirmed).
- Added **Quick Paint** (`Cromaleta.exe --quick <folder>`, `Ctrl+Q`, and optional Explorer shortcut) for fast 1-click favorites/cover styling and inline undo.
- Added an interactive **Windows 11 Explorer simulator** (Dark/Light Explorer views at 96, 48, 24 and 16 px) inside the Preview modal (`Ctrl+P`).
- Added true self-contained **portable mode** via `portable.flag` (`./data` next to the executable).
- Added an **on-demand GitHub Releases update checker** in Settings (strict manual trigger, SemVer comparison, HTTPS repository URL validation, zero background traffic).
- Expanded automated tests to 45 passing cases and verified full UI/Shell/packaging pass.

## 0.1.0 · 2026-12-13

- Added 64 original folder designs, favorites, a searchable library, layered editor, icon packs, PNG and seven-size Windows ICO export.
- Added local bulk plans, per-folder assignments, on-demand rules, Explorer notifications and verified undo with an interruption journal.
- Added English and Spanish UI, dark and light themes, command palette, CLI and per-user Windows integration.
- Added Windows x64 packaging, isolated installer verification, 42 automated tests, real window capture and repeatable microbenchmarks (`Studio.QA --bench`).
- Optimized folder planning, journal listing, gallery filtering, live inspector updates, PNG/glyph/texture caching and ICO generation.

Known gaps and verification boundaries are recorded in [QA](docs/QA.md).
