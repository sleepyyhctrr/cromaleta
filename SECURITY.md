# Security and recovery

**Cromaleta 1.3.x** is an open-source release for Windows 10 x64 (1809 or later) and Windows 11 x64. The direct GitHub packages (installer and portable ZIP) are **unsigned**. The Microsoft Store edition is a separate MSIX package signed and distributed by Microsoft; its public listing may lag behind the latest GitHub release until Store certification completes. Report a suspected vulnerability through private vulnerability reporting on the hosting repository once enabled, or contact the maintainer directly. Never include a real backup, journal, local path, access token, personal screenshot or account name in a public issue.

## Recovery

1. Stop other writers. Keep the affected folder and all of its hidden files in place. Copy the local state folder, available from Settings, to a private location before attempting repairs.
2. Open History. Undo the latest change to that folder first. An interrupted entry can be retried. The CLI accepts `cromactl undo <guid> --yes`. Both surfaces verify the directory identity and content before modifying files.
3. History follows a folder that was renamed or moved on the same volume, using its file identity. If it shows **«Carpeta no encontrada» / "Folder not found"**, the folder was deleted or its drive is not connected. Undo never writes into a different folder that now occupies the path.
4. If an external application changed `desktop.ini`, or an icon hash differs, leave both versions intact. Compare the backup with the current INI privately. Never replace a newer file blindly.
5. Backups exported from Settings contain local state JSON, replaced icons and full paths. They are unencrypted. Use **Restore backup** in Settings to add the missing records. Existing records are never replaced and no folder is changed. Only restore your own backups. Icons themselves remain inside target folders.

## Files from the Internet

A `desktop.ini` that carries the Mark of the Web can point to remote or executable content. Cromaleta never clears that mark on the original content. After you confirm the change in the review, it writes a new file that contains only the local icon, and keeps the original bytes and mark in the history for Undo.

## Boundaries

The app is for local, user-owned, trusted directories. It rejects reparse points, volume roots, system paths, multiple hard links on metadata files, invalid encodings and remote shares. It cannot provide an atomic transaction spanning two drives or defend against an administrator or a malicious process with the same account mutating files during the operation. The journal lives in the same user profile. Keep independent backups. Do not run elevated.

Applying a design inside a Git working tree attempts to append the `desktop.ini` and `cm-*.ico` patterns to `.git/info/exclude` (using the shared common directory for linked worktrees) while preserving existing content; it never modifies `.gitignore` and never runs Git. Outside a repository, or if the exclude file cannot be updated safely, it does nothing. This local exclude is not a security boundary and does not commit or publish anything.

SVG is a restricted static subset. Packs may contain user artwork. Avoid untrusted packs or backups. Optional Explorer integration affects only the current user's classic directory menu and is unavailable in the Microsoft Store MSIX edition, where Windows does not allow packaged apps to register those entries; create styled folders from My folders or with `Ctrl+N`. The packaged edition updates through the Microsoft Store and does not use the GitHub self-updater. The installer does not remove metadata, generated icons or history on uninstall. Disable integration before relocating the portable app. Do not republish unsigned test artifacts, or an unsigned local MSIX, as a verified or Store release.

Only local metadata can be used. Linked worktrees must also identify this worktree through their backlink. Cromaleta skips unreadable files, ambiguous encodings, reparse points and multiply linked exclusion files. Undo leaves the two repository-wide ignore rules in place.

The app sends no telemetry and runs no resident agent. Optional update checks contact GitHub Releases only when enabled or requested, and downloads require explicit confirmation with SHA-256 and startup self-test verification. Help and feedback buttons open GitHub (or the Microsoft Store review page in the packaged edition) with a draft/review step; the bug draft contains only version, channel and Windows build, and opens in your browser when you click Report a problem. You choose whether to publish it. Never post history files, backups, tokens or personal paths publicly.
