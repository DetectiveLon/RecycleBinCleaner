using System;
using System.Drawing;
using System.Windows.Forms;

namespace RecycleBinCleaner
{
    internal sealed class DarkButton : Button
    {
        private readonly bool _accent;
        private readonly bool _danger;
        private readonly Color _normalBack;
        private readonly Color _normalFore;
        private readonly Color _normalBorder;
        private readonly Color _hoverBack;

        public DarkButton() : this(false, false) { }

        public DarkButton(bool accent, bool danger)
        {
            _accent = accent;
            _danger = danger;

            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            FlatAppearance.BorderSize = 1;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9F);
            TabStop = true;

            if (accent)
            {
                _normalBack = Theme.Accent;
                _normalFore = Color.White;
                _normalBorder = Theme.Accent;
                _hoverBack = Theme.AccentHover;
            }
            else if (danger)
            {
                _normalBack = Theme.SurfaceAlt;
                _normalFore = Theme.Text;
                _normalBorder = Theme.DangerBorder;
                _hoverBack = Theme.Danger;
            }
            else
            {
                _normalBack = Theme.SurfaceAlt;
                _normalFore = Theme.Text;
                _normalBorder = Theme.Border;
                _hoverBack = Theme.Border;
            }

            BackColor = _normalBack;
            ForeColor = _normalFore;
            FlatAppearance.BorderColor = _normalBorder;
            FlatAppearance.MouseOverBackColor = _hoverBack;
            FlatAppearance.MouseDownBackColor = _hoverBack;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (Enabled)
            {
                BackColor = _normalBack;
                ForeColor = _normalFore;
                FlatAppearance.BorderColor = _normalBorder;
                FlatAppearance.MouseOverBackColor = _hoverBack;
                FlatAppearance.MouseDownBackColor = _hoverBack;
            }
            else
            {
                BackColor = Theme.Surface;
                ForeColor = Theme.DisabledText;
                FlatAppearance.BorderColor = Theme.Border;
                FlatAppearance.MouseOverBackColor = Theme.Surface;
                FlatAppearance.MouseDownBackColor = Theme.Surface;
            }
        }
    }

    internal sealed class DarkGrid : DataGridView
    {
        public DarkGrid()
        {
            DoubleBuffered = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { Theme.SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { }
        }
    }
}
