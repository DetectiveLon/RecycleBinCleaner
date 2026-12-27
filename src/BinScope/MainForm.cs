using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BinScope
{
    internal sealed class MainForm : Form
    {
        private readonly Button _refresh = new Button();
        private readonly Button _deleteFolder = new Button();
        private readonly Button _deleteItem = new Button();
        private readonly Button _browse = new Button();
        private readonly Button _open = new Button();
        private readonly Label _summary = new Label();
        private readonly Label _info = new Label();
        private readonly ListView _folders = new ListView();
        private readonly ListView _items = new ListView();

        private List<BinFolder> _data = new List<BinFolder>();
        private bool _busy;

        public MainForm()
        {
            Text = "BinScope";
            Font = new Font("Segoe UI", 9F);
            StartPosition = FormStartPosition.Manual;
            MinimumSize = new Size(960, 520);
            Size = new Size(1220, 680);

            // Top bar: refresh + summary
            var top = new Panel { Dock = DockStyle.Top, Height = 42 };
            _refresh.Text = "Refresh";
            _refresh.SetBounds(10, 8, 90, 27);
            _refresh.Click += async (s, e) => await ScanAsync();
            _summary.AutoSize = true;
            _summary.Location = new Point(114, 14);
            top.Controls.Add(_refresh);
            top.Controls.Add(_summary);

            // Left: list of bin folders
            _folders.Dock = DockStyle.Fill;
            _folders.View = View.Details;
            _folders.FullRowSelect = true;
            _folders.HideSelection = false;
            _folders.MultiSelect = false;
            _folders.Columns.Add("Drive", 48);
            _folders.Columns.Add("Account", 100);
            _folders.Columns.Add("Status", 172);
            _folders.Columns.Add("Size", 80, HorizontalAlignment.Right);
            _folders.Columns.Add("Items", 48, HorizontalAlignment.Right);
            _folders.Columns.Add("Last change", 114);
            _folders.SelectedIndexChanged += (s, e) => ShowSelectedFolder();

            // Right: details of the selected bin folder
            var right = new Panel { Dock = DockStyle.Fill };

            _info.Dock = DockStyle.Top;
            _info.Height = 94;
            _info.Padding = new Padding(8, 6, 8, 4);

            var folderButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(6, 4, 6, 0),
                WrapContents = false
            };
            _open.Text = "Open folder in Explorer";
            _open.AutoSize = true;
            _open.Click += (s, e) => OpenInExplorer();
            _browse.Text = "Browse contents";
            _browse.AutoSize = true;
            _browse.Click += (s, e) => BrowseContents();
            folderButtons.Controls.Add(_open);
            folderButtons.Controls.Add(_browse);

            _items.Dock = DockStyle.Fill;
            _items.View = View.Details;
            _items.FullRowSelect = true;
            _items.HideSelection = false;
            _items.MultiSelect = false;
            _items.Columns.Add("Name", 130);
            _items.Columns.Add("Kind", 52);
            _items.Columns.Add("Size", 76, HorizontalAlignment.Right);
            _items.Columns.Add("Deleted", 114);
            _items.Columns.Add("Note", 160);
            _items.Columns.Add("Original path", 320);
            _items.SelectedIndexChanged += (s, e) => UpdateItemButtons();

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(6, 7, 6, 6),
                WrapContents = false
            };
            _deleteFolder.Text = "Delete selected folder";
            _deleteFolder.AutoSize = true;
            _deleteFolder.Click += async (s, e) => await DeleteFolderAsync();
            _deleteItem.Text = "Delete selected item";
            _deleteItem.AutoSize = true;
            _deleteItem.Click += async (s, e) => await DeleteItemAsync();
            bottom.Controls.Add(_deleteFolder);
            bottom.Controls.Add(_deleteItem);

            // Dock order: last added is docked first, the fill control is added first.
            right.Controls.Add(_items);
            right.Controls.Add(folderButtons);
            right.Controls.Add(_info);
            right.Controls.Add(bottom);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel1
            };
            split.Panel1.Controls.Add(_folders);
            split.Panel2.Controls.Add(right);

            Controls.Add(split);
            Controls.Add(top);

            Load += (s, e) =>
            {
                // Always open centered on the primary monitor.
                var wa = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(wa.Left + Math.Max(0, (wa.Width - Width) / 2), wa.Top + Math.Max(0, (wa.Height - Height) / 2));
                try { split.SplitterDistance = 572; } catch { }
            };
            Shown += async (s, e) => await ScanAsync();
        }

        internal static string Fmt(long bytes)
        {
            return Bytes.Fmt(bytes);
        }

        private static bool IsAdmin()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        private async Task ScanAsync()
        {
            if (_busy) return;
            _busy = true;
            _refresh.Enabled = false;
            _deleteFolder.Enabled = _deleteItem.Enabled = _browse.Enabled = _open.Enabled = false;
            _summary.Text = "Scanning drives...";

            List<BinFolder> data = null;
            string error = null;
            await Task.Run(() =>
            {
                try { data = RecycleScanner.ScanAll(); }
                catch (Exception ex) { error = ex.Message; }
            });

            _busy = false;
            _refresh.Enabled = true;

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
                "Hidden bin folders: {0} ({1})   |   Your Recycle Bin: {2}   |   Administrator: {3}",
                Fmt(hidden), hiddenCount, Fmt(own), IsAdmin() ? "yes" : "NO - deletes will fail");
        }

        private void PopulateFolders()
        {
            _folders.BeginUpdate();
            _folders.Items.Clear();
            foreach (var f in _data)
            {
                string status = f.IsCurrentUser ? "Yours (visible)" : f.IsKnownAccount ? "Other account (hidden)" : "Orphan (hidden)";
                var lvi = new ListViewItem(new[]
                {
                    f.Drive,
                    f.Account,
                    status,
                    Fmt(f.TotalBytes),
                    f.Items.Count.ToString(),
                    f.LastChange.ToString("yyyy-MM-dd HH:mm")
                });
                lvi.Tag = f;
                _folders.Items.Add(lvi);
            }
            _folders.EndUpdate();

            if (_folders.Items.Count > 0) _folders.Items[0].Selected = true;
            ShowSelectedFolder();
        }

        private BinFolder SelectedFolder()
        {
            if (_folders.SelectedItems.Count == 0) return null;
            return _folders.SelectedItems[0].Tag as BinFolder;
        }

        private BinItem SelectedItem()
        {
            if (_items.SelectedItems.Count == 0) return null;
            return _items.SelectedItems[0].Tag as BinItem;
        }

        private void ShowSelectedFolder()
        {
            var f = SelectedFolder();
            _items.BeginUpdate();
            _items.Items.Clear();
            _items.EndUpdate();

            if (f == null)
            {
                _info.Text = _data.Count == 0
                    ? "No Recycle Bin contents found on any drive."
                    : "Select a bin folder on the left.";
                _deleteFolder.Enabled = _browse.Enabled = _open.Enabled = _deleteItem.Enabled = false;
                _deleteFolder.Text = "Delete selected folder";
                return;
            }

            string extra = f.IsCurrentUser
                ? "Explorer shows this folder as your Recycle Bin."
                : "Explorer's Recycle Bin does NOT show this folder. Use Browse contents to look inside.";
            if (f.Error.Length > 0) extra += "  Error: " + f.Error;

            _info.Text = string.Format(
                "{0}   |   account: {1}\r\n{2}\r\n{3} item(s), {4}   |   last change {5:yyyy-MM-dd HH:mm}\r\n{6}",
                f.Path, f.Account, f.Visibility, f.Items.Count, Fmt(f.TotalBytes), f.LastChange, extra);

            _items.BeginUpdate();
            foreach (var it in f.Items)
            {
                var lvi = new ListViewItem(new[]
                {
                    it.Name,
                    it.Kind,
                    Fmt(it.Size),
                    it.DeletedAt.HasValue ? it.DeletedAt.Value.ToString("yyyy-MM-dd HH:mm") : "",
                    it.Note,
                    it.OriginalPath
                });
                lvi.Tag = it;
                _items.Items.Add(lvi);
            }
            _items.EndUpdate();

            // Non-elevated Explorer cannot enter another SID's folder; the in-app viewer can.
            _open.Enabled = f.IsCurrentUser;
            _deleteFolder.Enabled = true;
            _deleteFolder.Text = f.IsCurrentUser ? "Empty my Recycle Bin here" : "Delete this hidden folder";
            UpdateItemButtons();
        }

        private void UpdateItemButtons()
        {
            var it = SelectedItem();
            _deleteItem.Enabled = it != null && !_busy;
            _browse.Enabled = it != null && it.HasPayload && it.Kind == "Folder" && !_busy;
        }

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
                MessageBox.Show(this, ex.Message, "BinScope");
            }
        }

        private void BrowseContents()
        {
            var it = SelectedItem();
            if (it == null || !it.HasPayload) return;
            using (var form = new ContentsForm(it.PayloadPath, it.OriginalPath))
                form.ShowDialog(this);
        }

        private async Task DeleteFolderAsync()
        {
            var f = SelectedFolder();
            if (f == null || _busy) return;
            bool keep = f.IsCurrentUser;

            string title = keep ? "Empty Recycle Bin" : "Delete hidden folder";
            string msg;
            if (keep)
            {
                msg = string.Format(
                    "Permanently delete everything in your Recycle Bin on {0}?\r\n\r\n{1} item(s), {2}.\r\n{3}\r\n\r\nThis cannot be undone.",
                    f.Drive, f.Items.Count, Fmt(f.TotalBytes), f.Path);
            }
            else
            {
                msg = string.Format(
                    "Permanently delete this hidden Recycle Bin folder?\r\n\r\n{0} item(s), {1} will be freed on {2}.\r\n{3}\r\n{4}\r\n\r\nThis cannot be undone.",
                    f.Items.Count, Fmt(f.TotalBytes), f.Drive, f.Path, f.Visibility);
            }
            if (MessageBox.Show(this, msg, title, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            await RunBackground("Deleting folder...", () => Deleter.DeleteFolder(f, keep));
        }

        private async Task DeleteItemAsync()
        {
            var it = SelectedItem();
            if (it == null || _busy) return;

            string what = string.IsNullOrEmpty(it.OriginalPath) ? it.Name : it.OriginalPath;
            string msg = string.Format(
                "Permanently delete this item from the Recycle Bin?\r\n\r\n{0}\r\n{1}, {2}\r\n\r\nThis cannot be undone.",
                what, it.Kind, Fmt(it.Size));
            if (MessageBox.Show(this, msg, "Delete item", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            await RunBackground("Deleting item...", () => Deleter.DeleteItem(it));
        }

        private async Task RunBackground(string status, Action action)
        {
            _busy = true;
            _refresh.Enabled = false;
            _deleteFolder.Enabled = _deleteItem.Enabled = _browse.Enabled = _open.Enabled = false;
            _summary.Text = status;

            string error = null;
            await Task.Run(() =>
            {
                try { action(); }
                catch (Exception ex) { error = ex.Message; }
            });

            _busy = false;
            _refresh.Enabled = true;

            if (error != null)
                MessageBox.Show(this, "Delete failed:\r\n" + error, "BinScope", MessageBoxButtons.OK, MessageBoxIcon.Error);

            await ScanAsync();
        }
    }
}
