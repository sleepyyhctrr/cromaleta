# Security and recovery

Version 0.1.0 is a private development build for Windows 11 x64. Report a suspected vulnerability through private vulnerability reporting on the hosting repository once enabled. For a private checkout, contact its owner directly. Never include a real backup, journal, local path, access token or personal screenshot in a public issue.

## Recovery

1. Stop other writers. Keep the affected folder and all of its hidden files in place. Copy the local state folder, available from Settings, to a private location before attempting repairs.
2. Open History. Undo the latest change to that folder first. An interrupted entry can be retried. The CLI accepts `cromactl undo <guid> --yes`. Both surfaces verify the directory identity and content before modifying files.
3. If an external application changed desktop.ini, or an icon hash differs, leave both versions intact. Compare the backup with the current INI privately. Never replace a newer file blindly. A moved folder must return to the original path and retain its file identity for automatic recovery.
4. Backups exported from Settings contain local state JSON and full paths. They are unencrypted. After losing a profile, close the app, extract only your own backup to a fresh directory, verify its contents and copy missing records to the local state directory. Preserve any newer records. Icons themselves remain inside target folders.

## Boundaries

The app is for local, user-owned, trusted directories. It rejects reparse points, volume roots, system paths, multiple hard links on metadata files, invalid encodings and remote shares. It cannot provide an atomic transaction spanning two drives or defend against an administrator or a malicious process with the same account mutating files during the operation. The journal lives in the same user profile. Keep independent backups. Do not run elevated.

SVG is a restricted static subset. Packs may contain user artwork. Avoid untrusted backups. Optional Explorer integration affects the current user's classic directory menu. The installer does not remove metadata, generated icons or history on uninstall. Disable integration before relocating the portable app. Do not republish unsigned test artifacts as a verified release.
