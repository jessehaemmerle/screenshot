using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    /// <summary>
    /// Covers all monitors with a frozen, dimmed picture of the screen. Dragging
    /// selects a rectangle; a plain click selects the window under the pointer.
    /// </summary>
    internal sealed class RegionOverlay : Form
    {
        private const int ClickTolerance = 3;
        private const int EscapeHotkeyId = 0x5C01;
        private static readonly Color Accent = Color.FromArgb(76, 194, 255);

        private readonly Bitmap _screen;                 // owned by the caller
        private readonly Bitmap _dimmed;
        private readonly Rectangle _screenBounds;
        private readonly List<Rectangle> _windows = new List<Rectangle>();   // client coordinates, frontmost first
        private readonly Screen _hintScreen;
        private readonly Font _hintFont;
        private readonly Font _sizeFont;
        private readonly string _hint;

        private Point? _dragStart;
        private Rectangle _selection = Rectangle.Empty;  // client coordinates
        private int _hoverWindow = -1;
        private bool _finished;
        private int _shownAt;

        public RegionOverlay(Bitmap screen, Rectangle screenBounds, IEnumerable<Rectangle> windows)
        {
            _screen = screen;
            _screenBounds = screenBounds;
            var client = new Rectangle(Point.Empty, screenBounds.Size);
            foreach (var window in windows)
            {
                var visible = Geometry.Clamp(window, screenBounds);
                if (visible.IsEmpty) continue;
                visible.Offset(-screenBounds.X, -screenBounds.Y);
                _windows.Add(visible);
            }

            _dimmed = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
            using (var graphics = Graphics.FromImage(_dimmed))
            using (var shade = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                graphics.DrawImageUnscaled(screen, 0, 0);
                graphics.FillRectangle(shade, client);
            }

            _hintScreen = Ui.ScreenWithCursor();
            _hintFont = Ui.Font(_hintScreen, 11f);
            _sizeFont = Ui.Font(_hintScreen, 9f);
            _hint = _windows.Count > 0
                ? L.T("Bereich mit der Maus aufziehen oder ein Fenster anklicken", "Drag to select an area or click a window")
                : L.T("Bereich mit der Maus aufziehen", "Drag to select an area");

            Text = "Screenshot";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
            BackColor = Color.Black;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        }

        /// <summary>The chosen area in screen coordinates (valid after the dialog returned OK).</summary>
        public Rectangle SelectedArea { get; private set; }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Bounds = _screenBounds;   // Windows may have adjusted the size on creation
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _shownAt = Environment.TickCount;
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
            UpdateHover(PointToClient(Cursor.Position));

            // Esc must always get rid of a window that covers the whole screen, even if
            // Windows did not give it the keyboard focus. Released when the window closes.
            NativeMethods.RegisterHotKey(Handle, EscapeHotkeyId, NativeMethods.MOD_NOREPEAT, (uint)Keys.Escape);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            NativeMethods.UnregisterHotKey(Handle, EscapeHotkeyId);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == EscapeHotkeyId)
            {
                Finish(DialogResult.Cancel);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);

            // Switching to another program cancels: never leave a screen-covering window behind.
            // (Focus changes while the overlay is still appearing do not count.)
            if (_shownAt != 0 && unchecked(Environment.TickCount - _shownAt) > 500) Finish(DialogResult.Cancel);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Finish(DialogResult.Cancel);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                Finish(DialogResult.Cancel);
            }
            else if (e.Button == MouseButtons.Left)
            {
                _dragStart = e.Location;
                Capture = true;
                Invalidate();   // hides the hint while dragging
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragStart.HasValue)
            {
                if (_selection.IsEmpty && Geometry.IsClick(_dragStart.Value, e.Location, ClickTolerance)) return;
                SetHighlight(Geometry.Clamp(Geometry.FromDrag(_dragStart.Value, e.Location), ClientRectangle), -1);
            }
            else
            {
                UpdateHover(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !_dragStart.HasValue) return;

            Point start = _dragStart.Value;
            _dragStart = null;
            Capture = false;

            Rectangle chosen;
            if (_selection.IsEmpty && Geometry.IsClick(start, e.Location, ClickTolerance))
            {
                int index = Geometry.IndexOfTopmostContaining(_windows, e.Location);
                if (index < 0)
                {
                    Invalidate();                           // clicked the bare desktop: keep waiting
                    return;
                }
                chosen = _windows[index];
            }
            else
            {
                chosen = Geometry.Clamp(Geometry.FromDrag(start, e.Location), ClientRectangle);
                if (chosen.IsEmpty)
                {
                    SetHighlight(Rectangle.Empty, -1);
                    Invalidate();
                    return;
                }
            }

            chosen.Offset(_screenBounds.Location);
            SelectedArea = chosen;
            Finish(DialogResult.OK);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(_dimmed, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);

            var highlight = CurrentHighlight;
            if (!highlight.IsEmpty)
            {
                g.DrawImage(_screen, highlight, highlight, GraphicsUnit.Pixel);
                g.CompositingMode = CompositingMode.SourceOver;
                g.PixelOffsetMode = PixelOffsetMode.Default;
                // A bright frame with a dark hairline around it stays visible on any picture.
                int thickness = Math.Max(2, Ui.Px(_hintScreen, 2));
                using (var edge = new Pen(Color.FromArgb(150, 0, 0, 0)))
                using (var frame = new Pen(Accent, thickness) { Alignment = PenAlignment.Inset })
                {
                    g.DrawRectangle(edge, highlight.X - 1, highlight.Y - 1, highlight.Width + 1, highlight.Height + 1);
                    g.DrawRectangle(frame, highlight);
                }
                DrawPill(g, LabelPositionFor(highlight), _sizeFont, highlight.Width + " × " + highlight.Height, null, null);
            }

            g.CompositingMode = CompositingMode.SourceOver;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            if (!_dragStart.HasValue) DrawHint(g);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dimmed.Dispose();
                _hintFont.Dispose();
                _sizeFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private Rectangle CurrentHighlight
        {
            get
            {
                if (!_selection.IsEmpty) return _selection;
                return _hoverWindow >= 0 ? _windows[_hoverWindow] : Rectangle.Empty;
            }
        }

        private void UpdateHover(Point location)
        {
            SetHighlight(Rectangle.Empty, Geometry.IndexOfTopmostContaining(_windows, location));
        }

        private void SetHighlight(Rectangle selection, int hoverWindow)
        {
            if (selection == _selection && hoverWindow == _hoverWindow) return;

            var before = CurrentHighlight;
            _selection = selection;
            _hoverWindow = hoverWindow;
            var after = CurrentHighlight;

            int margin = Ui.Px(_hintScreen, 40);   // room for the size label
            if (!before.IsEmpty) Invalidate(Rectangle.Inflate(before, margin * 4, margin));
            if (!after.IsEmpty) Invalidate(Rectangle.Inflate(after, margin * 4, margin));
        }

        private Point LabelPositionFor(Rectangle highlight)
        {
            int gap = Ui.Px(_hintScreen, 6);
            int above = highlight.Top - (_sizeFont.Height + Ui.Px(_hintScreen, 8) + gap + 2);
            return above >= 0
                ? new Point(highlight.Left, above)
                : new Point(highlight.Left + gap, highlight.Top + gap);   // no room above: put it inside
        }

        private void DrawHint(Graphics g)
        {
            var screen = _hintScreen.Bounds;
            screen.Offset(-_screenBounds.X, -_screenBounds.Y);
            string cancel = L.T("Abbrechen", "Cancel");
            int width = PillWidth(_hintFont, _hint, "Esc", cancel);
            DrawPill(g, new Point(screen.Left + (screen.Width - width) / 2, screen.Top + Ui.Px(_hintScreen, 28)), _hintFont, _hint, "Esc", cancel);
        }

        private int PillWidth(Font font, string text, string? key, string? afterKey)
        {
            int padding = Ui.Px(_hintScreen, 14), gap = Ui.Px(_hintScreen, 10);
            int width = 2 * padding + Draw.Measure(text, font).Width;
            if (key != null) width += gap + Draw.Measure(key, font).Width + 2 * Ui.Px(_hintScreen, 7);
            if (afterKey != null) width += Ui.Px(_hintScreen, 6) + Draw.Measure(afterKey, font).Width;
            return width;
        }

        /// <summary>A dark rounded label: text, optionally followed by a key cap and more text.</summary>
        private void DrawPill(Graphics g, Point position, Font font, string text, string? key, string? afterKey)
        {
            int padding = Ui.Px(_hintScreen, 14), gap = Ui.Px(_hintScreen, 10), keyPadding = Ui.Px(_hintScreen, 7);
            int height = font.Height + Ui.Px(_hintScreen, key == null ? 8 : 14);
            var pill = new Rectangle(position.X, position.Y, PillWidth(font, text, key, afterKey), height);
            Draw.Rounded(g, pill, height / 2f, Color.FromArgb(238, 30, 30, 30), Color.FromArgb(90, 255, 255, 255));

            int x = pill.Left + padding;
            int textWidth = Draw.Measure(text, font).Width;
            Draw.Text(g, text, font, Color.White, new Rectangle(x, pill.Top, textWidth + 2, pill.Height));
            x += textWidth + gap;

            if (key != null)
            {
                int keyWidth = Draw.Measure(key, font).Width + 2 * keyPadding, keyHeight = font.Height + Ui.Px(_hintScreen, 4);
                var cap = new Rectangle(x, pill.Top + (pill.Height - keyHeight) / 2, keyWidth, keyHeight);
                Draw.Rounded(g, cap, 4 * Ui.Scale(_hintScreen), Color.FromArgb(70, 70, 70), Color.FromArgb(120, 120, 120));
                Draw.Text(g, key, font, Color.White, cap, Draw.Plain | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                x += keyWidth + Ui.Px(_hintScreen, 6);
            }
            if (afterKey != null)
            {
                Draw.Text(g, afterKey, font, Color.FromArgb(215, 215, 215), new Rectangle(x, pill.Top, pill.Right - x, pill.Height));
            }
        }

        private void Finish(DialogResult result)
        {
            if (_finished) return;
            _finished = true;
            DialogResult = result;
            Close();
        }
    }
}
