using System;
using System.Drawing;
using System.Windows.Forms;

namespace Screenshot
{
    /// <summary>
    /// A short confirmation ("Copied") in the corner of the screen. It never takes the
    /// keyboard focus and disappears by itself; clicking it runs an optional action.
    /// </summary>
    internal sealed class ToastForm : Form
    {
        private static ToastForm? _current;
        private readonly Timer _timer = new Timer();
        private readonly Action? _onClick;

        private ToastForm(string message, string? clickHint, Action? onClick, Screen screen)
        {
            _onClick = onClick;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(32, 32, 32);
            ForeColor = Color.White;
            Font = Ui.Font(screen, 10f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            var label = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(Ui.Px(screen, 452), 0),
                Padding = new Padding(Ui.Px(screen, 16), Ui.Px(screen, 12), Ui.Px(screen, 16), Ui.Px(screen, 12)),
                Text = clickHint == null ? message : message + "\n" + clickHint,
                UseMnemonic = false,
                Location = Point.Empty,
            };
            Controls.Add(label);

            if (onClick != null)
            {
                Cursor = Cursors.Hand;
                label.Cursor = Cursors.Hand;
            }
            Click += OnClicked;
            label.Click += OnClicked;

            _timer.Interval = onClick == null ? 2200 : 4500;
            _timer.Tick += (s, e) => Close();

            Size size = GetPreferredSize(Size.Empty);
            var area = screen.WorkingArea;
            int margin = Ui.Px(screen, 16);
            Location = new Point(area.Right - size.Width - margin, area.Bottom - size.Height - margin);
        }

        public static void Show(string message, string? clickHint = null, Action? onClick = null)
        {
            if (_current != null) _current.Close();
            _current = new ToastForm(message, clickHint, onClick, Ui.ScreenWithCursor());
            _current.Show();
        }

        /// <summary>Removes the confirmation from the screen; returns whether one was showing.</summary>
        public static bool CloseCurrent()
        {
            if (_current == null) return false;
            _current.Close();
            return true;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST;
                return parameters;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (ReferenceEquals(_current, this)) _current = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private void OnClicked(object? sender, EventArgs e)
        {
            Close();
            if (_onClick != null) _onClick();
        }
    }
}
