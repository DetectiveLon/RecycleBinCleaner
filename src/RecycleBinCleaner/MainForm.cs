using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RecycleBinCleaner
{
    internal sealed class MainForm : Form
    {
        private readonly Panel _top = new Panel();
        private readonly Label _title = new Label();
        private readonly Label _summary = new Label();
        private readonly DarkButton _refresh = new DarkButton(true, false);
        private readonly DarkGrid _folders = new DarkGrid();
        private readonly DarkGrid _items = new DarkGrid();
        private readonly Label _info = new Label();
        private readonly DarkButton _open = new DarkButton();
        private readonly DarkButton _browse = new DarkButton();
        private readonly DarkButton _deleteFolder = new DarkButton(false, true);
        private readonly DarkButton _deleteItem = new DarkButton(false, true);

        private List<BinFolder> _data = new List<BinFolder>();
        private bool _busy;
        private bool _populating;

        public MainForm()
        {
            Text = "Recycle Bin Cleaner";
            Font = new Font("Segoe UI", 9F);
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(1000, 580);
            Size = new Size(1280, 740);
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Theme.DarkenTitleBar(this);

            // ---------- top bar ----------
            _top.Dock = DockStyle.Top;
            _top.Height = 68;
            _top.BackColor = Theme.Surface;
            _top.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, 0, _top.Height - 1, _top.Width, _top.Height - 1);
            };

            _title.Text = "Recycle Bin Cleaner";
            _title.Font = new Font("Segoe UI Semibold", 14F);
            _title.ForeColor = Theme.Text;
            _title.AutoSize = true;
            _title.Location = new Point(18, 9);

            _summary.Text = "Scanning drives...";
            _summary.ForeColor = Theme.Muted;
            _summary.AutoSize = true;
            _summary.Location = new Point(20, 41);

            _refresh.Text = "Refresh";
            _refresh.AutoSize = false;
            _refresh.Size = new Size(96, 30);
            _refresh.Location = new Point(_top.Width - 112, 19);
            _refresh.Click += async (s, e) => await ScanAsync();

            _top.Controls.Add(_title);
            _top.Controls.Add(_summary);
            _top.Controls.Add(_refresh);
            _top.Resize += (s, e) => { _refresh.Location = new Point(_top.ClientSize.Width - _refresh.Width - 16, 19); };

            // ---------- left: bin folders ----------
            Theme.StyleGrid(_folders);
            _folders.Dock = DockStyle.Fill;
            _folders.Columns.Add(Col("drive", "Drive", 44, false, false));
            _folders.Columns.Add(Col("account", "Account", 96, false, false));
            _folders.Columns.Add(Col("status", "What it is", 150, false, true));
            _folders.Columns.Add(Col("size", "Size", 78, true, false));
            _folders.Columns.Add(Col("items", "Items", 44, true, false));
            _folders.Columns.Add(Col("changed", "Last change", 108, false, false));
            _folders.SelectionChanged += (s, e) => { if (!_populating) ShowSelectedFolder(); };

            // ---------- right: details ----------
            var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Window };

            _info.Dock = DockStyle.Top;
            _info.Height = 100;
            _info.Padding = new Padding(12, 8, 12, 4);
            _info.BackColor = Theme.Window;
            _info.ForeColor = Theme.Text;

            var folderButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(8, 4, 8, 4),
                BackColor = Theme.Window,
                WrapContents = false
            };
            _open.Text = "Open folder in Explorer";
            _open.AutoSize = false;
            _open.Size = new Size(164, 30);
            _open.Click += (s, e) => OpenInExplorer();
            _browse.Text = "Browse contents";
            _browse.AutoSize = false;
            _browse.Size = new Size(126, 30);
            _browse.Click += (s, e) => BrowseContents();
            folderButtons.Controls.Add(_open);
            folderButtons.Controls.Add(_browse);

            Theme.StyleGrid(_items);
            _items.Dock = DockStyle.Fill;
            _items.Columns.Add(Col("name", "Name", 124, false, false));
            _items.Columns.Add(Col("kind", "Kind", 46, false, false));
            _items.Columns.Add(Col("size", "Size", 74, true, false));
            _items.Columns.Add(Col("deleted", "Deleted", 106, false, false));
            _items.Columns.Add(Col("note", "Note", 160, false, false));
            _items.Columns.Add(Col("path", "Original path", 200, false, true));
            _items.SelectionChanged += (s, e) => { if (!_populating) UpdateItemButtons(); };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8, 7, 8, 7),
                BackColor = Theme.Window,
                WrapContents = false
            };
            _deleteFolder.Text = "Delete selected folder";
            _deleteFolder.AutoSize = false;
            _deleteFolder.Size = new Size(184, 32);
            _deleteFolder.Click += async (s, e) => await DeleteFolderAsync();
            _deleteItem.Text = "Delete selected item";
            _deleteItem.AutoSize = false;
            _deleteItem.Size = new Size(174, 32);
            _deleteItem.Click += async (s, e) => await DeleteItemAsync();
            bottom.Controls.Add(_deleteFolder);
            bottom.Controls.Add(_deleteItem);

            // Last added is docked first; the fill control is added first.
            right.Controls.Add(_items);
            right.Controls.Add(folderButtons);
            right.Controls.Add(_info);
            right.Controls.Add(bottom);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1,
                BackColor = Theme.Border
            };
            split.Panel1.BackColor = Theme.Window;
            split.Panel2.BackColor = Theme.Window;
            split.Panel1.Controls.Add(_folders);
            split.Panel2.Controls.Add(right);

            Controls.Add(split);
            Controls.Add(_top);

            Load += (s, e) =>
            {
                // Fit smaller screens (1366x768 laptops) instead of hanging off the bottom edge.
                var wa = Screen.FromControl(this).WorkingArea;
                int w = Math.Min(Width, wa.Width - 20);
                int h = Math.Min(Height, wa.Height - 20);
                Size = new Size(Math.Max(MinimumSize.Width, w), Math.Max(MinimumSize.Height, h));
                Location = new Point(wa.Left + Math.Max(0, (wa.Width - Width) / 2), wa.Top + Math.Max(0, (wa.Height - Height) / 2));
                try
                {
                    int total = split.Width;
                    int sw = split.SplitterWidth;
                    int min1 = 420, min2 = 460;
                    if (total < min1 + min2 + sw) { min1 = 0; min2 = 0; }
                    int want = (int)(total * 0.46);
                    int d = Math.Min(total - min2 - sw, Math.Min(600, Math.Max(min1, want)));
                    split.SplitterDistance = Math.Max(1, d);
                    split.Panel1MinSize = min1;
                    split.Panel2MinSize = min2;
                }
                catch { }
            };
            KeyPreview = true;
            KeyDown += async (s, e) =>
            {
                if (e.KeyCode == Keys.F5)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    await ScanAsync();
                }
            };
            Shown += async (s, e) => await ScanAsync();
        }

        private static DataGridViewTextBoxColumn Col(string name, string header, int width, bool right, bool fill)
        {
            var c = new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                MinimumWidth = 30,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true,
                AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None
            };
            if (right)
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            else
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            }
            return c;
        }

        private static string Fmt(long bytes)
        {
            return Bytes.Fmt(bytes);
        }

        private static string AccountLabel(BinFolder f)
        {
            if (f.IsCurrentUser) return "You";
            if (f.IsKnownAccount) return "Other account";
            return "Unknown";
        }

        // ---------- scan ----------

        private async Task ScanAsync()
        {
            if (_busy) return;
            SetBusy(true, "Scanning drives...");

            List<BinFolder> data = null;
            string error = null;
            await Task.Run(() =>
            {
                try { data = RecycleScanner.ScanAll(); }
                catch (Exception ex) { error = ex.Message; }
            });

            SetBusy(false, null);
            if (error != null)
            {
                _summary.Text = "Scan failed: " + error;
                return;
            }
            if (data != null)
            {
                // Hidden orphan folders first, then the current user's bins.
                _data = data.OrderBy(f => f.IsCurrentUser ? 1 : 0)
                            .ThenBy(f => f.Drive)
                            .ThenByDescending(f => f.TotalBytes)
                            .ToList();
                PopulateFolders();
            }
            UpdateSummary();
        }

        private void SetBusy(bool busy, string status)
        {
            _busy = busy;
            _refresh.Enabled = !busy;
            if (busy)
                _deleteFolder.Enabled = _deleteItem.Enabled = _browse.Enabled = _open.Enabled = false;
            if (status != null) _summary.Text = status;
        }

        private void UpdateSummary()
        {
            long hidden = 0, own = 0;
            int hiddenCount = 0;
            foreach (var f in _data)
            {
                if (f.IsCurrentUser) own += f.TotalBytes;
                else { hidden += f.TotalBytes; hiddenCount++; }
            }
            _summary.Text = string.Format(
                "Hidden orphan folders: {0} ({1})    |    Your Recycle Bin: {2}    |    Administrator: {3}",
                Fmt(hidden), hiddenCount == 1 ? "1 folder" : hiddenCount + " folders", Fmt(own),
                Deleter.IsAdmin() ? "yes" : "no - deleting is blocked");
        }

        private void PopulateFolders()
        {
            _populating = true;
            try
            {
                _folders.Rows.Clear();
                foreach (var f in _data)
                {
                    string status = f.IsCurrentUser ? "Yours (visible)" : f.IsKnownAccount ? "Other account (hidden)" : "Orphan (hidden)";
                    int row = _folders.Rows.Add(
                        f.Drive,
                        AccountLabel(f),
                        status,
                        Fmt(f.TotalBytes),
                        f.Items.Count,
                        f.LastChange.ToString("yyyy-MM-dd HH:mm"));
                    _folders.Rows[row].Tag = f;
                }
                _folders.ClearSelection();
                if (_folders.Rows.Count > 0)
                {
                    _folders.CurrentCell = _folders.Rows[0].Cells[0];
                    _folders.Rows[0].Selected = true;
                }
            }
            finally { _populating = false; }
            ShowSelectedFolder();
        }

        private BinFolder SelectedFolder()
        {
            if (_folders.CurrentRow == null) return null;
            return _folders.CurrentRow.Tag as BinFolder;
        }

        private BinItem SelectedItem()
        {
            if (_items.SelectedRows.Count == 0) return null;
            return _items.SelectedRows[0].Tag as BinItem;
        }

        private void ShowSelectedFolder()
        {
            var f = SelectedFolder();
            _populating = true;
            try
            {
                _items.Rows.Clear();
                if (f == null)
                {
                    _info.Text = _data.Count == 0
                        ? "No hidden Recycle Bin folders were found on any drive.\r\nNothing to clean. Press Refresh after plugging in another drive."
                        : "Select a folder on the left to see what is inside.";
                    _deleteFolder.Enabled = _deleteItem.Enabled = _browse.Enabled = _open.Enabled = false;
                    _deleteFolder.Text = "Delete selected folder";
                    return;
                }

                foreach (var it in f.Items)
                {
                    int row = _items.Rows.Add(
                        it.Name,
                        it.Kind,
                        Fmt(it.Size),
                        it.DeletedAt.HasValue ? it.DeletedAt.Value.ToString("yyyy-MM-dd HH:mm") : "",
                        it.Note,
                        it.OriginalPath);
                    _items.Rows[row].Tag = it;
                }
                _items.ClearSelection();
            }
            finally { _populating = false; }

            string headline;
            if (f.IsCurrentUser) headline = "Your Recycle Bin (visible in Explorer).";
            else if (f.IsKnownAccount) headline = "Recycle Bin of another account on this PC. Explorer hides it from you.";
            else headline = "Orphan folder from another Windows install. Explorer cannot see it.";

            string hint = f.IsCurrentUser
                ? "Deleting here keeps the bin folder itself, like emptying the Recycle Bin."
                : "Use \"Browse contents\" to look inside a deleted folder.";
            if (f.Error.Length > 0) hint += "  Error: " + f.Error;

            _info.Text = string.Format(
                "{0}    |    {1} item(s), {2}    |    last change {3:yyyy-MM-dd HH:mm}\r\n{4}\r\n{5}",
                f.Path, f.Items.Count, Fmt(f.TotalBytes), f.LastChange, headline, hint);

            _open.Enabled = f.IsCurrentUser && !_busy;
            _deleteFolder.Enabled = !_busy;
            _deleteFolder.Text = f.IsCurrentUser ? "Empty my Recycle Bin" : "Delete hidden folder";
            UpdateItemButtons();
        }

        private void UpdateItemButtons()
        {
            var it = SelectedItem();
            _deleteItem.Enabled = !_busy && it != null;
            _browse.Enabled = !_busy && it != null && it.HasPayload && it.Kind == "Folder";
        }

        // ---------- actions ----------

        private void OpenInExplorer()
        {
            var f = SelectedFolder();
            if (f == null) return;
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + f.Path + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ConfirmDialog.Info(this, "Could not open Explorer", ex.Message);
            }
        }

        private void BrowseContents()
        {
            var it = SelectedItem();
            if (it == null || !it.HasPayload) return;
            using (var form = new ContentsForm(it.PayloadPath, it.OriginalPath))
                form.ShowDialog(this);
        }

        private string DeletePreview(BinFolder f)
        {
            if (f.Items.Count == 0) return "";
            var lines = f.Items.Take(3)
                .Select(i => "  - " + (string.IsNullOrEmpty(i.OriginalPath) ? i.Name : i.OriginalPath) + "  (" + Fmt(i.Size) + ")");
            var text = string.Join("\r\n", lines);
            if (f.Items.Count > 3) text += "\r\n  ... and " + (f.Items.Count - 3) + " more item(s)";
            return text + "\r\n\r\n";
        }

        private async Task DeleteFolderAsync()
        {
            var f = SelectedFolder();
            if (f == null || _busy) return;

            bool keep = f.IsCurrentUser;
            string title = keep ? "Empty Your Recycle Bin" : "Delete Hidden Folder";
            string preview = DeletePreview(f);
            string message;
            if (keep)
            {
                message = string.Format(
                    "Permanently empty your Recycle Bin on drive {0}?\r\n\r\n{1} item(s), {2}.\r\n{3}\r\n\r\nThe bin folder itself stays. This cannot be undone.",
                    f.Drive, f.Items.Count, Fmt(f.TotalBytes), f.Path);
            }
            else if (f.IsKnownAccount)
            {
                message = string.Format(
                    "Delete the Recycle Bin folder of another account on this PC?\r\n\r\n{0} item(s), {1} will be freed on drive {2}.\r\n{3}\r\n\r\nThat account's deleted files will be removed for good. This cannot be undone.",
                    f.Items.Count, Fmt(f.TotalBytes), f.Drive, f.Path);
            }
            else
            {
                message = string.Format(
                    "Delete this hidden Recycle Bin folder?\r\n\r\n{0} item(s), {1} will be freed on drive {2}.\r\n{3}\r\n\r\nIt was left behind by another Windows install or PC and Explorer cannot see it. This cannot be undone.",
                    f.Items.Count, Fmt(f.TotalBytes), f.Drive, f.Path);
            }

            if (!ConfirmDialog.Confirm(this, title, preview + message, "Delete permanently")) return;

            long freed = f.TotalBytes;
            int count = f.Items.Count;
            string drive = f.Drive;
            string error = await RunBackground("Deleting...", () => Deleter.DeleteFolder(f, keep));
            if (error == null)
            {
                ConfirmDialog.Info(this, "Done", keep
                    ? string.Format("Recycle Bin on drive {0} emptied. Freed {1}.", drive, Fmt(freed))
                    : string.Format("Deleted {0} item(s). Freed {1} on drive {2}.", count, Fmt(freed), drive));
            }
        }

        private async Task DeleteItemAsync()
        {
            var f = SelectedFolder();
            var it = SelectedItem();
            if (f == null || it == null || _busy) return;

            string what = string.IsNullOrEmpty(it.OriginalPath) ? it.Name : it.OriginalPath;
            string message = string.Format(
                "Permanently delete this item from the Recycle Bin?\r\n\r\n{0}\r\n{1}, {2}\r\n\r\nThis cannot be undone.",
                what, it.Kind, Fmt(it.Size));
            if (!ConfirmDialog.Confirm(this, "Delete Item", message, "Delete permanently")) return;

            string error = await RunBackground("Deleting item...", () => Deleter.DeleteItem(f, it));
            if (error == null)
                ConfirmDialog.Info(this, "Done", string.Format("Deleted {0}.\r\nFreed {1}.", what, Fmt(it.Size)));
        }

        private async Task<string> RunBackground(string status, Action action)
        {
            SetBusy(true, status);
            string error = null;
            await Task.Run(() =>
            {
                try { action(); }
                catch (Exception ex) { error = ex.Message; }
            });
            SetBusy(false, null);
            if (error != null) ConfirmDialog.Info(this, "Delete failed", error);
            await ScanAsync();
            return error;
        }
    }
}
