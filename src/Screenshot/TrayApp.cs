using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;
using Timer = System.Windows.Forms.Timer;

namespace Screenshot
{
    internal enum CaptureMode { Region = 1, Window = 2, FullScreen = 3 }

    /// <summary>The program itself: an icon in the notification area, three hotkeys, and the capture sequence.</summary>
    internal sealed class TrayApp : ApplicationContext
    {
        private readonly string _settingsPath;

        private readonly HotkeyManager _hotkeys = new HotkeyManager();
        private readonly NotifyIcon _tray = new NotifyIcon();
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly ToolStripMenuItem _regionItem;
        private readonly ToolStripMenuItem _fullScreenItem;
        private readonly ToolStripMenuItem _folderItem;
        private readonly ToolStripMenuItem _settingsItem;
        private readonly ToolStripMenuItem _exitItem;
        private Font? _menuFont;
        private readonly Timer _startTimer = new Timer { Interval = 300 };
        private readonly Icon _icon = AppIcon.Load(SystemInformation.SmallIconSize);
        private readonly OutputActions _actions;

        private Settings _settings;
        private List<string> _unavailableHotkeys = new List<string>();
        private CaptureMode? _pendingCapture;
        private PreviewForm? _preview;
        private SettingsForm? _settingsForm;
        private bool _busy;

        public TrayApp()
            : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Screenshot", "settings.ini"))
        {
        }

        /// <param name="settingsPath">The settings file to read and write.</param>
        public TrayApp(string settingsPath)
        {
            _settingsPath = settingsPath;
            _settings = SettingsStore.Load(_settingsPath);
            _actions = new OutputActions(() => _settings);

            _regionItem = new ToolStripMenuItem(L.T("Bereich oder Fenster auswählen", "Select an area or a window"), null,
                (s, e) => CaptureSoon(CaptureMode.Region));
            _fullScreenItem = new ToolStripMenuItem(L.T("Ganzen Bildschirm aufnehmen", "Capture the whole screen"), null,
                (s, e) => CaptureSoon(CaptureMode.FullScreen));
            _folderItem = new ToolStripMenuItem(L.T("Speicherordner öffnen", "Open the save folder"), null, (s, e) => _actions.OpenFolder(null));
            _settingsItem = new ToolStripMenuItem(L.T("Einstellungen …", "Settings …"), null, (s, e) => ShowSettings());
            _exitItem = new ToolStripMenuItem(L.T("Beenden", "Exit"), null, (s, e) => ExitThread());
            _menu.Items.AddRange(new ToolStripItem[]
            {
                _regionItem, _fullScreenItem, new ToolStripSeparator(), _folderItem, _settingsItem, new ToolStripSeparator(), _exitItem,
            });
            _menu.Opening += (s, e) => StyleMenu();
            StyleMenu();

            _tray.Icon = _icon;
            _tray.Text = "Screenshot";
            _tray.ContextMenuStrip = _menu;
            _tray.MouseUp += OnTrayMouseUp;
            _tray.BalloonTipClicked += (s, e) => ShowSettings();
            _tray.Visible = true;

            _hotkeys.Pressed += OnHotkey;
            RegisterHotkeys();

            // Anything that opens a window waits until the message loop is running.
            _startTimer.Tick += OnStartTimer;
            _startTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _hotkeys.Dispose();
                _menu.Dispose();
                if (_menuFont != null) _menuFont.Dispose();
                _startTimer.Dispose();
                _icon.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------------------------------------------------------------- start-up

        private void OnStartTimer(object? sender, EventArgs e)
        {
            _startTimer.Stop();

            if (_pendingCapture.HasValue)
            {
                var mode = _pendingCapture.Value;
                _pendingCapture = null;
                Capture(mode);
                return;
            }

            if (!_settings.WelcomeShown)
            {
                _settings.WelcomeShown = true;
                SaveSettings();
                bool printScreenReserved = PrintScreenConflict.Concerns(_settings) && WindowsPrintScreenKey.ReservedBySnippingTool;
                using (ModalGuard.Enter())
                using (var welcome = new WelcomeForm(_settings, _unavailableHotkeys, printScreenReserved, Ui.ScreenWithCursor()))
                {
                    welcome.ShowDialog();
                }
            }
            else if (_unavailableHotkeys.Count > 0)
            {
                _tray.ShowBalloonTip(10000, "Screenshot", UnavailableText() + " " + L.T("Hier klicken, um sie zu ändern.", "Click here to change them."), ToolTipIcon.Warning);
            }
        }

        private string UnavailableText()
        {
            return L.T("Diese Tastenkürzel sind schon von einem anderen Programm belegt: ",
                       "These hotkeys are already taken by another program: ")
                + string.Join(", ", _unavailableHotkeys) + ".";
        }

        // ---------------------------------------------------------------- hotkeys and menu

        /// <summary>Dresses the menu for the current Windows theme and the monitor it opens on.</summary>
        private void StyleMenu()
        {
            var screen = Ui.ScreenWithCursor();
            var palette = Theme.Detect();
            float scale = Ui.Scale(screen);

            var previousFont = _menuFont;
            _menuFont = Ui.Font(screen, 9.5f);
            MenuStyle.Apply(_menu, palette, scale, _menuFont);
            if (previousFont != null) previousFont.Dispose();

            MenuStyle.SetIcon(_regionItem, IconKind.Region, palette, scale);
            MenuStyle.SetIcon(_fullScreenItem, IconKind.Screen, palette, scale);
            MenuStyle.SetIcon(_folderItem, IconKind.Folder, palette, scale);
            MenuStyle.SetIcon(_settingsItem, IconKind.Settings, palette, scale);
            MenuStyle.SetIcon(_exitItem, IconKind.Exit, palette, scale);
        }

        private void RegisterHotkeys()
        {
            _unavailableHotkeys = new List<string>();
            Register(CaptureMode.Region, _settings.RegionHotkey);
            Register(CaptureMode.Window, _settings.WindowHotkey);
            Register(CaptureMode.FullScreen, _settings.FullScreenHotkey);

            _regionItem.ShortcutKeyDisplayString = MenuText(_settings.RegionHotkey);
            _fullScreenItem.ShortcutKeyDisplayString = MenuText(_settings.FullScreenHotkey);
        }

        private void Register(CaptureMode mode, Hotkey hotkey)
        {
            if (!_hotkeys.Register((int)mode, hotkey)) _unavailableHotkeys.Add(hotkey.ToDisplayString(L.German));
        }

        private string MenuText(Hotkey hotkey)
        {
            string text = hotkey.ToDisplayString(L.German);
            return hotkey.IsEmpty || _unavailableHotkeys.Contains(text) ? "" : text;
        }

        private void OnHotkey(int id)
        {
            if (id < (int)CaptureMode.Region || id > (int)CaptureMode.FullScreen) return;
            var mode = (CaptureMode)id;

            // While a hotkey is being chosen, pressing a registered one means "use this", not "capture".
            if (_settingsForm != null)
            {
                _settingsForm.OfferHotkey(HotkeyFor(mode));
                return;
            }
            Capture(mode);
        }

        private Hotkey HotkeyFor(CaptureMode mode)
        {
            switch (mode)
            {
                case CaptureMode.Region: return _settings.RegionHotkey;
                case CaptureMode.Window: return _settings.WindowHotkey;
                default: return _settings.FullScreenHotkey;
            }
        }

        private void OnTrayMouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            // Left click opens the same menu as right click.
            var show = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            if (show != null) show.Invoke(_tray, null);
            else _menu.Show(Cursor.Position);
        }

        /// <summary>Starts a capture from the menu, once the menu itself has disappeared from the screen.</summary>
        private void CaptureSoon(CaptureMode mode)
        {
            _pendingCapture = mode;
            _startTimer.Stop();
            _startTimer.Start();
        }

        // ---------------------------------------------------------------- capturing

        private void Capture(CaptureMode mode)
        {
            if (_busy || ModalGuard.IsOpen) return;
            _busy = true;
            try
            {
                // The program's own windows do not belong in the picture: a new capture replaces
                // the previous preview, and the "copied / saved" confirmation is taken away.
                bool closedSomething = ToastForm.CloseCurrent();
                if (_preview != null)
                {
                    _preview.Close();
                    closedSomething = true;
                }
                if (closedSomething)
                {
                    Application.DoEvents();
                    Thread.Sleep(350);   // window close animation
                }

                IntPtr activeWindow = NativeMethods.GetForegroundWindow();
                Rectangle screenBounds;
                using (Bitmap screen = ScreenCapture.CaptureVirtualScreen(out screenBounds))
                {
                    Rectangle area;
                    switch (mode)
                    {
                        case CaptureMode.Window:
                            area = WindowFinder.GetBounds(activeWindow);
                            if (area.IsEmpty) area = Ui.ScreenWithCursor().Bounds;
                            break;

                        case CaptureMode.FullScreen:
                            area = _settings.FullScreenMode == FullScreenMode.AllMonitors ? screenBounds : Ui.ScreenWithCursor().Bounds;
                            break;

                        default:
                            using (var overlay = new RegionOverlay(screen, screenBounds, WindowFinder.VisibleWindows()))
                            {
                                if (overlay.ShowDialog() != DialogResult.OK) return;
                                area = overlay.SelectedArea;
                            }
                            break;
                    }

                    Bitmap? image = ScreenCapture.Crop(screen, screenBounds, area);
                    if (image != null) Deliver(image);
                }
            }
            catch (Exception e) when (e is Win32Exception || e is ExternalException || e is ArgumentException || e is InvalidOperationException)
            {
                // Typically the locked screen or a Windows security prompt, which programs may not photograph.
                OutputActions.ShowError(null, L.T("Die Aufnahme ist nicht möglich:", "The screenshot could not be taken:") + "\n" + e.Message);
            }
            finally
            {
                _busy = false;
            }
        }

        private void Deliver(Bitmap image)
        {
            switch (_settings.AfterCapture)
            {
                case AfterCapture.Copy:
                    using (image)
                    {
                        if (_actions.Copy(image, null)) ToastForm.Show(L.T("In die Zwischenablage kopiert", "Copied to the clipboard"));
                    }
                    break;

                case AfterCapture.Save:
                    using (image)
                    {
                        string? path = _actions.Save(image, null);
                        if (path != null) ShowDone(L.T("Gespeichert: ", "Saved: ") + Path.GetFileName(path), path);
                    }
                    break;

                case AfterCapture.Print:
                    using (image)
                    {
                        if (_actions.Print(image, null)) ToastForm.Show(L.T("An den Drucker gesendet", "Sent to the printer"));
                    }
                    break;

                default:
                    var preview = new PreviewForm(image, () => _settings, _actions, Ui.ScreenWithCursor());   // owns the image
                    preview.Completed += ShowDone;
                    preview.FormClosed += (s, e) =>
                    {
                        if (ReferenceEquals(_preview, s)) _preview = null;
                    };
                    _preview = preview;
                    preview.Show();
                    break;
            }
        }

        private void ShowDone(string message, string? savedFile)
        {
            if (savedFile == null) ToastForm.Show(message);
            else ToastForm.Show(message, L.T("Klicken, um den Ordner zu öffnen", "Click to open the folder"), () => _actions.OpenFolder(savedFile));
        }

        // ---------------------------------------------------------------- settings

        private void ShowSettings()
        {
            if (_settingsForm != null)
            {
                _settingsForm.Activate();
                return;
            }

            using (var form = new SettingsForm(_settings, _actions.SaveFolder, Autostart.IsEnabled, Ui.ScreenWithCursor()))
            {
                _settingsForm = form;
                DialogResult result;
                try
                {
                    using (ModalGuard.Enter()) result = form.ShowDialog();
                }
                finally
                {
                    _settingsForm = null;
                }
                if (result != DialogResult.OK) return;

                _settings = form.Result;
                SaveSettings();
                RegisterHotkeys();

                try
                {
                    if (form.AutostartWanted != Autostart.IsEnabled) Autostart.Set(form.AutostartWanted);
                }
                catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException || e is IOException)
                {
                    OutputActions.ShowError(null, L.T("Der automatische Start konnte nicht geändert werden:", "Starting with Windows could not be changed:") + "\n" + e.Message);
                }

                if (_unavailableHotkeys.Count > 0) OutputActions.ShowError(null, UnavailableText());
            }
        }

        private void SaveSettings()
        {
            try
            {
                SettingsStore.Save(_settingsPath, _settings);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException || e is System.Security.SecurityException)
            {
                OutputActions.ShowError(null, L.T("Die Einstellungen konnten nicht gespeichert werden:", "The settings could not be saved:") + "\n" + e.Message);
            }
        }
    }
}
