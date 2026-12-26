# Avalonia 0.21A handoff

The Windows and Linux builds share one Avalonia project. The release tag is `v0.21`. Run `dotnet test SMB4LeagueImportTool.Tests -c Release` and then `./publish.ps1` in PowerShell 7. Each ZIP contains the platform executable and `ReadMe.txt`.

## Workflow

- A valid folder loads automatically on selection and startup. A blocked load can be retried after the game closes.
- Registered and Unregistered reflect the saved state. Pending changes bypasses search temporarily. Reviewing and saving includes every pending edit in load order.
- Save details resets its scroll position when the selection changes. Team, division and conference counts are optional and scoped to the selected league.
- File actions apply to the selected row. Export checks for a running game again after the picker closes and refuses to replace `master.sav`. Duplicate registrations count once.
- F1 opens Help. Menu → About shows the version and log path.

## Verification

132 Release tests passed on Windows. The packaged Windows app loaded synthetic saves and opened the folder and export pickers. The native Linux executable ran in Ubuntu 24.04 under WSL on a virtual display. A test registration swap created a timestamped backup. The layout review covered both themes, including a separate Linux test copy forced to dark mode.

Before relying on the tool on Steam Deck, verify game detection under Proton, theme detection, native file pickers and file manager integration on the device. Use copies of saves. The Windows build under Wine or Proton also needs testing.
