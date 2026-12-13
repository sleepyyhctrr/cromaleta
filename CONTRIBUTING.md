# Contributing to Cromaleta

Read [the architecture](docs/ARCHITECTURE.md) and [the safety policy](SECURITY.md). Create a topic branch from the latest reviewed development commit. Keep a single purpose per change. Use the SDK selected by global.json and PowerShell 7 on Windows 11 x64.

Run `dotnet restore --locked-mode`, `dotnet build -c Release --no-restore` and `dotnet test --project tests/Studio.Tests -c Release`. Run `dotnet run --project tools/Studio.QA -c Release` on an interactive Windows desktop for UI changes. Use `scripts/Capture.ps1` to refresh documentation images only after review.

Tests must create their own temporary trees. Never change Desktop, Documents, an existing checkout, a sync root or a system directory as a test. Treat metadata, logs, backups and screenshots containing names as private.

Submit one regression test per bug. For a renderer change, check 16, 24 and 256 px and update the application mark if relevant. Keep UI copy in both languages. Record coverage gaps and visual evidence in the pull request. Confirm any third-party license before adding an asset. Contributions use the MIT license. No generated binaries, package caches or machine-specific paths in source control.
