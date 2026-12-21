using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    /// <summary>Shows the screenshot just taken and the three things that can be done with it.</summary>
    internal sealed class PreviewForm : Form
    {
        private readonly Bitmap _image;
        private readonly Func<Settings> _settings;
        private readonly OutputActions _actions;
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _buttonFont;
        private readonly Font _smallFont;
        private readonly PreviewCanvas _canvas;
        private readonly Panel _bar = new Panel();
        private readonly ModernButton _copy;
        private readonly ModernButton _save;
        private readonly ModernButton _print;
        private readonly string _sizeText;
        private string? _status;

        public PreviewForm(Bitmap image, Func<Settings> settings, OutputActions actions, Screen screen, Palette? palette = null)
        {
            _image = image;
            _settings = settings;
            _actions = actions;
            _palette = palette ?? Theme.Detect();
            _scale = Ui.Scale(screen);

            Text = "Screenshot";
            Icon = AppIcon.Load(SystemInformation.IconSize);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(screen, 9.5f);
            _buttonFont = Ui.Font(screen, 10f);
            _smallFont = Ui.Font(screen, 8.5f);
            StartPosition = FormStartPosition.Manual;
            MinimizeBox = false;
            KeyPreview = true;
            ShowInTaskbar = true;
            Theme.StyleWindow(this, _palette);

            _sizeText = image.Width + " × " + image.Height + " px";
            _canvas = new PreviewCanvas(_palette, _scale, image);

            _copy = new ModernButton(_palette, _scale, _buttonFont, L.T("&Kopieren", "&Copy"), ButtonKind.Primary, IconKind.Copy, L.T("Strg+C", "Ctrl+C"));
            _save = new ModernButton(_palette, _scale, _buttonFont, L.T("&Speichern", "&Save"), ButtonKind.Secondary, IconKind.Save, L.T("Strg+S", "Ctrl+S"));
            _print = new ModernButton(_palette, _scale, _buttonFont, L.T("&Drucken", "&Print"), ButtonKind.Secondary, IconKind.Print, L.T("Strg+P", "Ctrl+P"));
            _copy.Click += (s, e) => DoCopy();
            _save.Click += (s, e) => DoSave();
            _print.Click += (s, e) => DoPrint();

            _bar.BackColor = _palette.Surface;
            _bar.Height = _copy.Height + 2 * Px(11);
            _bar.Paint += PaintBar;
            _bar.Controls.AddRange(new Control[] { _copy, _save, _print });
            Controls.Add(_canvas);
            Controls.Add(_bar);

            // Show the picture at its real size where it fits, shrunk on large captures.
            var area = screen.WorkingArea;
            int infoWidth = Math.Max(Draw.Measure(_sizeText, Font).Width, Draw.Measure(HintText, _smallFont).Width);
            int minimumWidth = Px(18) + infoWidth + Px(28) + ButtonsWidth + Px(14);
            double maxWidth = area.Width * 0.75 - 2 * _canvas.Inset, maxHeight = area.Height * 0.75 - _bar.Height - 2 * _canvas.Inset;
            double zoom = Math.Min(1.0, Math.Min(maxWidth / image.Width, maxHeight / image.Height));
            int width = Math.Max(minimumWidth, (int)(image.Width * zoom) + 2 * _canvas.Inset);
            int height = Math.Max(Px(150), (int)(image.Height * zoom) + 2 * _canvas.Inset);

            ClientSize = new Size(width, height + _bar.Height);
            MinimumSize = new Size(minimumWidth + (Width - ClientSize.Width), Px(150) + _bar.Height + (Height - ClientSize.Height));
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
            Arrange();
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

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange();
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
                _image.Dispose();
                if (Icon != null) Icon.Dispose();
                _buttonFont.Dispose();
                _smallFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private static string HintText { get { return L.T("Esc verwirft die Aufnahme", "Esc discards the screenshot"); } }

        private int ButtonsWidth { get { return _copy.Width + _save.Width + _print.Width + 2 * Px(4); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }

        private void Arrange()
        {
            if (_canvas == null || _copy == null) return;   // called by the base constructor

            var client = ClientSize;
            _bar.Bounds = new Rectangle(0, client.Height - _bar.Height, client.Width, _bar.Height);
            _canvas.Bounds = new Rectangle(0, 0, client.Width, Math.Max(0, client.Height - _bar.Height));

            int x = client.Width - Px(14) - ButtonsWidth, y = (_bar.Height - _copy.Height) / 2;
            foreach (var button in new[] { _copy, _save, _print })
            {
                button.Location = new Point(x, y);
                x += button.Width + Px(4);
            }
            _bar.Invalidate();
        }

        private void PaintBar(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var pen = new Pen(_palette.Border)) g.DrawLine(pen, 0, 0, _bar.Width, 0);

            int left = Px(18), width = Math.Max(0, _copy.Left - left - Px(10));
            if (_status != null)
            {
                int size = Px(18);
                Icons.Paint(g, IconKind.Check, new RectangleF(left, (_bar.Height - size) / 2f, size, size), _palette.Success);
                Draw.Text(g, _status, Font, _palette.Success, new Rectangle(left + size + Px(8), 0, width - size - Px(8), _bar.Height),
                    Draw.Plain | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }

            int lineHeight = Font.Height, hintHeight = _smallFont.Height, top = (_bar.Height - lineHeight - hintHeight - Px(1)) / 2;
            Draw.Text(g, _sizeText, Font, _palette.Text, new Rectangle(left, top, width, lineHeight), Draw.Plain | TextFormatFlags.EndEllipsis);
            Draw.Text(g, HintText, _smallFont, _palette.TextMuted, new Rectangle(left, top + lineHeight + Px(1), width, hintHeight), Draw.Plain | TextFormatFlags.EndEllipsis);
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
                _status = message;
                _bar.Invalidate();
            }
        }
    }
}
