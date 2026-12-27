using System;
using System.Collections.Generic;

namespace RecycleBinCleaner
{
    /// <summary>One deleted entry inside a Recycle Bin folder, rebuilt from its $I metadata file and $R payload.</summary>
    internal sealed class BinItem
    {
        public string EntryName = "";      // $I... or $R... file name on disk
        public string Name = "";           // original file name
        public string OriginalPath = "";   // full original path (empty when no metadata)
        public string Kind = "";           // File, Folder, ?
        public long Size;
        public DateTime? DeletedAt;
        public string Note = "";           // "payload missing (was ...)", "no $I metadata"
        public string PayloadPath;         // $R path when present
        public string MetadataPath;        // $I path when present
        public bool HasPayload;
    }

    /// <summary>One SID folder under X:\$RECYCLE.BIN.</summary>
    internal sealed class BinFolder
    {
        public string Drive = "";
        public string Sid = "";
        public string Path = "";
        public string Account = "";
        public string Visibility = "";
        public bool IsCurrentUser;
        public bool IsKnownAccount;
        public long TotalBytes;
        public DateTime LastChange;
        public string Error = "";
        public List<BinItem> Items = new List<BinItem>();
    }

    internal sealed class MetaInfo
    {
        public long Size;
        public DateTime? DeletedAt;
        public string OriginalPath = "";
    }
}
