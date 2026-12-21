using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Screenshot.Core;
using Xunit;

namespace Screenshot.Windows.Tests
{
    /// <summary>
    /// Runs the whole program the way a user does: press the hotkey on the (simulated)
    /// keyboard, wait for the preview, click "Save", find the PNG in the folder.
    /// </summary>
    public class EndToEndTests
    {
        private const byte VkControl = 0x11, VkMenu = 0x12, VkShift = 0x10, VkF23 = 0x86;
        private const uint KeyUp = 0x0002;

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private static void Press(params byte[] keys)
        {
            foreach (byte key in keys) keybd_event(key, 0, 0, UIntPtr.Zero);
            foreach (byte key in keys.Reverse()) keybd_event(key, 0, KeyUp, UIntPtr.Zero);
        }

        private static T? WaitFor<T>(Func<T?> probe, int milliseconds) where T : class
        {
            var deadline = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                var found = probe();
                if (found != null) return found;
                Thread.Sleep(20);
            }
            return null;
        }

        private static Button FindButton(Control parent, string text)
        {
            foreach (Control child in parent.Controls)
            {
                var button = child as Button;
                if (button != null && button.Text.Contains(text)) return button;
                if (child.HasChildren)
                {
                    try { return FindButton(child, text); }
                    catch (InvalidOperationException) { }
                }
            }
            throw new InvalidOperationException("No button containing '" + text + "'");
        }

        [Fact]
        public void A_hotkey_pressed_while_a_dialog_of_the_program_is_open_does_not_start_a_capture()
        {
            Sta.Run(() =>
            {
                using (var folder = new TempFolder())
                {
                    string settingsFile = Path.Combine(folder.Path, "settings.ini");
                    SettingsStore.Save(settingsFile, new Settings
                    {
                        RegionHotkey = Hotkey.None,
                        WindowHotkey = Hotkey.None,
                        FullScreenHotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, VkF23),
                        WelcomeShown = true,
                    });

                    using (var app = new TrayApp(settingsFile))
                    {
                        using (ModalGuard.Enter())   // what every message box, the print and the settings dialog do
                        {
                            Press(VkControl, VkMenu, VkShift, VkF23);
                            Assert.Null(WaitFor(() => Application.OpenForms.OfType<PreviewForm>().FirstOrDefault(), 1500));
                        }

                        Press(VkControl, VkMenu, VkShift, VkF23);
                        var preview = WaitFor(() => Application.OpenForms.OfType<PreviewForm>().FirstOrDefault(), 15000);
                        Assert.True(preview != null, "captures must work again once the dialog is closed");
                        preview!.Close();
                        Application.DoEvents();
                    }
                }
            });
        }

        [Fact]
        public void Hotkey_then_save_puts_a_picture_of_the_screen_into_the_folder()
        {
            Sta.Run(() =>
            {
                using (var folder = new TempFolder())
                {
                    string pictures = Path.Combine(folder.Path, "pictures");
                    string settingsFile = Path.Combine(folder.Path, "settings.ini");
                    SettingsStore.Save(settingsFile, new Settings
                    {
                        RegionHotkey = Hotkey.None,
                        WindowHotkey = Hotkey.None,
                        FullScreenHotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, VkF23),
                        FullScreenMode = FullScreenMode.AllMonitors,
                        SaveFolder = pictures,
                        WelcomeShown = true,
                    });

                    using (var app = new TrayApp(settingsFile))
                    {
                        Press(VkControl, VkMenu, VkShift, VkF23);

                        var preview = WaitFor(() => Application.OpenForms.OfType<PreviewForm>().FirstOrDefault(), 15000);
                        Assert.True(preview != null, "the preview did not appear after pressing the hotkey");

                        FindButton(preview!, L.T("Speichern", "Save")).PerformClick();

                        var file = WaitFor(() => Directory.Exists(pictures) ? Directory.GetFiles(pictures, "*.png").FirstOrDefault() : null, 5000);
                        Assert.True(file != null, "no PNG was written");
                        Assert.Null(Application.OpenForms.OfType<PreviewForm>().FirstOrDefault());   // closes after the action

                        using (var saved = Image.FromFile(file!))
                        {
                            Assert.Equal(SystemInformation.VirtualScreen.Size, saved.Size);
                        }

                        foreach (var form in Application.OpenForms.Cast<Form>().ToList()) form.Close();   // the confirmation
                        Application.DoEvents();
                    }
                }
            });
        }
    }
}
