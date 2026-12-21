using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Screenshot.Core;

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
                ? L.T("Bereich mit der Maus aufziehen oder ein Fenster anklicken   ·   Esc = Abbrechen",
                      "Drag to select an area or click a window   ·   Esc = cancel")
                : L.T("Bereich mit der Maus aufziehen   ·   Esc = Abbrechen", "Drag to select an area   ·   Esc = cancel");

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
                SetHighlight(Geometry.Clamp(Geometry.FromPoints(_dragStart.Value, e.Location), ClientRectangle), -1);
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
                chosen = Geometry.Clamp(Geometry.FromPoints(start, e.Location), ClientRectangle);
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
                int thickness = Math.Max(2, Ui.Px(_hintScreen, 2));
                using (var pen = new Pen(Color.FromArgb(0, 120, 215), thickness) { Alignment = PenAlignment.Inset })
                {
                    g.DrawRectangle(pen, highlight);
                }
                DrawLabel(g, highlight.Width + " × " + highlight.Height, _sizeFont, LabelPositionFor(highlight));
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
            int above = highlight.Top - (_sizeFont.Height + gap * 2);
            return above >= 0
                ? new Point(highlight.Left, above)
                : new Point(highlight.Left + gap, highlight.Top + gap);   // no room above: put it inside
        }

        private void DrawHint(Graphics g)
        {
            var screen = _hintScreen.Bounds;
            screen.Offset(-_screenBounds.X, -_screenBounds.Y);
            var size = TextRenderer.MeasureText(g, _hint, _hintFont);
            int padding = Ui.Px(_hintScreen, 10);
            var position = new Point(screen.Left + (screen.Width - size.Width) / 2 - padding, screen.Top + Ui.Px(_hintScreen, 28));
            DrawLabel(g, _hint, _hintFont, position, padding);
        }

        private void DrawLabel(Graphics g, string text, Font font, Point position, int padding = -1)
        {
            if (padding < 0) padding = Ui.Px(_hintScreen, 5);
            var size = TextRenderer.MeasureText(g, text, font);
            var box = new Rectangle(position.X, position.Y, size.Width + padding * 2, size.Height + padding);
            using (var background = new SolidBrush(Color.FromArgb(235, 32, 32, 32)))
            {
                g.FillRectangle(background, box);
            }
            TextRenderer.DrawText(g, text, font, box, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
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
