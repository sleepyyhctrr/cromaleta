# Changelog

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
