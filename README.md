# BinScope

Finds and cleans the Recycle Bin folders that Windows hides from you, and shows how much space they are holding.

## The problem

Every drive has a hidden `$RECYCLE.BIN` folder. Inside it, each Windows user account gets its own subfolder named after its security ID (SID), for example `S-1-5-21-...-1001`. Only the folder that matches the user who is logged in is shown in File Explorer's Recycle Bin. Everything else sits there unseen:

- After reinstalling Windows, the new install has a new SID, so everything deleted before the reinstall stays in the old SID folder forever. Emptying the Recycle Bin does not touch it.
- A drive moved from another PC still carries that PC's SID folders.
- Deleted user profiles leave their folder behind.

File Explorer hides `$RECYCLE.BIN` completely, and emptying the Recycle Bin only ever cleans your own folder, so these leftovers can hold tens of gigabytes indefinitely. Only an administrator can even read them.

BinScope lists every SID folder on every fixed and removable drive, tells you whether it is yours, another local account's, or an orphan from another Windows install, shows the deleted items inside (with their original path, size and deletion date), and can permanently delete a folder, an item, or empty your own Recycle Bin on a given drive.

## Usage

1. Double-click `BinScope.exe`. It asks for administrator rights (needed to read other SID folders).
2. It scans all fixed and removable drives and lists the bin folders found.
   - **Status** tells you what each folder is: `Orphan (hidden from everyone)`, `Another account on this PC (hidden from you)`, or `Your Recycle Bin (visible in Explorer)`.
   - The top line sums hidden folders and your own Recycle Bin.
3. Click a folder to see its deleted items on the right (name, kind, size, deletion date, note, original path).
   - Sizes are real bytes on disk. A row noted `payload missing (was 15 GB)` is a leftover `$I` metadata stub whose file content is already gone: it takes a few hundred bytes, and `was 15 GB` is only what the file used to weigh. Windows can leave many of these behind (this PC had 243 in C:'s bin), so ignore the claimed size.
   - `no $I metadata` means the `$R` payload has no readable `$I` file, so the original name and date are unknown.
4. **Open folder in Explorer** opens the folder itself (works for your own bin; Windows may refuse access for other SIDs).
5. **Browse contents** opens a simple file tree of a deleted folder, so you can look through an orphaned install without Explorer.
6. **Delete selected item** removes one entry (`$R` + `$I` pair). **Delete this hidden folder** / **Empty my Recycle Bin here** removes the whole thing. Both ask for confirmation and are permanent.

Nothing is deleted until you confirm, and BinScope only acts inside `X:\$RECYCLE.BIN\S-1-...` folders.

## Portability

- One file: `BinScope.exe`. No installer, no settings, no registry entries, no files written anywhere, no temporary extraction. It reads and writes nothing except the recycle-bin folders you delete.
- Targets .NET Framework 4.8, which ships with Windows 10 and 11, so it runs without installing anything.
- Put it on any drive; it scans every drive present.

## Build from source

Needs the .NET SDK (6 or newer):

```powershell
.\build.ps1
```

or

```powershell
dotnet build .\src\BinScope\BinScope.csproj -c Release
```

The exe lands in `src\BinScope\bin\Release\net48\BinScope.exe`. The first build downloads the .NET Framework 4.8 reference assemblies from NuGet (`Microsoft.NETFramework.ReferenceAssemblies`).

## How it works

- Scans `DriveInfo.GetDrives()` for fixed and removable drives with a `$RECYCLE.BIN` folder.
- Maps SID folder names to local accounts using `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList`; anything not in that list is an orphan.
- Parses `$I` metadata files (version 1 and 2 layouts: version, size, FILETIME, UTF-16 original path) and pairs them with their `$R` payload to rebuild the original name, path, size and deletion time.
- Sizes are computed from the `$R` files on disk.
- Deletion clears read-only attributes, then deletes the files/folder. For your own bin folder, the folder and its `desktop.ini` stay and only entries go, which is exactly what emptying the Recycle Bin does.

## License

MIT, see `LICENSE`.
