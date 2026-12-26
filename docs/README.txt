SUPER MEGA BASEBALL 4 LEAGUE IMPORT TOOL
Avalonia | Version 0.21A (December 24, 2026)
Developed by Ari

WHERE'S MY LEAGUE?

You download somebody's league, copy the file into your saves folder,
fire up SMB4 and... nothing. You can see the file. Why can't the game?

SMB4 keeps a list of the leagues and franchises it loads in master.sav.
Copying the file gets it onto your drive. You still have to get it on
that list. That's what the League Import Tool (LIT) does.

LIT changes the list. It leaves your rosters, uniforms, stats and
franchise progress alone.

GETTING STARTED WITH v0.21

Extract the ZIP before you run the tool. Each download contains this
ReadMe.txt and one program. You can extract it to any convenient folder
outside your SMB4 saves. No installer or separate .NET download is needed.

Windows x64 (SMB4-League-Import-Tool-v0.21-win-x64.zip)
  Right-click the ZIP, choose Extract All, then open the extracted
  folder and double-click SMB4LeagueImportTool.exe.

Linux x64 and Steam Deck (SMB4-League-Import-Tool-v0.21-linux-x64.zip)
  On Steam Deck, switch to Desktop Mode. Extract the ZIP and launch
  SMB4LeagueImportTool. This experimental Linux build runs natively,
  even if you play SMB4 through Proton. If the file won't launch, open
  a terminal in the extracted folder and run these two commands.

    chmod +x SMB4LeagueImportTool
    ./SMB4LeagueImportTool

BEFORE YOU TOUCH YOUR SAVES

Close SMB4 completely. Sitting at the main menu still counts.
Let Steam finish syncing. Copy your whole saves folder somewhere safe.
Steam Cloud can overwrite local changes. If you temporarily disable it,
verify your leagues in the game before turning it back on.

LIT backs up master.sav. That's one file. If you overwrite a franchise
you've spent six seasons building, that backup won't bring it back.

Loading, registration and backups worked with sample saves in Ubuntu
under WSL. I haven't tested this on a Steam Deck yet. Use a
copy of your saves. Don't rely on LIT to catch SMB4 running under Proton.

HOW TO REGISTER A LEAGUE

1. Find the folder with master.sav. The usual locations are

   Windows
   %LOCALAPPDATA%\Metalhead\Super Mega Baseball 4\<SteamID64>

   Linux / Steam Deck (default Steam library)
   ~/.local/share/Steam/steamapps/compatdata/1487210/pfx/drive_c/users/steamuser/AppData/Local/Metalhead/Super Mega Baseball 4/<SteamID64>

   Look for your Steam account number in place of <SteamID64>.
   On Linux, Ctrl+H usually reveals hidden folders such as .local.
   If you're importing a league, put its league-*.sav file alongside
   master.sav. Stop if you're asked to replace an existing file.

2. Click Choose saves folder and choose that folder. LIT loads it
   automatically and remembers it next time.
3. Search by name, type, GUID or filename. Check Registered next to
   your league. Unchecking a league leaves the file on disk.
4. Open Pending changes to see every edit. Go back to All saves and
   your search is still there. Use Undo for one row or Discard all.
5. Click Review changes. Check the names and counts. If they look
   right, click Save changes. Wait for the backup confirmation.
6. Close LIT, launch SMB4 and look for your league.

EXPORTING A SAVE

Select a row. Open Details if the panel is closed. Click File actions,
then Export selected save. Choose a new destination. LIT blocks exports
to master.sav. Other files can still be replaced.

FILENAME REPAIR AND TROUBLESHOOTING

If the filename doesn't match the GUID inside the save, review the
proposed renames before approving them. Choose Skip repair if you're unsure.

Missing save? Check that the matching league-*.sav file is beside
master.sav. Look in your backup before changing the registration list.

Changes disappeared? Check the selected Steam account and folder, then
check whether Steam Cloud restored an older copy.

To report a problem, click Menu and choose Open logs.
Include your operating system, the steps you took, whether Steam Cloud
was enabled and relevant log lines. Remove private paths before posting.

WHAT CHANGED FROM 0.20 TO 0.21A?

- The interface was rebuilt in Avalonia for Windows and Linux. The
  familiar registration checkboxes remain. Light and dark themes
  follow your system. GUIDs and filenames use Cascadia Mono in Details.
- Search by name or GUID, filter pending changes, undo individual edits
  and review the full list before saving to master.sav.
- Windows and native Linux x64 each get a single executable. No separate
  .NET install. The Linux build is still experimental.
- Sorting the list no longer changes the order written to master.sav.
  Default leagues stay first.
- One corrupt save used to stop the whole load. Now that row says
  "(failed to open)" and you can see the rest of your saves.
- Switch folders and the old rows clear out. A failed load no longer
  leaves you staring at "Loading...".
- Rows without a usable ID have their checkboxes locked.
- LIT remembers your last folder in settings.json and checks for your
  old Windows settings the first time you run it.
- Tab follows the buttons in order. Screen readers can announce the
  league name, type and registration status.
- Updated SQLite and fixed issues with Wine log paths and Steam detection.
  This Windows build hasn't been tested under Wine or Proton.

SCREENSHOTS AND SUPPORT

https://github.com/firstbaseman/smb4-league-import-tool#quick-tutorial
https://github.com/firstbaseman/smb4-league-import-tool/issues

This is an independent community tool. Back up your saves.

MIT License

Copyright (c) 2026 Ariel Rivera

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
