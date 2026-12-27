using System;
using System.IO;

namespace BinScope
{
    internal static class Deleter
    {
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

        private static void ClearTree(string dir)
        {
            FileSystemInfo[] kids;
            try { kids = new DirectoryInfo(dir).GetFileSystemInfos(); } catch { return; }
            foreach (var k in kids)
            {
                ClearReadOnly(k.FullName);
                var d = k as DirectoryInfo;
                if (d != null) ClearTree(d.FullName);
            }
        }

        public static void DeleteTree(string path)
        {
            if (Directory.Exists(path))
            {
                ClearTree(path);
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

        /// <summary>Permanently deletes one entry: its $R payload and its $I metadata.</summary>
        public static void DeleteItem(BinItem item)
        {
            if (!string.IsNullOrEmpty(item.PayloadPath)) DeleteTree(item.PayloadPath);
            if (!string.IsNullOrEmpty(item.MetadataPath)) DeleteTree(item.MetadataPath);
        }

        /// <summary>
        /// Deletes a whole SID folder. For the current user's own folder the folder itself and its desktop.ini
        /// are kept and only the entries are removed, which is what emptying the Recycle Bin does.
        /// </summary>
        public static void DeleteFolder(BinFolder folder, bool keepFolder)
        {
            if (keepFolder)
            {
                foreach (var e in Directory.EnumerateFileSystemEntries(folder.Path))
                {
                    var name = System.IO.Path.GetFileName(e);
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
