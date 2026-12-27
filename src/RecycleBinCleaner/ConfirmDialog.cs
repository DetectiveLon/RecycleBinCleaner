using System;
using System.Drawing;
using System.Windows.Forms;

namespace RecycleBinCleaner
{
    /// <summary>Small dark-themed replacement for MessageBox so dialogs match the app.</summary>
    internal sealed class ConfirmDialog : Form
    {
        private ConfirmDialog(string title, string message, string yesText, string noText, bool isConfirm)
        {
            Text = title;
            Font = new Font("Segoe UI", 9F);
            BackColor = Theme.Window;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Theme.DarkenTitleBar(this);

            const int width = 580;
            var label = new Label
            {
                Text = message,
                UseMnemonic = false,
                AutoSize = false,
                BackColor = Theme.Window,
                ForeColor = Theme.Text,
                Padding = new Padding(18, 16, 18, 8)
            };
            var measured = TextRenderer.MeasureText(message, Font, new Size(width - 36, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int labelHeight = measured.Height + 30;

            ClientSize = new Size(width, labelHeight + 64);
            label.SetBounds(0, 0, width, labelHeight);

            int y = labelHeight + 20;
            DarkButton yes;
            DarkButton no = null;

            if (isConfirm)
            {
                // Safe choice (Cancel) is the accented, focused default. Enter and Esc both cancel.
                no = new DarkButton(true, false) { Text = noText, AutoSize = false, Size = new Size(110, 32) };
                no.DialogResult = DialogResult.No;
                no.Location = new Point(width - 18 - no.Width, y);

                yes = new DarkButton(false, true) { Text = yesText, AutoSize = false, Size = new Size(170, 32) };
                yes.DialogResult = DialogResult.Yes;
                yes.Location = new Point(no.Left - 10 - yes.Width, y);

                Controls.Add(no);
                AcceptButton = no;
                CancelButton = no;
            }
            else
            {
                yes = new DarkButton(true, false) { Text = yesText, AutoSize = false, Size = new Size(110, 32) };
                yes.DialogResult = DialogResult.OK;
                yes.Location = new Point(width - 18 - yes.Width, y);
                AcceptButton = yes;
                CancelButton = yes;
            }

            Controls.Add(yes);
            Controls.Add(label);
        }

        /// <summary>Returns true only when the user pressed the destructive button.</summary>
        public static bool Confirm(IWin32Window owner, string title, string message, string yesText)
        {
            using (var d = new ConfirmDialog(title, message, yesText, "Cancel", true))
                return d.ShowDialog(owner) == DialogResult.Yes;
        }

        public static void Info(IWin32Window owner, string title, string message)
        {
            using (var d = new ConfirmDialog(title, message, "OK", null, false))
                d.ShowDialog(owner);
        }
    }
}
