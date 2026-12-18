# Contributing to Cromaleta

Read [the architecture](docs/ARCHITECTURE.md), [the safety policy](SECURITY.md) and [the performance notes](docs/PERFORMANCE.md). Create a topic branch from the latest reviewed development commit. Keep a single purpose per change. Use the SDK selected by `global.json` and PowerShell 7. Cromaleta targets Windows 10 x64 (1809 or later) and Windows 11 x64; local builds, tests and packaging are validated on Windows 11.

## Validate

From the repository root:

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
dotnet run --project tools/Studio.QA -c Release
dotnet run --project src/Studio.App -c Release
```

Run `tools/Studio.QA` on an interactive Windows desktop for UI, Shell, packaging or interaction changes. Review the real window in Spanish and English, in both light and dark themes, and at compact sizes. Use `scripts/Capture.ps1` to refresh documentation images only after review.

Windows 10 is a compatibility target. On the Windows 11 development host, `dotnet run -c Release --project tools/Studio.QA -- --verify-win10 17763` and `-- --verify-win10 19045` exercise the Windows 10 1809 and 22H2 presentation policies (fonts, MDL2 glyphs, classic menu wording and small-height dialogs). They run on Windows 11 only and do not emulate the core, Shell or installer; the physical Windows 10 pass is described in [docs/QA.md](docs/QA.md). The `scripts/Test-WindowsDesktop.ps1` helper refuses `-RequireWindows10` on Windows 11 hosts.

For performance work, follow the paired measurement workflow and reproduction steps in [docs/PERFORMANCE.md](docs/PERFORMANCE.md), using `dotnet run -c Release --project tools/Studio.QA -- --perf` and `-- --motion` alongside `scripts/Measure-Performance.ps1`. Report before/after numbers with their limits, and do not present the synthetic unqueued filter burst as overall application speed. For packaging changes, run `scripts/Package.ps1`, `scripts/Test-Package.ps1` and `scripts/Test-Update.ps1` in isolated temporary directories; `scripts/Package-Msix.ps1` produces an unsigned local MSIX for structural checks only.

## Safety and privacy

Tests must create their own temporary trees. Never change Desktop, Documents, an existing checkout, a sync root or a system directory as a test. Never reset Explorer, modify global associations, run elevated, follow reparse points or overwrite unknown icons or metadata. Treat metadata, logs, backups and screenshots containing names as private, and keep application paths out of fixtures, logs and Git.

All application features work offline. Require explicit human action for changes to target folders, and verify backup, failure, cancellation and exact restoration. The local Git exclude writes only `desktop.ini` and `cm-*.ico` entries to `.git/info/exclude`, never to `.gitignore`, and never invokes Git.

## Pull requests

Submit one regression test per bug. For a renderer change, check 16, 24 and 256 px and update the application mark if relevant. Keep UI copy in both languages and preserve the Spanish/English documentation and figures together (70 distinct library designs, 355 searchable symbols, 85 editor shapes including 75 physical models: 37 + 30 + 8, and 13 materials). Record coverage gaps and visual evidence in the pull request. Keep the changelog incremental and preserve historical entries. Confirm any third-party license before adding an asset and preserve third-party notices; do not copy reference product resources. Contributions use the MIT license. No generated binaries, package caches, credentials or machine-specific paths in source control.
