using System;
using System.IO;
using System.Text.RegularExpressions;

namespace RecycleBinCleaner
{
    /// <summary>
    /// Hard safety limits for deletion. Every delete path must pass through here before anything is removed,
    /// so the tool can only ever touch SID folders that live directly inside a drive's $RECYCLE.BIN.
    /// </summary>
    internal static class Guard
    {
        // User SIDs look like S-1-5-21-<machine>-<domain>-<user>-<rid>.
        private static readonly Regex UserSid = new Regex(@"^S-1-5-21(-\d+){4}$", RegexOptions.Compiled);

        public static bool IsUserSid(string sid)
        {
            return !string.IsNullOrEmpty(sid) && UserSid.IsMatch(sid);
        }

        /// <summary>
        /// True only when the path is exactly X:\$RECYCLE.BIN\S-1-5-21-... (a drive root, the hidden
        /// $RECYCLE.BIN folder, and one user SID folder, with nothing else).
        /// </summary>
        public static bool IsBinFolderPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string full;
            try { full = Path.GetFullPath(path).TrimEnd('\\'); } catch { return false; }

            string root = Path.GetPathRoot(full);
            if (root == null || root.Length != 3 || !char.IsLetter(root[0]) || root[1] != ':' || root[2] != '\\') return false;

            string rest = full.Substring(root.Length);
            var parts = rest.Split('\\');
            if (parts.Length != 2) return false;
            if (!string.Equals(parts[0], "$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase)) return false;
            return IsUserSid(parts[1]);
        }

        /// <summary>Throws unless the path is a valid bin folder path.</summary>
        public static void RequireBinFolderPath(string path)
        {
            if (!IsBinFolderPath(path))
                throw new InvalidOperationException("Refused: this is not a $RECYCLE.BIN SID folder, so it will not be touched.\r\n" + path);
        }

        /// <summary>Throws unless childPath is a direct child of parentFolder (no traversal, no deeper nesting).</summary>
        public static void RequireDirectChild(string parentFolder, string childPath)
        {
            string parent = Path.GetFullPath(parentFolder).TrimEnd('\\');
            string child;
            try { child = Path.GetFullPath(childPath).TrimEnd('\\'); } catch { throw new InvalidOperationException("Refused: bad path " + childPath); }
            string childParent = Path.GetDirectoryName(child);
            if (!string.Equals(childParent, parent, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refused: item is not directly inside " + parent);
        }

        /// <summary>Throws unless the path or any part of it is a reparse point (junction / symlink).</summary>
        public static bool IsReparsePoint(string path)
        {
            try
            {
                var attr = File.GetAttributes(path);
                return (attr & FileAttributes.ReparsePoint) != 0;
            }
            catch { return false; }
        }
    }
}
