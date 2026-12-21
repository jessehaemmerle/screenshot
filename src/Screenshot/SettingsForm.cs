using System;
using System.Drawing;
using System.Windows.Forms;
using Screenshot.Core;

namespace Screenshot
{
    internal sealed class SettingsForm : Form
    {
        private readonly Screen _screen;
        private readonly Font _boldFont;
        private readonly HotkeyBox _regionHotkey = new HotkeyBox();
        private readonly HotkeyBox _windowHotkey = new HotkeyBox();
        private readonly HotkeyBox _fullScreenHotkey = new HotkeyBox();
        private readonly Label _hotkeyHint = new Label();
        private readonly ComboBox _afterCapture = new ComboBox();
        private readonly CheckBox _closePreview = new CheckBox();
        private readonly TextBox _folder = new TextBox();
        private readonly ComboBox _fullScreenMode = new ComboBox();
        private readonly CheckBox _printDirectly = new CheckBox();
        private readonly CheckBox _autostart = new CheckBox();
        private readonly string _defaultFolder;
        private readonly string _hotkeyHintText;
        private string _chosenFolder;

        public SettingsForm(Settings current, string defaultFolder, bool autostartEnabled, Screen screen)
        {
            _screen = screen;
            _defaultFolder = defaultFolder;
            _chosenFolder = current.SaveFolder;
            Result = current.Clone();

            Text = L.T("Screenshot – Einstellungen", "Screenshot – Settings");
            Icon = AppIcon.Load(SystemInformation.IconSize);
            AutoScaleMode = AutoScaleMode.None;
            Font = Ui.Font(screen, 9f);
            _boldFont = new Font(Font, FontStyle.Bold);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.Manual;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Px(14));

            _hotkeyHintText = L.T(
                "Feld anklicken und die gewünschte Tastenkombination drücken. Entf = kein Tastenkürzel.",
                "Click a field and press the key combination you want. Del = no hotkey.");

            var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Dock = DockStyle.Fill };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // --- Hotkeys ---
            AddHeading(layout, L.T("Tastenkürzel", "Hotkeys"), first: true);
            AddRow(layout, L.T("Bereich oder Fenster auswählen:", "Select an area or a window:"), Prepare(_regionHotkey, current.RegionHotkey));
            AddRow(layout, L.T("Aktives Fenster aufnehmen:", "Capture the active window:"), Prepare(_windowHotkey, current.WindowHotkey));
            AddRow(layout, L.T("Ganzen Bildschirm aufnehmen:", "Capture the whole screen:"), Prepare(_fullScreenHotkey, current.FullScreenHotkey));
            _hotkeyHint.AutoSize = true;
            _hotkeyHint.MaximumSize = new Size(Px(470), 0);
            _hotkeyHint.ForeColor = SystemColors.GrayText;
            _hotkeyHint.Text = _hotkeyHintText;
            _hotkeyHint.Margin = new Padding(Px(3), Px(2), Px(3), Px(2));
            AddWide(layout, _hotkeyHint);

            var snippingLink = new LinkLabel
            {
                AutoSize = true,
                MaximumSize = new Size(Px(470), 0),
                Margin = new Padding(Px(3), Px(2), Px(3), Px(2)),
                Text = L.T("Druck-Taste öffnet das Snipping Tool? In Windows abschalten …",
                           "Print Screen opens the Snipping Tool? Turn that off in Windows …"),
            };
            snippingLink.LinkClicked += (s, e) => WindowsPrintScreenKey.OpenWindowsSetting(this);
            AddWide(layout, snippingLink);

            // --- After the capture ---
            AddHeading(layout, L.T("Nach der Aufnahme", "After the capture"));
            _afterCapture.DropDownStyle = ComboBoxStyle.DropDownList;
            _afterCapture.Items.AddRange(new object[]
            {
                L.T("Vorschau zeigen: Kopieren, Speichern oder Drucken wählen", "Show preview: choose copy, save or print"),
                L.T("Sofort in die Zwischenablage kopieren", "Copy to the clipboard right away"),
                L.T("Sofort im Ordner speichern", "Save to the folder right away"),
                L.T("Sofort drucken", "Print right away"),
            });
            _afterCapture.SelectedIndex = (int)current.AfterCapture;
            _afterCapture.Width = Px(470);
            _afterCapture.Margin = new Padding(Px(3), Px(4), Px(3), Px(4));
            AddWide(layout, _afterCapture);

            Prepare(_closePreview, L.T("Vorschau nach Kopieren, Speichern oder Drucken schließen", "Close the preview after copying, saving or printing"), current.ClosePreviewAfterAction);
            AddWide(layout, _closePreview);

            // --- Saving ---
            AddHeading(layout, L.T("Speicherordner", "Save folder"));
            _folder.ReadOnly = true;
            _folder.Width = Px(360);
            _folder.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _folder.Margin = new Padding(Px(3), Px(4), Px(3), Px(4));
            var browse = new Button { Text = L.T("Ändern …", "Change …"), AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(Px(8), Px(1), Px(8), Px(1)), UseVisualStyleBackColor = true };
            browse.Click += (s, e) => ChooseFolder();
            var folderRow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            folderRow.Controls.Add(_folder);
            folderRow.Controls.Add(browse);
            AddWide(layout, folderRow);
            ShowFolder();

            // --- More options ---
            AddHeading(layout, L.T("Weitere Optionen", "More options"));
            _fullScreenMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _fullScreenMode.Items.AddRange(new object[]
            {
                L.T("der Monitor, auf dem der Mauszeiger ist", "the monitor with the mouse pointer"),
                L.T("alle Monitore zusammen", "all monitors together"),
            });
            _fullScreenMode.SelectedIndex = (int)current.FullScreenMode;
            _fullScreenMode.Width = Px(260);
            AddRow(layout, L.T("„Ganzer Bildschirm“ ist:", "\"Whole screen\" means:"), _fullScreenMode);

            Prepare(_printDirectly, L.T("Ohne Druckdialog direkt auf dem Standarddrucker drucken", "Print on the default printer without showing the print dialog"), current.PrintWithoutDialog);
            AddWide(layout, _printDirectly);
            Prepare(_autostart, L.T("Beim Anmelden an Windows automatisch starten", "Start automatically when I sign in to Windows"), autostartEnabled);
            AddWide(layout, _autostart);

            // --- OK / Cancel ---
            var ok = new Button { Text = "OK", AutoSize = true, MinimumSize = new Size(Px(90), Px(28)), UseVisualStyleBackColor = true };
            var cancel = new Button { Text = L.T("Abbrechen", "Cancel"), AutoSize = true, MinimumSize = new Size(Px(90), Px(28)), DialogResult = DialogResult.Cancel, UseVisualStyleBackColor = true };
            ok.Click += (s, e) => Accept();
            var buttons = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, Px(14), 0, 0),
            };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            AddWide(layout, buttons);

            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;

            Size size = GetPreferredSize(Size.Empty);
            var area = screen.WorkingArea;
            Location = new Point(area.Left + Math.Max(0, (area.Width - size.Width) / 2), area.Top + Math.Max(0, (area.Height - size.Height) / 2));
        }

        /// <summary>The edited settings (valid after the dialog returned OK).</summary>
        public Settings Result { get; private set; }

        public bool AutostartWanted { get { return _autostart.Checked; } }

        /// <summary>
        /// Called while this dialog is open and one of the registered hotkeys is pressed:
        /// the key press belongs to the hotkey field being edited, not to a new capture.
        /// </summary>
        public void OfferHotkey(Hotkey hotkey)
        {
            var box = ActiveControl as HotkeyBox;
            if (box != null) box.Offer(hotkey);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // The automatic size assumes the title bar and frame of the primary monitor. On a
            // monitor with larger scaling Windows draws them bigger, which would cut off the
            // bottom row. Reserve the difference so the content always fits.
            Size assumedFrame = SizeFromClientSize(Size.Empty);
            Size realFrame = Size - ClientSize;
            int extraWidth = Math.Max(0, realFrame.Width - assumedFrame.Width);
            int extraHeight = Math.Max(0, realFrame.Height - assumedFrame.Height);
            if (extraWidth > 0 || extraHeight > 0)
            {
                Padding = new Padding(Padding.Left, Padding.Top, Padding.Right + extraWidth, Padding.Bottom + extraHeight);
            }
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
                _boldFont.Dispose();
                Font.Dispose();
            }
            base.Dispose(disposing);
        }

        private int Px(int designPixels) { return Ui.Px(_screen, designPixels); }

        private Control Prepare(HotkeyBox box, Hotkey value)
        {
            box.Value = value;
            box.Width = Px(260);
            box.Margin = new Padding(Px(3), Px(4), Px(3), Px(4));
            box.Rejected += text =>
            {
                _hotkeyHint.ForeColor = Color.FromArgb(180, 40, 30);
                _hotkeyHint.Text = text + L.T(
                    " geht nicht: Diese Kombination wird beim Schreiben oder von Windows gebraucht. Bitte z. B. mit Strg und Umschalt kombinieren.",
                    " is not possible: that combination is needed for typing or by Windows. Please combine it with e.g. Ctrl and Shift.");
            };
            box.ValueChanged += (s, e) =>
            {
                _hotkeyHint.ForeColor = SystemColors.GrayText;
                _hotkeyHint.Text = _hotkeyHintText;
            };
            return box;
        }

        private void Prepare(CheckBox box, string text, bool isChecked)
        {
            box.Text = text;
            box.Checked = isChecked;
            box.AutoSize = true;
            box.UseMnemonic = false;
            box.Margin = new Padding(Px(3), Px(4), Px(3), Px(2));
        }

        private void AddHeading(TableLayoutPanel layout, string text, bool first = false)
        {
            var label = new Label { Text = text, Font = _boldFont, AutoSize = true, UseMnemonic = false, Margin = new Padding(0, first ? 0 : Px(16), 0, Px(4)) };
            AddWide(layout, label);
        }

        private void AddRow(TableLayoutPanel layout, string text, Control control)
        {
            var label = new Label { Text = text, AutoSize = true, UseMnemonic = false, Anchor = AnchorStyles.Left, Margin = new Padding(Px(3), 0, Px(10), 0) };
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(control, 1, row);
        }

        private static void AddWide(TableLayoutPanel layout, Control control)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(control, 0, row);
            layout.SetColumnSpan(control, 2);
        }

        private void ShowFolder()
        {
            _folder.Text = _chosenFolder.Length > 0 ? _chosenFolder : _defaultFolder;
        }

        private void ChooseFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.T("Ordner, in dem Screenshots gespeichert werden:", "Folder to save screenshots in:");
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = _folder.Text;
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
            result.AfterCapture = (AfterCapture)Math.Max(0, _afterCapture.SelectedIndex);
            result.ClosePreviewAfterAction = _closePreview.Checked;
            result.SaveFolder = _chosenFolder;
            result.FullScreenMode = (FullScreenMode)Math.Max(0, _fullScreenMode.SelectedIndex);
            result.PrintWithoutDialog = _printDirectly.Checked;
            result.Normalize();

            Result = result;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
