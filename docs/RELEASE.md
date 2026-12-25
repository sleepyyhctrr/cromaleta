# Release checklist

Build and validate on Windows 11 x64 with the pinned SDK, PowerShell 7 and 7-Zip. The latest published release is 1.4.2. Cromaleta targets Windows 10 x64 (1809 or later) and Windows 11 x64; Windows 10 presentation policies are exercised on Windows 11 only and the physical Windows 10 lab pass remains pending before claiming native Windows 10 validation. The NSIS script downloads the official NSIS 3.13 installer, checks the [WinGet manifest digest](https://github.com/microsoft/winget-pkgs/blob/master/manifests/n/NSIS/NSIS/3.13/NSIS.NSIS.installer.yaml) and extracts the compiler under `.tools` without running the vendor installer. The [NSIS license](https://nsis.sourceforge.io/License) permits redistribution of its installer engine. The zlib compression module is used.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
./scripts/Get-NSIS.ps1
./scripts/Package.ps1
./scripts/Test-Package.ps1
./scripts/Test-Update.ps1
```

Run `tools/Studio.QA` on an interactive Windows desktop (or `pwsh scripts/Verify.ps1`, which runs all 4 test partitions plus 14 QA modes including `--matter`, `--time` and `--image`) and review the real window in Spanish, English and Simplified Chinese, in both themes and compact sizes. For individual presentation checks on the Windows 11 host:

```powershell
dotnet run -c Release --project tools/Studio.QA -- --verify-ui
dotnet run -c Release --project tools/Studio.QA -- --atelier
dotnet run -c Release --project tools/Studio.QA -- --matter
dotnet run -c Release --project tools/Studio.QA -- --time
dotnet run -c Release --project tools/Studio.QA -- --image
dotnet run -c Release --project tools/Studio.QA -- --design-update
dotnet run -c Release --project tools/Studio.QA -- --design-update en
dotnet run -c Release --project tools/Studio.QA -- --design-update zh
dotnet run -c Release --project tools/Studio.QA -- --upgrade-ui
dotnet run -c Release --project tools/Studio.QA -- --upgrade-keep
dotnet run -c Release --project tools/Studio.QA -- --zh
dotnet run -c Release --project tools/Studio.QA -- --store
dotnet run -c Release --project tools/Studio.QA -- --verify-win10 17763
dotnet run -c Release --project tools/Studio.QA -- --verify-win10 19045
```

These checks cover fonts, MDL2 glyphs, classic menu wording, color layers and 360-unit-high windows; they run on Windows 11 only and do not emulate the core, Shell or installer. The physical Windows 10 pass uses `scripts/Test-WindowsDesktop.ps1 -RequireWindows10 -PortableZip .\Cromaleta-1.3.0-win-x64-Portable.zip -Sha256 '<64 hex characters>'` on a real Windows 10 desktop (the script refuses to certify Windows 10 on a Windows 11 host) plus the manual Shell, menu, MSIX and installer review in [QA](QA.md) and the [compatibility handoff](handoffs/COMPATIBILITY.md).

For performance changes, follow the paired workflow and reproduction steps in [PERFORMANCE](PERFORMANCE.md), using `scripts/Measure-Performance.ps1` and `tools/Studio.QA -- --perf` / `--motion`. Document measured limits with the optimizations; do not quote the synthetic unqueued search burst as overall application speed.

The two Windows targets share the self-contained runtime. A new stage is used for every build. The ZIP is for unpacking into an empty directory. The NSIS installer uses the current account and refuses an occupied destination. Verify the SHA-256 manifest for both files. NSIS uses a generated file list on uninstall. Neither installer nor uninstaller should remove personal files or history. The local smoke test extracts both packages into newly created temporary directories; the installer's isolated mode skips persistent shell registration and shortcuts, and the test checks that a sentinel remains after uninstallation. Record results and outstanding environments from [the compatibility handoff](handoffs/COMPATIBILITY.md) with the release.

The v1 update client accepts files in the ZIP root, `es/` and `licenses/` only. Keep the GitHub satellite resource override in both packaging and update tests. Cromaleta’s own translations are compiled into the app. MSIX also includes the Simplified Chinese WPF resources. Before publication, test the candidate ZIP with the previous public client in an isolated update lab.

## MSIX and Microsoft Store

`scripts/Package-Msix.ps1` builds an **unsigned local MSIX** for structural verification using `makeappx.exe` from the Windows 10/11 SDK (or `-MakeAppx`). It fills the manifest placeholders from `Directory.Build.props` (version `Major.Minor.Patch.0`), declares `MinVersion 10.0.17763.0` (Windows 10 1809) and `MaxVersionTested 10.0.26100.0`, includes the `cromactl.exe` app execution alias and generates the Store visual assets from the project logo. The `Build MSIX (Microsoft Store)` GitHub Actions workflow (`.github/workflows/msix.yml`) runs the same script on `workflow_dispatch` and on `v*` tags and uploads the `Cromaleta-MSIX` artifact.

Upload the validated unsigned MSIX only to Partner Center for certification. Keep it out of the public GitHub downloads. The Microsoft Store edition is a separate package signed by Microsoft after submission and certification in Partner Center. Its public listing may lag behind GitHub. Never describe the Store listing as updated or accepted before it is live. The Store edition updates through the Store, does not use the GitHub self-updater and cannot register the classic Explorer context menu; those differences belong in the release notes and README. Direct GitHub packages (`Cromaleta-1.3.0-win-x64-Setup.exe` and `Cromaleta-1.3.0-win-x64-Portable.zip`) remain unsigned.

## Release signatures

The direct GitHub packages are unsigned binaries; authenticity relies on the SHA-256 manifest and the HTTPS transport. For a second, channel-independent proof, Cromaleta can also require an **ECDSA P-256 (SHA-256) signature over `SHA256SUMS.txt`**:

1. Outside the repository, run `pwsh scripts/New-SigningKey.ps1 -KeyDir <private-folder>`. It refuses to write inside the repo, stores `cromaleta-signing-key.pem` (private) in that folder and prints the public key.
2. Paste the printed public key into `ReleaseSigning.PublicKeyPem` in `src/Studio.Updates/ReleaseSigning.cs` and commit. While the constant is empty the updater keeps the current behavior; once it is filled in, every update download also fetches `SHA256SUMS.txt` and `SHA256SUMS.txt.sig` from the release, verifies the signature with the embedded key and checks that the manifest covers the exact package name and digest. A missing or invalid signature rejects the update.
3. After `Package.ps1` writes `artifacts/SHA256SUMS.txt`, run `pwsh scripts/Sign-Release.ps1 -KeyFile <private-folder>\cromaleta-signing-key.pem -SumsFile artifacts\SHA256SUMS.txt` and attach both `SHA256SUMS.txt` and `SHA256SUMS.txt.sig` to the release.

**The signature is mandatory since 1.4.0.** A release without a valid `SHA256SUMS.txt.sig` is rejected by every installed copy from 1.4.0 on, and losing the private key leaves them without updates. The private key is never committed to this repository; only the public one is. The updater tests exercise the signed path with ephemeral in-memory keys.

## Versioning

Use semantic versioning and change `Directory.Build.props` and the release notes together. `scripts/Package.ps1`, `scripts/Package-Msix.ps1`, `scripts/Test-Package.ps1`, `Setup.nsi` and the output names derive the version from `Directory.Build.props`. The `verify` workflow refuses a `vX.Y.Z` tag that does not match `<Version>` exactly. Keep the changelog incremental for the newest release and preserve historical entries. Commit package lock files from a standard restore; the packaging scripts additionally resolve the self-contained `win-x64` graph and publish with `-p:RestoreLockedMode=true`, and their trailing `dotnet restore --force-evaluate` returns the committed plain lock files. The .NET compiler is deterministic and maps source paths. Timestamps, compression and unsigned host binaries may differ between builds. Do not claim identical archives without comparing their hashes.

## Publishing

The GitHub workflow builds and tests on pushes and pull requests. Manual dispatch and `v*` tag pushes prepare and verify installer, portable ZIP and update-cycle artifacts without creating a release. The already published `v1.2.0` tag predates this trigger, so its packaging evidence is the local QA recorded in `docs/QA.md`. After separate owner authorization, use a reviewed tag and GitHub Releases to prepare a draft. Attach `Cromaleta-<version>-win-x64-Setup.exe`, `Cromaleta-<version>-win-x64-Portable.zip`, `SHA256SUMS.txt` and `SHA256SUMS.txt.sig`. Include the tested OS (Windows 11 x64; Windows 10 1809+ target with policy checks on Windows 11 only and the physical Windows 10 pass pending), the unsigned status of direct GitHub packages, the separate signed Microsoft Store edition and its listing lag, limitations (Windows 10 / external USB / sync / DPI / accessibility matrix pending, WinGet submission status) and rollback instructions. Review the draft privately and publish only when authorized.

Before publishing, review the Spanish, English and Simplified Chinese documentation and public links: the [public pack gallery](https://sleepyyhctrr.github.io/cromaleta/packs/) ([español](https://sleepyyhctrr.github.io/cromaleta/packs/es/)), the [Ko-fi page](https://ko-fi.com/sleepyyhctrr), the [Microsoft Store listing](https://apps.microsoft.com/detail/9P7XBX272WJV) and the [GitHub repository](https://github.com/sleepyyhctrr/cromaleta). Verify the release figures against tests and the catalogue (70 distinct library designs, 355 searchable symbols, 85 editor shapes including 75 physical models — 37 + 30 + 8 —, 13 classic textures, 9 illuminated matters and 13 ICO sizes), verify internal links and images, and keep personal paths, credentials and unverified claims out of Git and release notes. Before publishing 1.4.0, also confirm that `Test-Update.ps1` and the v1.3 update client accept the 1.4.0 ZIP layout `(por confirmar)`.
