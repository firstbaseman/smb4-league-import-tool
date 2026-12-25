SUPER MEGA BASEBALL 4 LEAGUE IMPORT TOOL
Avalonia | Version 0.21A (December 25, 2026)
Developed by Ari

WHERE'S MY LEAGUE?

You download somebody's league, copy the file into your saves folder,
fire up SMB4 and... nothing. You can see the file. Why can't the game?

SMB4 keeps a list of the leagues and franchises it loads in master.sav.
Copying the file gets it onto your drive. You still have to get it on
that list. That's what the League Import Tool (LIT) does.

LIT changes the list. It leaves your rosters, uniforms, stats and
franchise progress alone.

GETTING STARTED

Windows x64
  Run SMB4LeagueImportTool.exe.

Linux x64 and Steam Deck (experimental)
  Run SMB4LeagueImportTool in Desktop Mode.
  If needed, open a terminal in that folder and run
  chmod +x SMB4LeagueImportTool

Both builds include .NET. The executable is big because the stuff that
used to sit next to it now travels with it. It unpacks the native
libraries automatically. You can move the program by itself.

BEFORE YOU TOUCH YOUR SAVES

Close SMB4 completely. Sitting at the main menu still counts.
Let Steam finish syncing. Copy your whole saves folder somewhere safe.

LIT backs up master.sav. That's one file. If you overwrite a franchise
you've spent six seasons building, that backup won't bring it back.

The Linux build hasn't been tested on Linux or a Steam Deck yet. Use a
copy of your saves. Don't rely on LIT to catch SMB4 running under Proton.

HOW TO REGISTER A LEAGUE

1. Find the folder with master.sav. The usual locations are

   Windows
   %LOCALAPPDATA%\Metalhead\Super Mega Baseball 4\<SteamID64>

   Linux / Steam Deck (default Steam library)
   ~/.local/share/Steam/steamapps/compatdata/1487210/pfx/drive_c/users/steamuser/AppData/Local/Metalhead/Super Mega Baseball 4/<SteamID64>

   Look for your Steam account number in place of <SteamID64>.
   If you're importing a league, put its league-*.sav file alongside
   master.sav. Stop if you're asked to replace an existing file.

2. Click Change folder… and choose that folder.
3. Click Load saves.
4. Find your league and check Registered. Say five entries were checked
   when you started. If you add one league, you should now have six.
5. Click Review changes. Check the before and after counts. If they look
   right, click Yes. Wait for the status bar to confirm the save and
   the timestamped master.sav backup.
6. Close LIT, launch SMB4 and look for your league.

Changed your mind? Uncheck Registered and save again. The league drops
off the list. The save stays on disk.

To share a save, select its row and click Export save. Pick a new
destination. Never overwrite master.sav with an exported league.

If a filename doesn't match the ID inside the save, LIT asks before it
repairs the name. If a save is missing, check the folder and your backup
before changing the list. Open Logs shows you what happened.

WHAT CHANGED FROM 0.20 TO 0.21A?

- The Windows Forms interface was rebuilt in Avalonia. Same registration checkboxes,
  with light and dark themes that follow your system.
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
