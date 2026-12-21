using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    /// <summary>
    /// A short confirmation ("Copied") in the corner of the screen. It never takes the
    /// keyboard focus and disappears by itself; clicking it runs an optional action.
    /// </summary>
    internal sealed class ToastForm : Form
    {
        private const int ClassDropShadow = 0x00020000;
        private const double FadeStep = 0.14;

        private static ToastForm? _current;
        private readonly Timer _lifetime = new Timer();
        private readonly Timer _fade = new Timer { Interval = 15 };
        private readonly Action? _onClick;
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _smallFont;
        private readonly string _message;
        private readonly string? _detail;
        private bool _leaving;

        private ToastForm(string message, string? detail, Action? onClick, Screen screen, Palette palette)
        {
            _message = message;
            _detail = detail;
            _onClick = onClick;
            _palette = palette;
            _scale = Ui.Scale(screen);

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = palette.Surface;
            Font = Ui.Font(screen, 9.5f);
            _smallFont = Ui.Font(screen, 8.5f);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            if (onClick != null) Cursor = Cursors.Hand;

            int textWidth = Math.Max(Draw.Measure(message, Font).Width, detail == null ? 0 : Draw.Measure(detail, _smallFont).Width);
            textWidth = Math.Min(textWidth, Px(380));
            int textHeight = Font.Height + (detail == null ? 0 : _smallFont.Height + Px(2));
            Size = new Size(Px(16) + IconSize + Px(12) + textWidth + Px(20), Math.Max(IconSize, textHeight) + 2 * Px(14));

            var area = screen.WorkingArea;
            Location = new Point(area.Right - Width - Px(16), area.Bottom - Height - Px(16));

            _lifetime.Interval = onClick == null ? 2200 : 4500;
            _lifetime.Tick += (s, e) => { _lifetime.Stop(); _leaving = true; _fade.Start(); };
            _fade.Tick += OnFade;
            Opacity = 0;
        }

        public static void Show(string message, string? clickHint = null, Action? onClick = null)
        {
            if (_current != null) _current.Close();
            _current = new ToastForm(message, clickHint, onClick, Ui.ScreenWithCursor(), Theme.Detect());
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
                parameters.ClassStyle |= ClassDropShadow;
                return parameters;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.RoundCorners(Handle, small: false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _fade.Start();
            _lifetime.Start();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Close();
            if (_onClick != null) _onClick();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_palette.Surface);
            using (var pen = new Pen(_palette.Border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);

            var badge = new RectangleF(Px(16), (Height - IconSize) / 2f, IconSize, IconSize);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(_palette.Accent)) g.FillEllipse(brush, badge);
            Icons.Paint(g, IconKind.Check, RectangleF.Inflate(badge, -Px(4), -Px(4)), _palette.OnAccent);

            int left = (int)badge.Right + Px(12), width = Width - left - Px(16);
            int textHeight = Font.Height + (_detail == null ? 0 : _smallFont.Height + Px(2));
            int top = (Height - textHeight) / 2;
            Draw.Text(g, _message, Font, _palette.Text, new Rectangle(left, top, width, Font.Height), Draw.Plain | TextFormatFlags.EndEllipsis);
            if (_detail != null)
            {
                Draw.Text(g, _detail, _smallFont, _palette.TextMuted, new Rectangle(left, top + Font.Height + Px(2), width, _smallFont.Height),
                    Draw.Plain | TextFormatFlags.EndEllipsis);
            }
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
                _lifetime.Dispose();
                _fade.Dispose();
                _smallFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private int IconSize { get { return Px(26); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }

        private void OnFade(object? sender, EventArgs e)
        {
            if (_leaving)
            {
                if (Opacity <= FadeStep)
                {
                    _fade.Stop();
                    Close();
                }
                else
                {
                    Opacity -= FadeStep;
                }
            }
            else if (Opacity >= 1.0 - FadeStep)
            {
                Opacity = 1.0;
                _fade.Stop();
            }
            else
            {
                Opacity += FadeStep;
            }
        }
    }
}
