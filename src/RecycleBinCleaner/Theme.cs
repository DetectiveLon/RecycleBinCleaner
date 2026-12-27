using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RecycleBinCleaner
{
    internal static class Theme
    {
        public static readonly Color Window = Color.FromArgb(28, 30, 34);
        public static readonly Color Surface = Color.FromArgb(36, 39, 45);
        public static readonly Color SurfaceAlt = Color.FromArgb(50, 54, 62);
        public static readonly Color Border = Color.FromArgb(66, 72, 82);
        public static readonly Color Text = Color.FromArgb(232, 234, 237);
        public static readonly Color Muted = Color.FromArgb(154, 160, 170);
        public static readonly Color Accent = Color.FromArgb(46, 125, 209);
        public static readonly Color AccentHover = Color.FromArgb(64, 144, 231);
        public static readonly Color Danger = Color.FromArgb(160, 62, 62);
        public static readonly Color DangerBorder = Color.FromArgb(140, 74, 74);
        public static readonly Color Selection = Color.FromArgb(38, 79, 120);
        public static readonly Color GridLine = Color.FromArgb(50, 54, 62);
        public static readonly Color DisabledText = Color.FromArgb(108, 114, 124);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string subAppName, string subIdList);

        /// <summary>Asks DWM for a dark title bar (Windows 10 20H1+ and Windows 11). Safe no-op elsewhere.</summary>
        public static void DarkenTitleBar(Form form)
        {
            form.HandleCreated += delegate
            {
                int on = 1;
                try { DwmSetWindowAttribute(form.Handle, 20, ref on, 4); } catch { }
                try { DwmSetWindowAttribute(form.Handle, 19, ref on, 4); } catch { }
            };
        }

        public static void StyleGrid(DataGridView g)
        {
            g.BackgroundColor = Window;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.GridColor = GridLine;
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Surface,
                ForeColor = Muted,
                SelectionBackColor = Surface,
                SelectionForeColor = Muted,
                Font = new Font("Segoe UI", 9F),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(2, 0, 2, 0)
            };
            g.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Window,
                ForeColor = Text,
                SelectionBackColor = Selection,
                SelectionForeColor = Color.White,
                Font = new Font("Segoe UI", 9F),
                Padding = new Padding(2, 0, 2, 0)
            };
            g.RowTemplate.Height = 25;
            g.ColumnHeadersHeight = 28;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.AutoGenerateColumns = false;
            g.AllowUserToResizeColumns = true;
            g.StandardTab = true;
        }

        public static void StyleTree(TreeView t)
        {
            t.BackColor = Window;
            t.ForeColor = Text;
            t.BorderStyle = BorderStyle.None;
            t.LineColor = GridLine;
            t.HideSelection = false;
            t.ShowLines = false;
            t.ShowRootLines = false;
            t.ShowPlusMinus = true;
            t.Indent = 18;
            t.ItemHeight = 24;
            t.HandleCreated += delegate
            {
                try { SetWindowTheme(t.Handle, "DarkMode_Explorer", null); } catch { }
            };
        }
    }
}
