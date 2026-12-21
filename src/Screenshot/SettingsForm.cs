using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;

namespace Screenshot
{
    internal sealed class SettingsForm : Form
    {
        private readonly Palette _palette;
        private readonly float _scale;
        private readonly Font _headingFont;
        private readonly Font _smallFont;
        private readonly Font _keyFont;
        private readonly HotkeyBox _regionHotkey;
        private readonly HotkeyBox _windowHotkey;
        private readonly HotkeyBox _fullScreenHotkey;
        private readonly Card _hotkeyCard;
        private readonly int _hotkeyHintRow;
        private readonly ChoiceBox _afterCapture;
        private readonly ToggleSwitch _closePreview;
        private readonly Card _outputCard;
        private readonly int _folderRow;
        private readonly ChoiceBox _fullScreenMode;
        private readonly ToggleSwitch _printDirectly;
        private readonly ToggleSwitch _autostart;
        private readonly string _defaultFolder;
        private readonly string _hotkeyHintText;
        private readonly Panel _scroll = new Panel();
        private readonly FlowLayoutPanel _stack;
        private readonly Panel _buttons;
        private readonly Rectangle _area;
        private Size _wantedClientSize;
        private string _chosenFolder;

        /// <param name="workingArea">The screen space to fit into; by default that of <paramref name="screen"/>.</param>
        public SettingsForm(Settings current, string defaultFolder, bool autostartEnabled, Screen screen, Palette? palette = null, Rectangle? workingArea = null)
        {
            _palette = palette ?? Theme.Detect();
            _scale = Ui.Scale(screen);
            _area = workingArea ?? screen.WorkingArea;
            _defaultFolder = defaultFolder;
            _chosenFolder = current.SaveFolder;
            Result = current.Clone();

            Text = L.T("Screenshot – Einstellungen", "Screenshot – Settings");
            Icon = AppIcon.Load(SystemInformation.IconSize);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(screen, 9.5f);
            _headingFont = Ui.HeadingFont(screen, 9.5f);
            _smallFont = Ui.Font(screen, 8.5f);
            _keyFont = Ui.Font(screen, 8.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual;
            Padding = new Padding(Px(20), Px(12), Px(20), Px(12));
            Theme.StyleWindow(this, _palette);

            int width = Px(540), fieldWidth = Px(218);
            var stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = Padding.Empty,
                Location = Point.Empty,
            };
            _stack = stack;

            // --- Hotkeys ---
            _hotkeyHintText = L.T(
                "Feld anklicken und die gewünschte Tastenkombination drücken. Entf entfernt das Tastenkürzel.",
                "Click a field and press the key combination you want. Del removes the hotkey.");
            stack.Controls.Add(Heading(L.T("Tastenkürzel", "Hotkeys"), first: true));
            _hotkeyCard = NewCard(width);
            _regionHotkey = NewHotkeyBox(current.RegionHotkey, fieldWidth);
            _windowHotkey = NewHotkeyBox(current.WindowHotkey, fieldWidth);
            _fullScreenHotkey = NewHotkeyBox(current.FullScreenHotkey, fieldWidth);
            _hotkeyCard.AddRow(L.T("Bereich oder Fenster auswählen", "Select an area or a window"), null, _regionHotkey, IconKind.Region);
            _hotkeyCard.AddRow(L.T("Aktives Fenster aufnehmen", "Capture the active window"), null, _windowHotkey, IconKind.Window);
            _hotkeyCard.AddRow(L.T("Ganzen Bildschirm aufnehmen", "Capture the whole screen"), null, _fullScreenHotkey, IconKind.Screen);
            _hotkeyHintRow = _hotkeyCard.AddNote(_hotkeyHintText);
            var snippingLink = new LinkLabel
            {
                AutoSize = true,
                Font = _smallFont,
                LinkColor = _palette.Accent,
                ActiveLinkColor = _palette.AccentPressed,
                VisitedLinkColor = _palette.Accent,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Text = L.T("Druck-Taste öffnet das Snipping Tool? In Windows abschalten …",
                           "Print Screen opens the Snipping Tool? Turn that off in Windows …"),
            };
            snippingLink.LinkClicked += (s, e) => WindowsPrintScreenKey.OpenWindowsSetting(this);
            _hotkeyCard.AddWide(snippingLink, joinsPrevious: true);
            stack.Controls.Add(_hotkeyCard);

            // --- After the capture ---
            stack.Controls.Add(Heading(L.T("Nach der Aufnahme", "After the capture")));
            var afterCard = NewCard(width);
            _afterCapture = new ChoiceBox(_palette, _scale, Font, L.T("Nach der Aufnahme", "After the capture"), new[]
            {
                L.T("Vorschau zeigen", "Show the preview"),
                L.T("Sofort kopieren", "Copy right away"),
                L.T("Sofort speichern", "Save right away"),
                L.T("Sofort drucken", "Print right away"),
            }, (int)current.AfterCapture, fieldWidth);
            afterCard.AddRow(L.T("Was als Nächstes passiert", "What happens next"),
                L.T("Vorschau oder gleich eine Aktion", "Preview, or one action right away"), _afterCapture);
            _closePreview = new ToggleSwitch(_palette, _scale, L.T("Vorschau danach schließen", "Close the preview afterwards"), current.ClosePreviewAfterAction);
            afterCard.AddRow(L.T("Vorschau danach schließen", "Close the preview afterwards"),
                L.T("Nach Kopieren, Speichern oder Drucken", "After copying, saving or printing"), _closePreview);
            stack.Controls.Add(afterCard);

            // --- Saving and printing ---
            stack.Controls.Add(Heading(L.T("Weitere Einstellungen", "More settings")));
            _outputCard = NewCard(width);
            var browse = new ModernButton(_palette, _scale, Font, L.T("Ändern …", "Change …"), ButtonKind.Secondary, IconKind.Folder);
            browse.Click += (s, e) => ChooseFolder();
            _folderRow = _outputCard.AddRow(L.T("Speicherordner", "Save folder"), "", browse);
            ShowFolder();
            _printDirectly = new ToggleSwitch(_palette, _scale, L.T("Ohne Druckdialog drucken", "Print without the print dialog"), current.PrintWithoutDialog);
            _outputCard.AddRow(L.T("Ohne Druckdialog drucken", "Print without the print dialog"),
                L.T("Direkt auf dem Standarddrucker", "Straight to the default printer"), _printDirectly);
            _fullScreenMode = new ChoiceBox(_palette, _scale, Font, L.T("Ganzer Bildschirm", "Whole screen"), new[]
            {
                L.T("Monitor mit Mauszeiger", "Monitor with the pointer"),
                L.T("Alle Monitore", "All monitors"),
            }, (int)current.FullScreenMode, fieldWidth);
            _outputCard.AddRow(L.T("„Ganzer Bildschirm“ nimmt auf", "\"Whole screen\" captures"),
                L.T("Bei mehreren Monitoren", "With several monitors"), _fullScreenMode);
            _autostart = new ToggleSwitch(_palette, _scale, L.T("Mit Windows starten", "Start with Windows"), autostartEnabled);
            _outputCard.AddRow(L.T("Mit Windows starten", "Start with Windows"),
                L.T("Beim Anmelden automatisch im Hintergrund starten", "Start in the background when you sign in"), _autostart);
            stack.Controls.Add(_outputCard);

            // --- Save / Cancel ---
            var save = new ModernButton(_palette, _scale, Font, L.T("Speichern", "Save"), ButtonKind.Primary);
            var cancel = new ModernButton(_palette, _scale, Font, L.T("Abbrechen", "Cancel")) { DialogResult = DialogResult.Cancel };
            int buttonWidth = Math.Max(Px(112), Math.Max(save.Width, cancel.Width));
            save.Width = buttonWidth;
            cancel.Width = buttonWidth;
            save.Click += (s, e) => Accept();
            _buttons = new Panel { Size = new Size(width, save.Height) };
            cancel.Location = new Point(width - cancel.Width, 0);
            save.Location = new Point(cancel.Left - Px(6) - save.Width, 0);
            _buttons.Controls.Add(save);
            _buttons.Controls.Add(cancel);

            // The settings scroll if the screen is too small for them; Save and Cancel always stay in view.
            _scroll.Controls.Add(stack);
            _scroll.HandleCreated += (s, e) => Theme.StyleScrollBars(_scroll, _palette);
            Controls.Add(_scroll);
            Controls.Add(_buttons);
            AcceptButton = save;
            CancelButton = cancel;

            Arrange();
            stack.SizeChanged += (s, e) => Arrange();   // e.g. a hint that grows by a line
        }

        /// <summary>The edited settings (valid after the dialog returned OK).</summary>
        public Settings Result { get; private set; }

        public bool AutostartWanted { get { return _autostart.Checked; } }

        /// <summary>True if the screen is too small to show all settings at once.</summary>
        public bool IsScrolling { get { return _scroll.AutoScroll; } }

        /// <summary>
        /// Called while this dialog is open and one of the registered hotkeys is pressed:
        /// the key press belongs to the hotkey field being edited, not to a new capture.
        /// </summary>
        public void OfferHotkey(Hotkey hotkey)
        {
            foreach (var box in new[] { _regionHotkey, _windowHotkey, _fullScreenHotkey })
            {
                if (box.Focused) box.Offer(hotkey);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitFrame();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TopMost = true;    // in front even if Windows does not hand over the keyboard focus ...
            Activate();
            NativeMethods.SetForegroundWindow(Handle);
            TopMost = false;   // ... but not permanently above other programs
            ActiveControl = AcceptButton as Control;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Icon != null) Icon.Dispose();
                _headingFont.Dispose();
                _smallFont.Dispose();
                _keyFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private int Px(float value) { return (int)Math.Round(value * _scale); }

        /// <summary>Sizes and places the window so that it fits the screen, scrolling the settings if it must.</summary>
        private void Arrange()
        {
            Size content = _stack.PreferredSize;
            int gap = Px(12);

            // Title bar and frame are drawn at the monitor's scaling, whatever WinForms assumes.
            int frameHeight = (int)Math.Ceiling(SizeFromClientSize(Size.Empty).Height * Ui.DpiOf(Screen.FromRectangle(_area)) / Ui.SystemDpi);
            int room = _area.Height - frameHeight - Padding.Vertical - gap - _buttons.Height - Px(8);

            bool scroll = content.Height > room;
            int viewWidth = content.Width + (scroll ? SystemInformation.VerticalScrollBarWidth + Px(6) : 0);
            int viewHeight = scroll ? Math.Max(Px(120), room) : content.Height;

            _scroll.AutoScroll = scroll;
            _scroll.Bounds = new Rectangle(Padding.Left, Padding.Top, viewWidth, viewHeight);
            _buttons.Location = new Point(Padding.Left, _scroll.Bottom + gap);

            _wantedClientSize = new Size(Padding.Horizontal + viewWidth, _buttons.Bottom + Padding.Bottom);
            ClientSize = _wantedClientSize;
            if (IsHandleCreated) FitFrame();
            Location = new Point(_area.Left + Math.Max(0, (_area.Width - Width) / 2), _area.Top + Math.Max(0, (_area.Height - Height) / 2));
        }

        /// <summary>
        /// WinForms sizes the window for the title bar and frame of the primary monitor. On a
        /// monitor with larger scaling Windows draws them bigger and the inside comes out
        /// smaller than asked for; make up the difference so nothing is cut off.
        /// </summary>
        private void FitFrame()
        {
            var missing = _wantedClientSize - ClientSize;
            if (missing.Width > 0 || missing.Height > 0)
            {
                Size = new Size(Width + Math.Max(0, missing.Width), Height + Math.Max(0, missing.Height));
            }
        }

        private Card NewCard(int width)
        {
            return new Card(_palette, _scale, Font, _smallFont, width);
        }

        private Label Heading(string text, bool first = false)
        {
            return new Label
            {
                Text = text,
                Font = _headingFont,
                ForeColor = _palette.Text,
                AutoSize = true,
                UseMnemonic = false,
                Margin = new Padding(Px(2), first ? 0 : Px(10), 0, Px(5)),
            };
        }

        private HotkeyBox NewHotkeyBox(Hotkey value, int width)
        {
            var box = new HotkeyBox(_palette, _scale, Font, _keyFont, value, width);
            box.Rejected += text => _hotkeyCard.SetText(_hotkeyHintRow, text + L.T(
                " geht nicht: Diese Kombination wird beim Schreiben oder von Windows gebraucht. Bitte z. B. mit Strg und Umschalt kombinieren.",
                " is not possible: that combination is needed for typing or by Windows. Please combine it with e.g. Ctrl and Shift."),
                null, _palette.Danger);
            box.ValueChanged += (s, e) => _hotkeyCard.SetText(_hotkeyHintRow, _hotkeyHintText);
            return box;
        }

        private void ShowFolder()
        {
            string folder = _chosenFolder.Length > 0 ? _chosenFolder : _defaultFolder;
            _outputCard.SetText(_folderRow, L.T("Speicherordner", "Save folder"), PathText.Shorten(folder, 46));
        }

        private void ChooseFolder()
        {
            using (ModalGuard.Enter())
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.T("Ordner, in dem Screenshots gespeichert werden:", "Folder to save screenshots in:");
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = _chosenFolder.Length > 0 ? _chosenFolder : _defaultFolder;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                if (!PathRules.IsSafeFolder(dialog.SelectedPath))
                {
                    OutputActions.ShowError(this, L.T(
                        "Dieser Ordner kann nicht verwendet werden. Bitte einen normalen Ordner auf einem Laufwerk oder einer Netzwerkfreigabe wählen.",
                        "This folder cannot be used. Please choose an ordinary folder on a drive or a network share."));
                    return;
                }
                _chosenFolder = dialog.SelectedPath;
                ShowFolder();
            }
        }

        private void Accept()
        {
            var region = _regionHotkey.Value;
            var window = _windowHotkey.Value;
            var fullScreen = _fullScreenHotkey.Value;
            bool duplicate = (!region.IsEmpty && (region == window || region == fullScreen)) || (!window.IsEmpty && window == fullScreen);
            if (duplicate)
            {
                OutputActions.ShowError(this, L.T(
                    "Dasselbe Tastenkürzel ist mehrfach vergeben. Bitte für jede Aufnahmeart ein eigenes wählen.",
                    "The same hotkey is used more than once. Please choose a different one for each kind of capture."));
                return;
            }

            var result = Result.Clone();
            result.RegionHotkey = region;
            result.WindowHotkey = window;
            result.FullScreenHotkey = fullScreen;
            result.AfterCapture = (AfterCapture)_afterCapture.SelectedIndex;
            result.ClosePreviewAfterAction = _closePreview.Checked;
            result.SaveFolder = _chosenFolder;
            result.FullScreenMode = (FullScreenMode)_fullScreenMode.SelectedIndex;
            result.PrintWithoutDialog = _printDirectly.Checked;
            result.Normalize();

            Result = result;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
