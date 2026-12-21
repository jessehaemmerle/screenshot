using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    /// <summary>Shows the screenshot just taken and the three things that can be done with it.</summary>
    internal sealed class PreviewForm : Form
    {
        private readonly Bitmap _image;
        private readonly Func<Settings> _settings;
        private readonly OutputActions _actions;
        private readonly PictureBox _picture;
        private readonly Label _status;
        private readonly Button _copy;
        private readonly Font _buttonFont;

        public PreviewForm(Bitmap image, Func<Settings> settings, OutputActions actions, Screen screen)
        {
            _image = image;
            _settings = settings;
            _actions = actions;

            Text = "Screenshot";
            Icon = AppIcon.Load(SystemInformation.IconSize);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(screen, 9f);
            StartPosition = FormStartPosition.Manual;
            MinimizeBox = false;
            KeyPreview = true;
            ShowInTaskbar = true;

            _picture = new PictureBox
            {
                Dock = DockStyle.Fill,
                Image = image,
                BackColor = Color.FromArgb(43, 43, 43),
                Margin = Padding.Empty,
            };
            _picture.Resize += (s, e) => FitPicture();

            int gap = Ui.Px(screen, 8);
            _buttonFont = Ui.Font(screen, 10.5f);
            var buttonFont = _buttonFont;
            _copy = CreateButton(L.T("&Kopieren", "&Copy"), L.T("Strg+C", "Ctrl+C"), buttonFont, screen, DoCopy);
            var save = CreateButton(L.T("&Speichern", "&Save"), L.T("Strg+S", "Ctrl+S"), buttonFont, screen, DoSave);
            var print = CreateButton(L.T("&Drucken", "&Print"), L.T("Strg+P", "Ctrl+P"), buttonFont, screen, DoPrint);

            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                Anchor = AnchorStyles.None,
                Margin = new Padding(gap, gap + gap / 2, gap, gap / 2),
            };
            buttons.Controls.AddRange(new Control[] { _copy, save, print });

            _status = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.None,
                ForeColor = SystemColors.GrayText,
                UseMnemonic = false,
                Margin = new Padding(gap, 0, gap, gap + gap / 2),
                Text = image.Width + " × " + image.Height + L.T(" Pixel   ·   Esc = Verwerfen", " pixels   ·   Esc = discard"),
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(_picture, 0, 0);
            layout.Controls.Add(buttons, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            Controls.Add(layout);

            // Show the picture at its real size where it fits, shrunk on large captures.
            var area = screen.WorkingArea;
            int bottom = buttons.PreferredSize.Height + buttons.Margin.Vertical + _status.PreferredSize.Height + _status.Margin.Vertical;
            int minimumWidth = Math.Max(buttons.PreferredSize.Width + gap * 4, Ui.Px(screen, 460));
            double maxWidth = area.Width * 0.7, maxHeight = area.Height * 0.7 - bottom;
            double scale = Math.Min(1.0, Math.Min(maxWidth / image.Width, maxHeight / image.Height));
            int pictureWidth = Math.Max(minimumWidth, (int)(image.Width * scale));
            int pictureHeight = Math.Max(Ui.Px(screen, 160), (int)(image.Height * scale));

            ClientSize = new Size(pictureWidth, pictureHeight + bottom);
            MinimumSize = new Size(minimumWidth + (Width - ClientSize.Width), Ui.Px(screen, 160) + bottom + (Height - ClientSize.Height));
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
            FitPicture();
        }

        /// <summary>Raised when an action finished and the window is about to close: message, saved file (or null).</summary>
        public event Action<string, string?>? Completed;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TopMost = true;    // in front even if Windows does not hand over the keyboard focus ...
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
            TopMost = false;   // ... but not permanently above other programs
            _copy.Select();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.C: DoCopy(); return true;
                case Keys.Control | Keys.S: DoSave(); return true;
                case Keys.Control | Keys.P: DoPrint(); return true;
                case Keys.Escape: Close(); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _picture.Image = null;
                _image.Dispose();
                if (Icon != null) Icon.Dispose();
                _buttonFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private static Button CreateButton(string text, string shortcut, Font font, Screen screen, Action action)
        {
            var button = new Button
            {
                Text = text + "   (" + shortcut + ")",
                Font = font,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(Ui.Px(screen, 14), Ui.Px(screen, 7), Ui.Px(screen, 14), Ui.Px(screen, 7)),
                Margin = new Padding(Ui.Px(screen, 5)),
                UseVisualStyleBackColor = true,
            };
            button.Click += (s, e) => action();
            return button;
        }

        private void FitPicture()
        {
            bool fits = _image.Width <= _picture.ClientSize.Width && _image.Height <= _picture.ClientSize.Height;
            _picture.SizeMode = fits ? PictureBoxSizeMode.CenterImage : PictureBoxSizeMode.Zoom;
        }

        private void DoCopy()
        {
            if (_actions.Copy(_image, this)) Done(L.T("In die Zwischenablage kopiert", "Copied to the clipboard"), null);
        }

        private void DoSave()
        {
            string? path = _actions.Save(_image, this);
            if (path != null) Done(L.T("Gespeichert: ", "Saved: ") + System.IO.Path.GetFileName(path), path);
        }

        private void DoPrint()
        {
            if (_actions.Print(_image, this)) Done(L.T("An den Drucker gesendet", "Sent to the printer"), null);
        }

        private void Done(string message, string? savedFile)
        {
            if (_settings().ClosePreviewAfterAction)
            {
                var handler = Completed;
                Close();
                if (handler != null) handler(message, savedFile);
            }
            else
            {
                _status.ForeColor = SystemColors.ControlText;
                _status.Text = "✓ " + message;
            }
        }
    }
}
