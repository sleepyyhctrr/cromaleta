# Changelog

## 1.0.0 · 2026-12-18

- **First stable 1.0 release:** Cromaleta is now distributed through the [Microsoft Store](https://apps.microsoft.com/detail/9P7XBX272WJV) (signed by Microsoft) alongside the self-contained Windows 11 x64 installer and portable ZIP, with an MSIX packaging workflow and updated screenshot/demo website.
- **Explorer refresh fix:** applying or undoing a folder design now sends synchronous `SHCNE_UPDATEDIR` and `SHCNE_UPDATEITEM` notifications for the target folder and its parent, after releasing journal locks and directory handles. Custom icons appear immediately in open Explorer views without needing to reapply or restart Explorer.
- **Verification:** `119/119` automated tests passing (including an immediate Shell icon apply/undo regression test), full `Studio.QA`, package/installer verification and isolated updater rollback cycle.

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
