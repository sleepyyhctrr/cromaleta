# Local development

Read docs/STATUS.md, docs/DECISIONS.md and docs/TASKS.md first. Check shared Basic Memory if available. Use a private local checkout. No Codex Cloud, uploads, public releases, purchases or credentials. No nested delegation. Keep other agents in separate worktrees with disjoint files. The owner merges branches after review. Limit cross-review to two rounds.

Only test writes under newly created temporary directories. Never reset Explorer, modify global associations, run elevated, follow reparse points, or overwrite unknown icons or metadata. Keep application paths out of fixtures and logs in Git. All app features work offline. Require explicit human action for changes to target folders. Check backup, failure, cancellation and exact restoration.

Build with the .NET 10 SDK on Windows 11. Run dotnet test -c Release. Review the real UI in both languages and themes. Preserve third-party notices. Do not copy reference product resources. Update status with actual verification and open risks.
