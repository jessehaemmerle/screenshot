using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>An on/off switch. Underneath it is a CheckBox, so Space toggles it and screen readers announce it.</summary>
    internal sealed class ToggleSwitch : CheckBox
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private bool _hover;

        public ToggleSwitch(Palette palette, float scale, string accessibleName, bool isOn)
        {
            _palette = palette;
            _scale = scale;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            Text = "";
            AccessibleName = accessibleName;
            Checked = isOn;
            Size = new Size(Px(40) + 2 * Ring, Px(20) + 2 * Ring);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }

        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            var track = Rectangle.Inflate(ClientRectangle, -Ring, -Ring);
            float radius = track.Height / 2f;
            Color knob;
            if (Checked)
            {
                Draw.Rounded(g, track, radius, _hover ? _palette.AccentHover : _palette.Accent);
                knob = _palette.OnAccent;
            }
            else
            {
                Draw.Rounded(g, track, radius, _hover ? _palette.ControlHover : _palette.ControlFill, _palette.ControlBorder);
                knob = _palette.TextMuted;
            }

            float size = track.Height - Px(8) + (_hover ? Px(2) : 0);
            float margin = (track.Height - size) / 2f;
            float left = Checked ? track.Right - margin - size : track.Left + margin;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(knob))
            {
                g.FillEllipse(brush, left, track.Top + margin, size, size);
            }

            if (Focused && ShowFocusCues)
            {
                Draw.FocusRing(g, ClientRectangle, ClientRectangle.Height / 2f, _palette.Text, Math.Max(2f, 2 * _scale));
            }
        }

        private int Ring { get { return Px(3); } }

        private int Px(float value) { return (int)Math.Round(value * _scale); }
    }
}
