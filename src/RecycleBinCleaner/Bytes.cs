using System;

namespace RecycleBinCleaner
{
    internal static class Bytes
    {
        public static string Fmt(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            double v = bytes;
            string[] u = { "KB", "MB", "GB", "TB" };
            int i = -1;
            do { v /= 1024; i++; } while (v >= 1024 && i < u.Length - 1);
            return v.ToString(v >= 100 ? "0" : "0.00") + " " + u[i];
        }
    }
}
