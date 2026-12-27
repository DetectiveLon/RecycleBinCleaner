using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace BinScope
{
    /// <summary>Lazy file tree over a deleted folder's $R payload, so hidden bins can be inspected without Explorer.</summary>
    internal sealed class ContentsForm : Form
    {
        private readonly TreeView _tree = new TreeView();

        public ContentsForm(string payloadPath, string originalPath)
        {
            Text = "Contents of " + originalPath;
            Font = new Font("Segoe UI", 9F);
            StartPosition = FormStartPosition.CenterParent;
            MinimumSize = new Size(520, 380);
            Size = new Size(820, 600);

            _tree.Dock = DockStyle.Fill;
            _tree.HideSelection = false;
            _tree.BeforeExpand += OnBeforeExpand;

            Controls.Add(_tree);

            var root = new TreeNode(string.IsNullOrEmpty(originalPath) ? payloadPath : originalPath) { Tag = payloadPath };
            Fill(root, payloadPath);
            _tree.Nodes.Add(root);
            root.Expand();
            _tree.SelectedNode = root;
        }

        private void Fill(TreeNode node, string path)
        {
            DirectoryInfo[] dirs;
            FileInfo[] files;
            try { dirs = new DirectoryInfo(path).GetDirectories(); } catch { dirs = new DirectoryInfo[0]; }
            try { files = new DirectoryInfo(path).GetFiles(); } catch { files = new FileInfo[0]; }

            Array.Sort(dirs, (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            Array.Sort(files, (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

            foreach (var d in dirs)
            {
                var n = new TreeNode(d.Name) { Tag = d.FullName };
                n.Nodes.Add(new TreeNode("..."));
                node.Nodes.Add(n);
            }
            foreach (var f in files)
            {
                node.Nodes.Add(new TreeNode(f.Name + "   (" + MainForm.Fmt(f.Length) + ")") { Tag = f.FullName });
            }
        }

        private void OnBeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            var node = e.Node;
            if (node == null || node.Nodes.Count != 1 || node.Nodes[0].Tag != null) return;
            node.Nodes.Clear();
            var path = node.Tag as string;
            if (path != null) Fill(node, path);
        }
    }
}
