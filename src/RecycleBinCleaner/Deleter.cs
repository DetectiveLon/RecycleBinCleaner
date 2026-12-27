using System;
using System.IO;
using System.Security.Principal;

namespace RecycleBinCleaner
{
    internal static class Deleter
    {
        public static bool IsAdmin()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        private static void RequireAdmin()
        {
            if (!IsAdmin())
                throw new InvalidOperationException("Administrator rights are required to delete Recycle Bin data.");
        }

        public static void ClearReadOnly(string path)
        {
            try
            {
                var attr = File.GetAttributes(path);
                if ((attr & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(path, attr & ~FileAttributes.ReadOnly);
            }
            catch { }
        }

        /// <summary>
        /// Clears read-only flags under dir so it can be deleted, removing any junction or symlink
        /// in the first level instead of following it (so nothing outside the bin folder is touched).
        /// </summary>
        private static void PrepareTree(string dir)
        {
            FileSystemInfo[] kids;
            try { kids = new DirectoryInfo(dir).GetFileSystemInfos(); } catch { return; }
            foreach (var k in kids)
            {
                var d = k as DirectoryInfo;
                if (d != null && Guard.IsReparsePoint(d.FullName))
                {
                    try { Directory.Delete(d.FullName, false); } catch { }
                    continue;
                }
                ClearReadOnly(k.FullName);
                if (d != null) PrepareTree(d.FullName);
            }
        }

        public static void DeleteTree(string path)
        {
            if (Directory.Exists(path))
            {
                if (Guard.IsReparsePoint(path))
                {
                    // Remove the link itself, never its target.
                    Directory.Delete(path, false);
                    return;
                }
                PrepareTree(path);
                ClearReadOnly(path);
                Directory.Delete(path, true);
                return;
            }
            if (File.Exists(path))
            {
                ClearReadOnly(path);
                File.Delete(path);
            }
        }

        /// <summary>Permanently deletes one entry: its $R payload and its $I metadata. Both must be direct children of the SID folder.</summary>
        public static void DeleteItem(BinFolder folder, BinItem item)
        {
            RequireAdmin();
            Guard.RequireBinFolderPath(folder.Path);

            string meta = item.MetadataPath;
            string payload = item.PayloadPath;
            if (string.IsNullOrEmpty(meta) && string.IsNullOrEmpty(payload))
                throw new InvalidOperationException("Refused: there is nothing to delete.");

            if (!string.IsNullOrEmpty(meta))
            {
                Guard.RequireDirectChild(folder.Path, meta);
                var leaf = Path.GetFileName(meta);
                if (!leaf.StartsWith("$I", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Refused: unexpected metadata file name (" + leaf + ").");
                if (!string.Equals(leaf, item.EntryName, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Refused: metadata file does not match the entry.");
            }
            if (!string.IsNullOrEmpty(payload))
            {
                Guard.RequireDirectChild(folder.Path, payload);
                var leaf = Path.GetFileName(payload);
                if (!leaf.StartsWith("$R", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Refused: unexpected payload name (" + leaf + ").");
            }

            if (!string.IsNullOrEmpty(payload)) DeleteTree(payload);
            if (!string.IsNullOrEmpty(meta)) DeleteTree(meta);
        }

        /// <summary>
        /// Deletes a whole SID folder. For the current user's own folder the folder itself and its desktop.ini
        /// are kept and only the entries are removed, which is what emptying the Recycle Bin does.
        /// </summary>
        public static void DeleteFolder(BinFolder folder, bool keepFolder)
        {
            RequireAdmin();
            Guard.RequireBinFolderPath(folder.Path);
            if (!Directory.Exists(folder.Path)) return;
            if (Guard.IsReparsePoint(folder.Path))
                throw new InvalidOperationException("Refused: the bin folder is a junction or symlink.");

            if (keepFolder)
            {
                if (!string.Equals(folder.Sid, RecycleScanner.CurrentUserSid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Refused: only your own Recycle Bin folder can be emptied in place.");
                foreach (var e in Directory.EnumerateFileSystemEntries(folder.Path))
                {
                    var name = Path.GetFileName(e);
                    if (string.Equals(name, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    DeleteTree(e);
                }
            }
            else
            {
                DeleteTree(folder.Path);
            }
        }
    }
}
