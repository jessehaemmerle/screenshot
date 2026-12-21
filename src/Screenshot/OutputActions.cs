using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    /// <summary>The three things that can be done with a screenshot: copy, save, print.</summary>
    internal sealed class OutputActions
    {
        private readonly Func<Settings> _settings;

        public OutputActions(Func<Settings> settings)
        {
            _settings = settings;
        }

        /// <summary>The folder screenshots are saved to: the chosen one, or "Pictures\Screenshots".</summary>
        public string SaveFolder
        {
            get
            {
                string chosen = _settings().SaveFolder;
                if (chosen.Length > 0 && PathRules.IsSafeFolder(chosen)) return chosen;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
            }
        }

        public bool Copy(Bitmap image, IWin32Window? owner)
        {
            try
            {
                Clipboard.SetImage(image);
                return true;
            }
            catch (ExternalException)
            {
                ShowError(owner, L.T(
                    "Die Zwischenablage wird gerade von einem anderen Programm verwendet. Bitte noch einmal versuchen.",
                    "The clipboard is in use by another program. Please try again."));
                return false;
            }
        }

        /// <summary>Saves as PNG under a new name; returns the path, or null after showing the error.</summary>
        public string? Save(Bitmap image, IWin32Window? owner)
        {
            string folder = SaveFolder;
            try
            {
                return UniqueFile.Create(folder, DateTime.Now, stream => image.Save(stream, ImageFormat.Png));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ExternalException
                || e is NotSupportedException || e is ArgumentException || e is System.Security.SecurityException)
            {
                ShowError(owner, L.T("Der Screenshot konnte nicht gespeichert werden in:", "The screenshot could not be saved to:")
                    + "\n" + folder + "\n\n" + e.Message);
                return null;
            }
        }

        public bool Print(Bitmap image, IWin32Window? owner)
        {
            try
            {
                using (ModalGuard.Enter())
                using (var document = new PrintDocument())
                {
                    document.DocumentName = "Screenshot";
                    document.PrintController = new StandardPrintController();
                    document.OriginAtMargins = true;
                    document.DefaultPageSettings.Margins = new Margins(50, 50, 50, 50);
                    document.DefaultPageSettings.Landscape = PrintLayout.PreferLandscape(image.Size);

                    if (_settings().PrintWithoutDialog)
                    {
                        if (!document.PrinterSettings.IsValid)
                        {
                            ShowError(owner, L.T("Es ist kein Standarddrucker eingerichtet.", "No default printer is set up."));
                            return false;
                        }
                    }
                    else
                    {
                        using (var dialog = new PrintDialog { Document = document, UseEXDialog = true, AllowSomePages = false, AllowSelection = false })
                        {
                            if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
                        }
                    }

                    // Print() also returns normally when the job was cancelled, e.g. in the
                    // "save as" dialog of a PDF printer. Only a drawn page counts as printed.
                    bool printed = false;
                    document.PrintPage += (sender, e) =>
                    {
                        if (e.Graphics == null) return;
                        var page = new Rectangle(0, 0, e.MarginBounds.Width, e.MarginBounds.Height);
                        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        e.Graphics.DrawImage(image, PrintLayout.Fit(image.Size, page));
                        e.HasMorePages = false;
                        printed = true;
                    };
                    document.Print();
                    return printed;
                }
            }
            catch (Exception e) when (e is InvalidPrinterException || e is System.ComponentModel.Win32Exception || e is ExternalException || e is ArgumentException)
            {
                ShowError(owner, L.T("Drucken ist fehlgeschlagen:", "Printing failed:") + "\n" + e.Message);
                return false;
            }
        }

        /// <summary>Shows the save folder in Explorer, with <paramref name="file"/> selected if given.</summary>
        public void OpenFolder(string? file)
        {
            try
            {
                string folder = SaveFolder;
                Directory.CreateDirectory(folder);

                // Explorer is started by its full path, and the arguments are built so that
                // they are always exactly one folder or one file inside it.
                string arguments = ExplorerCommand.Arguments(folder, file);

                string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                using (Process.Start(new ProcessStartInfo(explorer, arguments) { UseShellExecute = false })) { }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception
                || e is NotSupportedException || e is ArgumentException)
            {
                ShowError(null, L.T("Der Ordner konnte nicht geöffnet werden:", "The folder could not be opened:") + "\n" + e.Message);
            }
        }

        public static void ShowError(IWin32Window? owner, string message)
        {
            using (ModalGuard.Enter())
            {
                MessageBox.Show(owner, message, "Screenshot", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
