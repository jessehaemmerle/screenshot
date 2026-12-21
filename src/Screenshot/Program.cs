using System;
using System.Threading;
using System.Windows.Forms;

namespace Screenshot
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            // Never pick up DLLs from whatever folder happens to be the current directory.
            NativeMethods.SetDllDirectory("");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) =>
                OutputActions.ShowError(null, L.T("Unerwarteter Fehler:", "Unexpected error:") + "\n" + e.Exception.Message);

            // One instance per signed-in user; a second start only says where to find the first.
            bool isFirst;
            using (new Mutex(true, @"Local\Screenshot-d0860003-f436-4cb7-bd03-eae54f6a111c", out isFirst))
            {
                if (!isFirst)
                {
                    MessageBox.Show(
                        L.T("Screenshot läuft bereits. Das Symbol ist im Infobereich neben der Uhr.",
                            "Screenshot is already running. Its icon is in the notification area next to the clock."),
                        "Screenshot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var app = new TrayApp())
                {
                    Application.Run(app);
                }
            }
        }
    }
}
