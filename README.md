<img width="1000" alt="Super Mega Baseball 4 League Import Tool — Avalonia Build" src="docs/avalonia-header.png" />


# Super Mega Baseball 4 League Import Tool (LIT)

**Version 0.21A (December 24, 2026)** · [Download for Windows or Linux](#download) · [Quick tutorial](#quick-tutorial)

You download a league, drop the `league-*.sav` file into your saves folder, fire up **Super Mega Baseball 4** and... nothing.

You can sit there looking right at the file in Windows Explorer. So why can't SMB4 see it?

## What This Tool Does

SMB4 keeps a list of the leagues and franchises it loads in a file called `master.sav`. Copying somebody's league into your folder gets the save onto your PC. It doesn't add that league to the list.

That's where the **League Import Tool (LIT)** comes in. Choose your saves folder, check **Registered** next to the league you want and click **Review changes**. LIT updates the list and backs up `master.sav`.

Change your mind? Uncheck it and save again. The league disappears from the game. The file stays right where you put it.

---

## What This Tool Does **Not** Do

LIT does **not** edit the contents of your league or franchise saves.

It doesn't modify:

- Rosters
- Players
- Teams
- Uniforms
- Stats
- Franchise progress
- League rules
- Gameplay data

It mainly updates which league/franchise save files SMB4 should load from `master.sav`.

---

## What changed since 0.20?

You can move the executable by itself now. Sorting the list leaves the save order alone, and one corrupt league no longer stops the whole folder from loading. The new Avalonia interface follows your system theme. There's also an experimental native Linux build. [See the changes in the user guide](docs/README.txt).

## Quick Tutorial

### 1. Close Super Mega Baseball 4

Close the game completely. Sitting at the main menu still counts as running the game.

### 2. Back up your saves

Copy the whole saves folder somewhere safe. LIT backs up master.sav when you save changes. That backup won't bring back a league file you accidentally overwrote.

### 3. Launch the tool

Extract the [ZIP for your platform](#download) first. You'll find the program and `ReadMe.txt` together in the extracted folder.

On Windows, run:

```text
SMB4LeagueImportTool.exe
```

On Linux, see [Linux / Steam Deck](#linux--steam-deck).

### 4. Select your SMB4 saves folder

Click **Choose saves folder…** and open the folder containing `master.sav` and your `league-*.sav` files. On Windows, look under `%LOCALAPPDATA%\Metalhead\Super Mega Baseball 4\<SteamID64>`.

LIT loads the folder automatically and remembers it next time. I'm using a copy with sample saves here. Keep an eye on **Beta League**.

![Choose the folder containing master.sav.](docs/screenshots/folder.png)

### 5. Find your league or franchise

Search by name, type, GUID or filename. Open **Details** to compare the GUID, filename and team, division and conference counts when available. **Registered** and **Unregistered** show the saved state. **Pending changes** shows every edit. Switch back to **All saves** and your search is still there. In this example, **Beta League** is on disk but its **Registered** box is empty.

![Loaded saves with Beta League unchecked and five entries registered.](docs/screenshots/loaded.png)

### 6. Check or uncheck Registered

Check **Beta League** to make it appear in SMB4. Unchecking a league hides it from the game and leaves its file on disk. The footer counts all pending changes, including any hidden by a filter. Choose **Undo** for one row or **Discard all** to restore the last saved registrations.

![Beta League is now checked and Review changes is enabled.](docs/screenshots/registered.png)

### 7. Click Review changes

Check the destination, names and registration counts before clicking **Save changes**. Adding Beta League increases the count from five to six.

![Confirm Save Changes shows five registrations before and six after.](docs/screenshots/confirm.png)

Wait for the status bar to confirm that the tool updated `master.sav` and made a backup. Look in your saves folder for a file such as `master.sav.20260403-153012-123.bak`.

![The status bar confirms a successful save and timestamped backup.](docs/screenshots/saved.png)

### 8. Launch SMB4 and verify

Close LIT and fire up SMB4. In this example, Beta League should show up now. Same league file. The game finally knows to load it.

---

## Features

### Register / Unregister Leagues and Franchises

Use the **Registered** checkbox to control whether SMB4 loads a league or franchise.
The save file itself remains in your folder either way.

---

### Safer `master.sav` Saving

When saving changes, LIT:

- Rebuilds the registration list
- Keeps default leagues first
- Avoids duplicate entries
- Warns about missing save files
- Creates timestamped backups
- Avoids directly overwriting the live save file mid-process

This doesn't make save editing magically risk-free, but it is much safer than raw manual editing.

---

### Missing Save Detection

If `master.sav` references a league/franchise file that is missing, LIT will warn you. That helps avoid broken registrations where SMB4 expects a save file that no longer exists.

---

### Filename Repair

Each `league-*.sav` file has an internal GUID. 
Sometimes files are copied, renamed, exported, or shared manually, and the filename no longer matches the internal GUID.

LIT lists mismatches and any destination backups before asking whether to repair filenames. Choosing **Repair filenames** applies the repairs immediately. **Discard all** only undoes pending registration changes.

---

### Export Saves

Select the league or franchise you want to share. Under **Save details**, click **File actions → Export selected save**. On a small screen, open **Details** first. You can export a league without registering it.

Pick a new filename or a different folder. LIT blocks exports to `master.sav` in any folder. Other files can still be replaced, so check the name before you click Save.

---

### Logs

LIT writes diagnostic logs to help troubleshoot issues.

Logs include:

- Tool version
- Operating system and .NET version
- Selected saves folder
- Load/save/export events
- Filename repair results
- Cleanup events
- Errors and exceptions
- Wine/Proton environment details when applicable

On native Windows, logs are usually stored here:

```text
%LOCALAPPDATA%\SMB4LeagueImportTool\Logs\SMB4LeagueImportTool.log
```

You can also click:

```text
Menu → Open logs
```

inside the tool.

---

## Steam Cloud Warning

Steam Cloud may overwrite local save changes after you edit `master.sav`.

Recommended workflow:
1. Close SMB4.
2. Back up your saves.
3. Temporarily disable Steam Cloud if needed.
4. Use LIT.
5. Launch SMB4 and confirm your saves work.
6. Re-enable Steam Cloud only after confirming everything looks right.

Steam Cloud is useful, but when you are editing save files manually, it can also be the helpful friend who puts your tools back in the wrong drawer.

---

## Linux / Steam Deck

> **Experimental** — I tested loading, registration and backups with sample saves in Ubuntu under WSL. I still need to try it on a Steam Deck. Close SMB4 yourself and use a copy of your saves. Running-game detection is unverified.

LIT has a native Linux build for 64-bit PCs and the Steam Deck. It does not need Wine, Proton or Protontricks, even though SMB4 itself runs through Proton.

1. Download the `linux-x64.zip` package.
2. On Steam Deck, switch to Desktop Mode.
3. Extract the ZIP and run `SMB4LeagueImportTool` from the extracted folder.

If it does not start, allow it to run as a program: `chmod +x SMB4LeagueImportTool`, or **Properties > Permissions > Is executable** in the Steam Deck file manager.

For a normal Steam install, the saves folder is usually:

```text
~/.local/share/Steam/steamapps/compatdata/1487210/pfx/drive_c/users/steamuser/AppData/Local/Metalhead/Super Mega Baseball 4/<SteamID64>
```

`1487210` is the Steam App ID for Super Mega Baseball 4. The path is different if the game is in another Steam library, or if Steam is installed through Flatpak. `.local` is a hidden folder. In most folder pickers, `Ctrl+H` shows hidden folders.

Logs and settings are stored here:

```text
~/.local/share/SMB4LeagueImportTool
```

### Using the Windows build through Wine or Proton

Use the native Linux build if you can. The Windows build still detects Wine and Proton, logs environment details, and warns if it appears to run in the wrong Protontricks prefix. For Protontricks, choose:

```text
Super Mega Baseball 4 (1487210)
```

If the window stays blank or flickers, set the environment variable `SMB4LIT_SOFTWARE_RENDERING` to `1`. This also works for the native Linux build.

---

## Troubleshooting

### The tool says `master.sav` was not found

You probably selected the wrong folder.

Pick the folder that directly contains:

```text
master.sav
```

---

### My league/franchise does not appear in SMB4

Check that:

- The save is registered in LIT
- The matching `league-*.sav` file exists
- SMB4 was closed when you saved changes
- Steam Cloud did not overwrite your local saves

---

### The tool warns about a missing save

That means `master.sav` references a save file that is not present in the selected folder.

You can either restore the missing `league-*.sav` file or unregister the missing entry.

---

### The tool warns about Steam Cloud

Steam Cloud appears to be enabled.

Back up your saves and consider disabling Steam Cloud temporarily while editing.

---

### The tool behaves strangely under Wine/Proton

Use the logs.

Click:

```text
Menu → Open logs
```

or manually check the log path shown by the tool.

When reporting an issue, include:

- Tool version
- OS/platform
- Whether you used the Windows or Linux build, and whether it ran through Wine, Proton or Protontricks
- Whether Steam Cloud was enabled
- What you were trying to do
- Relevant log contents

---

## Download

Choose your platform's ZIP from the [latest release](https://github.com/firstbaseman/smb4-league-import-tool/releases/latest). Extract it before launching the program. Each ZIP includes a standalone executable and `ReadMe.txt`.

| System | ZIP filename ends with | Run after extraction |
|---|---|---|
| Windows x64 | `-win-x64.zip` | `SMB4LeagueImportTool.exe` |
| Linux x64 and Steam Deck | `-linux-x64.zip` | `SMB4LeagueImportTool` |

Both builds carry their own copy of .NET, Avalonia, SQLite and Skia. That's why the executable is big. The app unpacks the native libraries it needs automatically when it starts. You don't need to install .NET.

---

## Building From Source

You need the .NET 10 SDK.

```text
dotnet run --project SMB4LeagueImportTool
dotnet test
```

Run `./publish.ps1` in PowerShell 7 to build both executables and package them with [ReadMe.txt](docs/README.txt). Release ZIPs go in `publish/`. The standalone executables remain in `publish/win-x64` and `publish/linux-x64`. To build just the executables, you can also publish directly with the .NET SDK.

```sh
dotnet publish SMB4LeagueImportTool -c Release -r win-x64 --self-contained true -o publish/win-x64
dotnet publish SMB4LeagueImportTool -c Release -r linux-x64 --self-contained true -o publish/linux-x64
```

The tool is built with [Avalonia](https://avaloniaui.net/). To keep settings and logs away from your normal ones while testing, set the environment variable `SMB4LIT_DATA_DIR` to another folder.

---

## License

Released under the MIT License.
See `LICENSE.txt` for details.

---

## Disclaimer

This is a community tool and is not affiliated with, endorsed by, or supported by Metalhead Software, Electronic Arts, or Super Mega Baseball 4. Use at your own risk, and always back up your saves.
