# Recycle Bin Cleaner

Finds and cleans the Recycle Bin folders that Windows hides from you, and shows how much space they are holding.

![Recycle Bin Cleaner in dark mode]

## The problem

Every drive has a hidden `$RECYCLE.BIN` folder. Inside it, each Windows user account gets its own subfolder named after its security ID (SID), for example `S-1-5-21-...-1001`. Only the folder that matches the user who is logged in is shown in File Explorer's Recycle Bin. Everything else sits there unseen:

- After reinstalling Windows, the new install has a new SID, so everything deleted before the reinstall stays in the old SID folder forever. Emptying the Recycle Bin does not touch it.
- A drive moved from another PC still carries that PC's SID folders.
- Deleted user profiles and other local accounts leave their folders behind.

File Explorer hides `$RECYCLE.BIN` completely, and emptying the Recycle Bin only ever cleans your own folder. Those leftovers can hold tens of gigabytes for years. Only an administrator can even read them.

Recycle Bin Cleaner lists every SID folder on every fixed and removable drive, tells you whether it is yours, another local account's, or an orphan from another Windows install, shows the deleted items inside (with their original path, size and deletion date), and can permanently delete a folder, a single item, or empty your own Recycle Bin on a given drive.

## Usage

1. Double-click `RecycleBinCleaner.exe`. Windows asks for administrator rights, which are needed to read the SID folders of other accounts and old installs.
2. It scans all fixed and removable drives and lists the bin folders it found, biggest first.
   - **What it is** tells you what each row is: `Orphan (hidden)`, `Other account (hidden)`, or `Yours (visible)`.
   - The Account column shows `You`, `Other account`, or `Unknown` — never a username.
   - The top line sums hidden folders and your own Recycle Bin, and says whether the app is running as administrator.
   - Press **F5** or click **Refresh** to rescan.
3. Click a folder to see its deleted items on the right: name, kind, real size on disk, deletion date, note, and original path.
   - A row noted `payload missing (was 15 GB)` is a leftover `$I` metadata stub whose file content is already gone. It takes a few hundred bytes; `was 15 GB` is only what the file used to weigh. Windows leaves many of these behind, so do not count them as freed space.
   - `no $I metadata` means the `$R` payload has no readable `$I` file, so the original name and date are unknown.
4. **Open folder in Explorer** opens your own bin folder in File Explorer. Windows does not let a normal Explorer window open other SIDs, so for those use **Browse contents**, a file tree inside the app.
5. **Delete selected item** removes one entry (its `$R` payload and `$I` metadata). **Delete hidden folder** removes a whole orphan or other-account folder; **Empty my Recycle Bin** clears your own bin on that drive and keeps the bin folder itself. Folder deletions list the three largest items and how many are left. Every delete asks for confirmation, the safe button is the default, and deletion is permanent.

## Safety

Deleting recycle-bin folders by hand is easy to get wrong. The app enforces these limits before any delete runs:

- Only paths of the exact form `X:\$RECYCLE.BIN\S-1-5-21-...` (a real user SID folder directly inside a drive's `$RECYCLE.BIN`) can be deleted. Drive roots, `$RECYCLE.BIN` itself, subfolders, system SIDs such as `S-1-5-18`, and any path with `..` are refused.
- Single-item deletion only accepts a direct child of that SID folder whose name starts with `$R` (payload) or `$I` (metadata), and the metadata file must match the selected entry.
- Junction and symlink points are removed as links; the app never follows them, so a link inside a deleted folder cannot drag outside files into the delete.
- Emptying your own bin keeps the folder and its `desktop.ini`, and that in-place mode refuses to run on any other SID.
- `$I` stubs whose data is already gone are shown at their real size (a few hundred bytes), not at the size recorded inside them.
- Nothing is deleted without a confirmation dialog that names the item, its size, and the drive.

The app cannot recover files. Once deleted, they are gone.

## Privacy

- The app runs entirely on your PC and makes no network requests.
- It does not display account names: the Account column shows `You`, `Other account`, or `Unknown`.
- It writes no files, settings, or logs. The only thing it changes is what you explicitly delete inside a Recycle Bin folder.

## Portability

- One file: `RecycleBinCleaner.exe`. No installer, no settings, no registry entries, no files written anywhere, no temporary extraction. It only deletes inside the recycle-bin folders you confirm.
- Built for .NET Framework 4.8, which ships with Windows 10 and 11, so it runs without installing anything.
- Copy it to any drive or PC; it scans every drive present.
- Dark theme by default, built with plain WinForms, no external dependencies.

## Limitations

- The exe is not code-signed, so Windows SmartScreen may warn the first time you run it. The release notes list the SHA-256 hash of the exe.
- Per-monitor DPI scaling is declared, but the layout is tuned for 100% scaling. On high-DPI screens text can look tight.
- Only SID folders are listed. The system folders `S-1-5-18` and similar are ignored by design.

## Build from source

Needs the .NET SDK (6 or newer):

```powershell
.\build.ps1
```

or

```powershell
dotnet build .\src\RecycleBinCleaner\RecycleBinCleaner.csproj -c Release
```

The exe lands in `src\RecycleBinCleaner\bin\Release\net48\RecycleBinCleaner.exe`. The first build downloads the .NET Framework 4.8 reference assemblies from NuGet (`Microsoft.NETFramework.ReferenceAssemblies`).

## How it works

- Scans `DriveInfo.GetDrives()` for fixed and removable drives with a `$RECYCLE.BIN` folder, and looks only at `S-1-5-21-...` subfolders.
- Maps SID folder names to local accounts using `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList`; anything not in that list is an orphan.
- Parses `$I` metadata files (version 1 and 2 layouts: version, size, FILETIME, UTF-16 original path) and pairs them with their `$R` payload to rebuild the original name, path, size and deletion time.
- Sizes are computed from the `$R` payload files on disk, skipping reparse points.
- Deletion clears read-only attributes, removes junction links without following them, and deletes through the guards in `Guard.cs` and `Deleter.cs`. For your own bin folder, the folder and its `desktop.ini` stay and only entries go, which is what emptying the Recycle Bin does.

## License

MIT, see `LICENSE`.
