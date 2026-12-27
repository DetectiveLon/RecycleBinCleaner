using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace RecycleBinCleaner
{
    internal static class RecycleScanner
    {
        public static string CurrentUserSid { get; private set; }

        static RecycleScanner()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    CurrentUserSid = id.User != null ? id.User.Value : "";
            }
            catch
            {
                CurrentUserSid = "";
            }
        }

        /// <summary>SID -> profile folder name for every local account that has a profile on this PC.</summary>
        public static Dictionary<string, string> LocalAccounts()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"))
                {
                    if (key == null) return map;
                    foreach (var name in key.GetSubKeyNames())
                    {
                        if (!Guard.IsUserSid(name)) continue;
                        using (var sub = key.OpenSubKey(name))
                        {
                            var path = sub != null ? sub.GetValue("ProfileImagePath") as string : null;
                            if (string.IsNullOrEmpty(path)) continue;
                            map[name] = System.IO.Path.GetFileName(path.TrimEnd('\\'));
                        }
                    }
                }
            }
            catch { }
            return map;
        }

        public static List<BinFolder> ScanAll()
        {
            var accounts = LocalAccounts();
            var result = new List<BinFolder>();
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); } catch { return result; }

            foreach (var drive in drives)
            {
                try
                {
                    if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) continue;
                    if (!drive.IsReady) continue;

                    var bin = System.IO.Path.Combine(drive.RootDirectory.FullName, "$RECYCLE.BIN");
                    var binDir = new DirectoryInfo(bin);
                    if (!binDir.Exists) continue;

                    DirectoryInfo[] sids;
                    try { sids = binDir.GetDirectories(); } catch { continue; }

                    foreach (var sidDir in sids)
                    {
                        var sid = sidDir.Name;
                        // Only real user SID folders (S-1-5-21-...). System SIDs such as S-1-5-18 are never shown or touched.
                        if (!Guard.IsUserSid(sid)) continue;
                        if (!Guard.IsBinFolderPath(sidDir.FullName)) continue;

                        var f = new BinFolder
                        {
                            Drive = drive.Name.TrimEnd('\\'),
                            Sid = sid,
                            Path = sidDir.FullName,
                            LastChange = sidDir.LastWriteTime
                        };

                        string accountName;
                        f.IsCurrentUser = string.Equals(sid, CurrentUserSid, StringComparison.OrdinalIgnoreCase);
                        if (f.IsCurrentUser)
                        {
                            f.IsKnownAccount = true;
                            if (!accounts.TryGetValue(sid, out accountName)) accountName = Environment.UserName;
                            f.Account = accountName + " (you)";
                            f.Visibility = "Your Recycle Bin (visible in Explorer)";
                        }
                        else if (accounts.TryGetValue(sid, out accountName))
                        {
                            f.IsKnownAccount = true;
                            f.Account = accountName;
                            f.Visibility = "Another account on this PC (hidden from you)";
                        }
                        else
                        {
                            f.Account = "unknown";
                            f.Visibility = "Orphan (hidden from everyone)";
                        }

                        try { Analyze(f); }
                        catch (Exception ex) { f.Error = ex.GetType().Name + ": " + ex.Message; }

                        // Empty SID folders (just a desktop.ini) are noise.
                        if (f.Items.Count == 0 && f.Error.Length == 0) continue;
                        result.Add(f);
                    }
                }
                catch { }
            }
            return result;
        }

        private static void Analyze(BinFolder f)
        {
            var dir = new DirectoryInfo(f.Path);
            var entries = new List<FileSystemInfo>();
            entries.AddRange(dir.GetFiles());
            entries.AddRange(dir.GetDirectories());

            var paired = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var e in entries)
            {
                if (e is DirectoryInfo) continue;
                if (!e.Name.StartsWith("$I", StringComparison.OrdinalIgnoreCase)) continue;

                var meta = Meta.Parse(e.FullName);
                if (meta == null) continue;

                var rPath = System.IO.Path.Combine(f.Path, "$R" + e.Name.Substring(2));
                FileSystemInfo rInfo = null;
                foreach (var x in entries)
                {
                    if (string.Equals(x.FullName, rPath, StringComparison.OrdinalIgnoreCase)) { rInfo = x; break; }
                }

                var item = new BinItem
                {
                    EntryName = e.Name,
                    MetadataPath = e.FullName,
                    OriginalPath = meta.OriginalPath,
                    Name = Leaf(meta.OriginalPath),
                    DeletedAt = meta.DeletedAt
                };

                if (rInfo != null)
                {
                    paired.Add(rInfo.FullName);
                    item.HasPayload = true;
                    item.PayloadPath = rInfo.FullName;
                    var rDir = rInfo as DirectoryInfo;
                    if (rDir != null)
                    {
                        item.Kind = "Folder";
                        item.Size = SizeOf(rDir);
                    }
                    else
                    {
                        item.Kind = "File";
                        item.Size = ((FileInfo)rInfo).Length;
                    }
                }
                else
                {
                    // Only the tiny $I stub is left on disk. The size recorded inside it is
                    // the size of the deleted file, not space that is still used.
                    item.Kind = "?";
                    item.Size = ((FileInfo)e).Length;
                    item.Note = "payload missing (was " + Bytes.Fmt(meta.Size) + ")";
                }

                f.Items.Add(item);
                f.TotalBytes += item.Size;
            }

            // $R payloads without a $I metadata file (or whose $I is unreadable).
            foreach (var e in entries)
            {
                if (!e.Name.StartsWith("$R", StringComparison.OrdinalIgnoreCase)) continue;
                if (paired.Contains(e.FullName)) continue;

                var item = new BinItem
                {
                    EntryName = e.Name,
                    Name = e.Name,
                    PayloadPath = e.FullName,
                    HasPayload = true,
                    Note = "no $I metadata"
                };
                var d = e as DirectoryInfo;
                if (d != null)
                {
                    item.Kind = "Folder";
                    item.Size = SizeOf(d);
                }
                else
                {
                    item.Kind = "File";
                    item.Size = ((FileInfo)e).Length;
                }
                f.Items.Add(item);
                f.TotalBytes += item.Size;
            }

            f.Items.Sort((a, b) => b.Size.CompareTo(a.Size));
        }

        private static long SizeOf(DirectoryInfo root)
        {
            long total = 0;
            var stack = new Stack<DirectoryInfo>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var cur = stack.Pop();
                try
                {
                    foreach (var fi in cur.GetFiles()) total += fi.Length;
                }
                catch { }
                try
                {
                    foreach (var sub in cur.GetDirectories())
                    {
                        try
                        {
                            // Never walk through junctions or symlinks.
                            if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        }
                        catch { continue; }
                        stack.Push(sub);
                    }
                }
                catch { }
            }
            return total;
        }

        private static string Leaf(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            var t = p.TrimEnd('\\');
            var i = t.LastIndexOf('\\');
            return i >= 0 && i < t.Length - 1 ? t.Substring(i + 1) : t;
        }
    }

    internal static class Meta
    {
        /// <summary>Parses a $I metadata file. Returns null if it is not a valid $I file.</summary>
        public static MetaInfo Parse(string iPath)
        {
            byte[] b;
            try { b = File.ReadAllBytes(iPath); } catch { return null; }
            if (b.Length < 26) return null;

            long version = BitConverter.ToInt64(b, 0);
            if (version != 1 && version != 2) return null;

            long size = BitConverter.ToInt64(b, 8);
            long ft = BitConverter.ToInt64(b, 16);
            DateTime? deleted = null;
            try { deleted = DateTime.FromFileTimeUtc(ft).ToLocalTime(); } catch { }

            string original;
            if (version == 2 && b.Length >= 28)
            {
                int chars = BitConverter.ToInt32(b, 24);
                int avail = b.Length - 28;
                int bytes = Math.Max(0, Math.Min(chars * 2, avail));
                original = Encoding.Unicode.GetString(b, 28, bytes).TrimEnd('\0');
            }
            else
            {
                original = Encoding.Unicode.GetString(b, 24, b.Length - 24).TrimEnd('\0');
            }

            if (original.Length == 0) return null;
            return new MetaInfo { Size = size, DeletedAt = deleted, OriginalPath = original };
        }
    }
}
