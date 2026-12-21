using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot.Look
{
    /// <summary>Shows a hotkey as key caps, e.g. [Strg] [Druck].</summary>
    internal sealed class KeysView : Control
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly string[] _keys;

        public KeysView(Palette palette, float scale, Font font, string hotkeyText)
        {
            _palette = palette;
            _scale = scale;
            _keys = Draw.Keys(hotkeyText);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            Font = font;
            TabStop = false;
            AccessibleName = hotkeyText;
            Size = Draw.MeasureKeys(_keys, font, scale);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Draw.KeyCaps(e.Graphics, _keys, Font, Point.Empty, _palette, _scale);
        }
    }
}
