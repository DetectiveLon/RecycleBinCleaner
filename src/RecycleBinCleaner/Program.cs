using System;
using System.Windows.Forms;

namespace RecycleBinCleaner
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Recycle Bin Cleaner stopped with an error:\r\n\r\n" + ex, "Recycle Bin Cleaner",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
