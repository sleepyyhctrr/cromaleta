# Release checklist

Build on Windows 11 x64 with the pinned SDK, PowerShell 7 and 7-Zip. The NSIS script downloads the official NSIS 3.13 installer, checks the [WinGet manifest digest](https://github.com/microsoft/winget-pkgs/blob/master/manifests/n/NSIS/NSIS/3.13/NSIS.NSIS.installer.yaml) and extracts the compiler under .tools without running the vendor installer. The [NSIS license](https://nsis.sourceforge.io/License) permits redistribution of its installer engine. The zlib compression module is used.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore -warnaserror
dotnet test --project tests/Studio.Tests -c Release --no-build
./scripts/Get-NSIS.ps1
./scripts/Package.ps1
./scripts/Test-Package.ps1
```

The two targets share the self-contained runtime. A new stage is used for every build. The ZIP is for unpacking into an empty directory. The NSIS installer uses the current account and refuses an occupied destination. Verify the SHA-256 manifest for both files. NSIS uses a generated file list on uninstall. Neither installer nor uninstaller should remove personal files or history.

The local smoke test extracts both packages into newly created temporary directories. The installer's isolated mode skips persistent shell registration and shortcuts. The test checks a sentinel remains after uninstallation. Complete the interactive lab pass in [the compatibility handoff](handoffs/COMPATIBILITY.md) before release.

Use semantic versioning. Change Directory.Build.props, installer metadata, output names in scripts, settings and release notes together. Commit package locks from a standard restore. The .NET compiler is deterministic and maps source paths. Timestamps, compression and unsigned host binaries may differ between builds. Do not claim identical archives without comparing their hashes.

The GitHub workflow builds and tests. Manual dispatch prepares artifacts without creating a release. After separate owner authorization, use a reviewed tag v0.1.0 and GitHub Releases to prepare a draft. Attach both archives and SHA256SUMS.txt. Include the tested OS, unsigned status, limitations and rollback instructions. Review the draft privately and publish only when authorized. Never put personal paths or signed credentials in Git.
