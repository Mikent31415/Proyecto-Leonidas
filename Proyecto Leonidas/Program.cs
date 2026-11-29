using System;
using System.Windows.Forms;
using ArchivosLeonida.UI;

namespace ArchivosLeonida
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FormPortada());
        }
    }
}
