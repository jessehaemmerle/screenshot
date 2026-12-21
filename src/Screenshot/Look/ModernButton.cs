using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    internal enum ButtonKind { Primary, Secondary }

    /// <summary>
    /// A flat, rounded button with an optional icon and keyboard-shortcut hint. It still is a
    /// real Button: Enter, Space, access keys and screen readers work as usual.
    /// </summary>
    internal sealed class ModernButton : Button
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _hintFont;
        private readonly ButtonKind _kind;
        private readonly IconKind? _icon;
        private readonly string? _hint;
        private bool _hover;
        private bool _pressed;

        public ModernButton(Palette palette, float scale, Font font, string text, ButtonKind kind = ButtonKind.Secondary, IconKind? icon = null, string? hint = null)
        {
            _palette = palette;
            _scale = scale;
            _kind = kind;
            _icon = icon;
            _hint = hint;
            _hintFont = new Font(font.FontFamily, font.SizeInPoints * 0.86f, FontStyle.Regular);

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = font;
            Text = text;
            AutoSize = false;
            Margin = new Padding(Px(3));
            Size = GetPreferredSize(Size.Empty);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            int width = Px(16) * 2 + TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            if (_icon.HasValue) width += Px(18) + Px(8);
            if (_hint != null) width += Px(12) + Draw.Measure(_hint, _hintFont).Width;
            int height = Math.Max(Px(34), Font.Height + Px(16));
            return new Size(width + 2 * Ring, height + 2 * Ring);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _pressed = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { _pressed = true; Invalidate(); } }

        protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); _pressed = false; Invalidate(); }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _pressed = false; Invalidate(); }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);   // inherited from whatever the button sits on

            var body = Rectangle.Inflate(ClientRectangle, -Ring, -Ring);
            Color fill, text, hint;
            Color? outline = null;
            if (_kind == ButtonKind.Primary && Enabled)
            {
                fill = _pressed ? _palette.AccentPressed : _hover ? _palette.AccentHover : _palette.Accent;
                text = _palette.OnAccent;
                hint = Contrast.Blend(fill, text, 0.8);
            }
            else
            {
                fill = _pressed ? _palette.ControlPressed : _hover ? _palette.ControlHover : _palette.ControlFill;
                text = Enabled ? _palette.Text : _palette.TextMuted;
                hint = _palette.TextMuted;
                outline = _palette.Border;
            }
            Draw.Rounded(g, body, 5 * _scale, fill, outline);

            if (Focused && ShowFocusCues)
            {
                Draw.FocusRing(g, ClientRectangle, 7 * _scale, _palette.Text, Math.Max(2f, 2 * _scale));
            }

            int x = body.Left + Px(16);
            if (_icon.HasValue)
            {
                int size = Px(18);
                Icons.Paint(g, _icon.Value, new RectangleF(x, body.Top + (body.Height - size) / 2f, size, size), text);
                x += size + Px(8);
            }

            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            int textWidth = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, body.Top, textWidth + Px(2), body.Height), text, flags);
            x += textWidth + Px(12);

            if (_hint != null)
            {
                Draw.Text(g, _hint, _hintFont, hint, new Rectangle(x, body.Top + 1, body.Right - x, body.Height));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _hintFont.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>Room around the button for the keyboard-focus ring.</summary>
        private int Ring { get { return Px(3); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }
    }
}
