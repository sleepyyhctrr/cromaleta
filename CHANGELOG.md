# Changelog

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
