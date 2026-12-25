# Security and recovery

**Cromaleta 1.4.2** is the latest published release for Windows 10 x64 (1809 or later) and Windows 11 x64. From 1.4.0, the in-app updater also requires an ECDSA P-256 signature of `SHA256SUMS.txt` made with a key kept outside GitHub. The direct GitHub packages (installer and portable ZIP) are **unsigned**. The Microsoft Store edition is a separate MSIX package signed and distributed by Microsoft; its public listing may lag behind the latest GitHub release until Store certification completes. Report a suspected vulnerability through private vulnerability reporting on the hosting repository once enabled, or contact the maintainer directly. Never include a real backup, journal, local path, access token, personal screenshot or account name in a public issue.

## What Cromaleta touches in Windows

Cromaleta only changes the local folders you explicitly confirm. It never requests administrator rights, never restarts `explorer.exe`, never patches system binaries and never modifies `HKLM` or protected file associations (`UserChoice`).

- **Folders:** writes a hidden `cm-*.ico` and a UTF-16LE `desktop.ini` inside the chosen local folders, and optionally appends `desktop.ini` and `cm-*.ico` to `.git/info/exclude`.
- **Optional Explorer menu (installer and portable editions only):** if enabled in Settings, registers per-user directory context menu entries under `HKCU\Software\Classes`. Unavailable in the Microsoft Store (MSIX) edition.

## Where undo data lives

All undo records and archived icons stay in your local state root:

- **Installer or default portable ZIP:** `%LOCALAPPDATA%\Cromaleta`
- **Portable ZIP with `portable.flag`:** `<Cromaleta folder>\data`
- **Microsoft Store edition:** `%USERPROFILE%\.cromaleta` (outside private package AppData so it survives uninstalling the app)

Inside that root, `history\` and `icons\<SHA-256>.ico` store folder transaction records, original `desktop.ini` bytes (including any Mark of the Web) and archived icons so **Time machine** can return any folder to an earlier state or its original icon.

## Recovery

1. Stop other writers. Keep the affected folder and all of its hidden files in place. Copy the local state folder, available from Settings, to a private location before attempting repairs.
2. Open **Time machine**. Undo the latest change first (or run `cromactl undo <guid> --yes`), or travel to a previous batch or choose **Leave it all as before** to return all changed folders to their original state. Opening Time Machine never writes to disk without confirmation.
3. History follows a folder that was renamed or moved on the same volume, using its file identity. If it shows **«Carpeta no encontrada» / "Folder not found"**, the folder was deleted or its drive is not connected. Undo never writes into a different folder that now occupies the path.
4. If an external application changed `desktop.ini` or a folder icon hash differs, Cromaleta refuses to overwrite the external change blindly. Compare both versions privately.
5. Backups exported from Settings contain local state JSON, replaced icons and full paths. They are unencrypted. Use **Restore backup** in Settings to add the missing records. Existing records are never replaced and no folder is changed. Only restore your own backups. Icons themselves remain inside target folders.

## Files from the Internet

A `desktop.ini` that carries the Mark of the Web can point to remote or executable content. Cromaleta never clears that mark on the original content. After you confirm the change in the review, it writes a new file that contains only the local icon, and keeps the original bytes and mark in the history for Undo.

## Boundaries

The app is for local, user-owned, trusted directories. It rejects reparse points, volume roots, system paths, multiple hard links on metadata files, invalid encodings and remote shares. It cannot provide an atomic transaction spanning two drives or defend against an administrator or a malicious process with the same account mutating files during the operation. The journal lives in the same user profile. Keep independent backups. Do not run elevated.

Applying a design inside a Git working tree attempts to append the `desktop.ini` and `cm-*.ico` patterns to `.git/info/exclude` (using the shared common directory for linked worktrees) while preserving existing content; it never modifies `.gitignore` and never runs Git. Outside a repository, or if the exclude file cannot be updated safely, it does nothing. This local exclude is not a security boundary and does not commit or publish anything.

SVG is a restricted static subset. Packs (`.cromapack`, max 128 MiB / 256 designs) may contain user artwork; avoid untrusted files. Optional Explorer integration affects only the current user's classic directory menu and is unavailable in the Microsoft Store MSIX edition, where Windows does not allow packaged apps to register those entries; create styled folders from My folders or with `Ctrl+N`. The packaged edition updates through the Microsoft Store and does not use the GitHub self-updater. The installer does not remove metadata, generated icons or history on uninstall. Disable integration before relocating the portable app. Do not republish unsigned test artifacts, or an unsigned local MSIX, as a verified or Store release.

Only local metadata can be used. Linked worktrees must also identify this worktree through their backlink. Cromaleta skips unreadable files, ambiguous encodings, reparse points and multiply linked exclusion files. Undo leaves the two repository-wide ignore rules in place.

The app sends no telemetry and runs no resident agent. Optional update checks contact GitHub Releases only when enabled or requested, and downloads require explicit confirmation with SHA-256 and startup self-test verification. Help and feedback buttons open GitHub (or the Microsoft Store review page in the packaged edition) with a draft/review step; the bug draft contains only version, channel and Windows build, and opens in your browser when you click Report a problem. You choose whether to publish it. Never post history files, backups, tokens or personal paths publicly.
