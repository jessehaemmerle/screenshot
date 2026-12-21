using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    /// <summary>Shown once, at the first start: where the program lives and which keys do what.</summary>
    internal sealed class WelcomeForm : Form
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _titleFont;
        private readonly Font _smallFont;
        private readonly Font _keyFont;

        public WelcomeForm(Settings settings, IList<string> unavailableHotkeys, bool printScreenReserved, Screen screen, Palette? palette = null)
        {
            _palette = palette ?? Theme.Detect();
            _scale = Ui.Scale(screen);

            Text = "Screenshot";
            Icon = AppIcon.Load(SystemInformation.IconSize);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(screen, 9.5f);
            _titleFont = Ui.HeadingFont(screen, 15f);
            _smallFont = Ui.Font(screen, 8.5f);
            _keyFont = Ui.Font(screen, 8.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Px(22), Px(20), Px(22), Px(18));
            Theme.StyleWindow(this, _palette);

            int width = Px(500);
            var stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Location = new Point(Padding.Left, Padding.Top),
            };

            int headerText = _titleFont.Height + Px(2) + Draw.MeasureWrapped(Subtitle, Font, width - Px(48) - Px(16)).Height;
            var header = new Panel { Size = new Size(width, Math.Max(Px(48), headerText)), Margin = new Padding(0, 0, 0, Px(16)) };
            header.Paint += PaintHeader;
            stack.Controls.Add(header);

            var keys = new Card(_palette, _scale, Font, _smallFont, width);
            AddKeyRow(keys, settings.RegionHotkey, IconKind.Region, L.T("Bereich aufziehen oder Fenster anklicken", "Drag an area or click a window"));
            AddKeyRow(keys, settings.WindowHotkey, IconKind.Window, L.T("Aktives Fenster aufnehmen", "Capture the active window"));
            AddKeyRow(keys, settings.FullScreenHotkey, IconKind.Screen, L.T("Ganzen Bildschirm aufnehmen", "Capture the whole screen"));
            keys.AddNote(L.T(
                "Danach wählen: Kopieren, Speichern oder Drucken. Ein Klick auf das Symbol im Infobereich öffnet das Menü mit den Einstellungen.",
                "Then choose: copy, save or print. Clicking the icon in the notification area opens the menu with the settings."));
            stack.Controls.Add(keys);

            if (printScreenReserved)
            {
                // On Windows 11 the Print Screen key belongs to the Snipping Tool until the user
                // switches that off. Only the user can do so; this explains it and leads there.
                var notice = new Card(_palette, _scale, Font, _smallFont, width) { Margin = new Padding(0, Px(12), 0, 0) };
                notice.AddRow(L.T("Noch ein Schritt: die Druck-Taste freigeben", "One more step: free the Print Screen key"),
                    L.T("Windows verwendet die Druck-Taste derzeit für sein eigenes Snipping Tool. Bitte in den Windows-Einstellungen unter "
                        + "Barrierefreiheit > Tastatur die Option ausschalten, mit der die Druck-Taste die Bildschirmaufnahme öffnet.",
                        "Windows currently uses the Print Screen key for its own Snipping Tool. Please open Windows Settings > Accessibility > "
                        + "Keyboard and turn off \"Use the Print screen key to open screen capture\"."),
                    null, IconKind.Warning);
                var open = new ModernButton(_palette, _scale, Font, L.T("Windows-Einstellung öffnen", "Open the Windows setting"));
                open.Click += (s, e) => WindowsPrintScreenKey.OpenWindowsSetting(this);
                notice.AddWide(open, joinsPrevious: true, alignWithIconText: true);
                stack.Controls.Add(notice);
            }

            if (unavailableHotkeys.Count > 0)
            {
                var notice = new Card(_palette, _scale, Font, _smallFont, width) { Margin = new Padding(0, Px(12), 0, 0) };
                notice.AddRow(L.T("Tastenkürzel schon vergeben", "Hotkey already taken"),
                    L.T("Ein anderes Programm verwendet bereits: ", "Another program already uses: ") + string.Join(", ", unavailableHotkeys)
                        + L.T(". In den Einstellungen lässt sich ein anderes wählen.", ". You can choose a different one in the settings."),
                    null, IconKind.Warning);
                stack.Controls.Add(notice);
            }

            var start = new ModernButton(_palette, _scale, Font, L.T("Los geht’s", "Get started"), ButtonKind.Primary) { DialogResult = DialogResult.OK };
            start.Width = Math.Max(start.Width, Px(130));
            var buttons = new Panel { Size = new Size(width, start.Height), Margin = new Padding(0, Px(18), 0, 0) };
            start.Location = new Point(width - start.Width, 0);
            buttons.Controls.Add(start);
            stack.Controls.Add(buttons);

            Controls.Add(stack);
            AcceptButton = start;
            CancelButton = start;

            Size size = GetPreferredSize(Size.Empty);
            var area = screen.WorkingArea;
            Location = new Point(area.Left + Math.Max(0, (area.Width - size.Width) / 2), area.Top + Math.Max(0, (area.Height - size.Height) / 2));
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TopMost = true;
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
            TopMost = false;
            ActiveControl = AcceptButton as Control;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Icon != null) Icon.Dispose();
                _titleFont.Dispose();
                _smallFont.Dispose();
                _keyFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private static string Subtitle
        {
            get
            {
                return L.T("Läuft jetzt im Hintergrund. Das Symbol ist unten rechts neben der Uhr.",
                           "Now running in the background. Its icon is at the bottom right, next to the clock.");
            }
        }

        private int Px(float value) { return (int)Math.Round(value * _scale); }

        private void AddKeyRow(Card card, Hotkey hotkey, IconKind icon, string text)
        {
            if (hotkey.IsEmpty) return;
            card.AddRow(text, null, new KeysView(_palette, _scale, _keyFont, hotkey.ToDisplayString(L.German)), icon);
        }

        private void PaintHeader(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            var panel = (Control)sender!;
            // the program's symbol, drawn rather than loaded so it is sharp at every scaling
            int logo = Px(48);
            var badge = new Rectangle(0, (panel.Height - logo) / 2, logo, logo);
            Draw.Rounded(g, badge, logo * 0.2f, Color.FromArgb(0, 103, 192));
            Icons.Paint(g, IconKind.Region, RectangleF.Inflate(badge, -logo * 0.16f, -logo * 0.16f), Color.White);

            int left = logo + Px(16), width = panel.Width - left;
            string subtitle = Subtitle;
            int titleHeight = _titleFont.Height, subtitleHeight = Draw.MeasureWrapped(subtitle, Font, width).Height;
            int top = Math.Max(0, (panel.Height - titleHeight - subtitleHeight - Px(2)) / 2);
            Draw.Text(g, L.T("Screenshot ist bereit", "Screenshot is ready"), _titleFont, _palette.Text, new Rectangle(left, top, width, titleHeight), Draw.Plain);
            Draw.Text(g, subtitle, Font, _palette.TextMuted, new Rectangle(left, top + titleHeight + Px(2), width, subtitleHeight),
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
        }
    }
}
