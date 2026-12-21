using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using Screenshot.Core;
using Xunit;

namespace Screenshot.Windows.Tests
{
    /// <summary>Windows forms, the clipboard and hotkeys need a single-threaded apartment.</summary>
    internal static class Sta
    {
        static Sta()
        {
            // SCREENSHOT_TEST_LANGUAGE=de runs the tests with the German interface, whose
            // texts are longer than the English ones - the layout has to hold for both.
            string? language = Environment.GetEnvironmentVariable("SCREENSHOT_TEST_LANGUAGE");
            if (!string.IsNullOrEmpty(language))
            {
                var culture = new System.Globalization.CultureInfo(language);
                System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
            }
        }

        public static void Run(Action action)
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception e) { failure = e; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    public sealed class TempFolder : IDisposable
    {
        public TempFolder()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "screenshot-tests-" + Guid.NewGuid().ToString("N"));
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
        }
    }

    public class ScreenCaptureTests
    {
        [Fact]
        public void Capture_covers_all_monitors()
        {
            Rectangle bounds;
            using (var screen = ScreenCapture.CaptureVirtualScreen(out bounds))
            {
                Assert.Equal(SystemInformation.VirtualScreen, bounds);
                Assert.Equal(bounds.Size, screen.Size);
            }
        }

        [Fact]
        public void Crop_cuts_out_the_requested_pixels()
        {
            using (var screen = new Bitmap(200, 100, PixelFormat.Format32bppRgb))
            {
                screen.SetPixel(60, 30, Color.Red);
                var screenBounds = new Rectangle(-50, -20, 200, 100);   // a monitor left of / above the primary one

                using (var piece = ScreenCapture.Crop(screen, screenBounds, new Rectangle(10, 10, 20, 10)))
                {
                    Assert.NotNull(piece);
                    Assert.Equal(new Size(20, 10), piece!.Size);
                    Assert.Equal(Color.Red.ToArgb(), piece.GetPixel(0, 0).ToArgb());
                }
            }
        }

        [Fact]
        public void Crop_keeps_only_the_part_on_screen_and_returns_null_for_none()
        {
            using (var screen = new Bitmap(200, 100, PixelFormat.Format32bppRgb))
            {
                var screenBounds = new Rectangle(0, 0, 200, 100);
                using (var piece = ScreenCapture.Crop(screen, screenBounds, new Rectangle(150, 50, 500, 500)))
                {
                    Assert.Equal(new Size(50, 50), piece!.Size);
                }
                Assert.Null(ScreenCapture.Crop(screen, screenBounds, new Rectangle(1000, 1000, 10, 10)));
            }
        }

        [Fact]
        public void Listing_windows_and_measuring_the_active_one_does_not_fail()
        {
            foreach (var window in WindowFinder.VisibleWindows())
            {
                Assert.True(window.Width > 0 && window.Height > 0);
            }
            WindowFinder.GetBounds(NativeMethods.GetForegroundWindow());
            Assert.True(WindowFinder.GetBounds(IntPtr.Zero).IsEmpty);
        }
    }

    public class HotkeyManagerTests
    {
        private static readonly Hotkey Unusual = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, 0x87);   // F24

        [Fact]
        public void A_free_hotkey_registers_and_a_taken_one_is_reported()
        {
            Sta.Run(() =>
            {
                using (var first = new HotkeyManager())
                using (var second = new HotkeyManager())
                {
                    Assert.True(first.Register(1, Unusual));
                    Assert.False(second.Register(1, Unusual));

                    first.Unregister(1);
                    Assert.True(second.Register(1, Unusual));
                }
            });
        }

        [Fact]
        public void An_unsafe_hotkey_is_never_registered()
        {
            Sta.Run(() =>
            {
                using (var manager = new HotkeyManager())
                {
                    Assert.False(manager.Register(1, new Hotkey(HotkeyModifiers.Control, 'C')));
                    Assert.True(manager.Register(1, Hotkey.None));
                }
            });
        }
    }

    public class OutputActionsTests
    {
        private static Bitmap Sample()
        {
            var bitmap = new Bitmap(64, 48, PixelFormat.Format32bppRgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.SteelBlue);
                graphics.FillRectangle(Brushes.Orange, 8, 8, 20, 10);
            }
            return bitmap;
        }

        [Fact]
        public void Save_writes_a_png_into_the_chosen_folder_without_overwriting()
        {
            using (var folder = new TempFolder())
            using (var image = Sample())
            {
                var settings = new Settings { SaveFolder = folder.Path };
                var actions = new OutputActions(() => settings);

                string? first = actions.Save(image, null);
                string? second = actions.Save(image, null);

                Assert.NotNull(first);
                Assert.NotNull(second);
                Assert.NotEqual(first, second);
                Assert.Equal(folder.Path, Path.GetDirectoryName(first));
                using (var loaded = Image.FromFile(first!))
                {
                    Assert.Equal(ImageFormat.Png.Guid, loaded.RawFormat.Guid);
                    Assert.Equal(image.Size, loaded.Size);
                }
            }
        }

        [Fact]
        public void Without_a_chosen_folder_screenshots_go_to_pictures_screenshots()
        {
            var actions = new OutputActions(() => new Settings());
            Assert.Equal(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots"),
                actions.SaveFolder);
        }

        [Fact]
        public void Copy_puts_the_picture_on_the_clipboard()
        {
            Sta.Run(() =>
            {
                using (var image = Sample())
                {
                    var actions = new OutputActions(() => new Settings());
                    Assert.True(actions.Copy(image, null));

                    using (var pasted = Clipboard.GetImage())
                    {
                        Assert.NotNull(pasted);
                        Assert.Equal(image.Size, pasted!.Size);
                        Assert.Equal(Color.Orange.ToArgb(), ((Bitmap)pasted).GetPixel(10, 10).ToArgb());
                    }
                    Clipboard.Clear();
                }
            });
        }
    }

    /// <summary>
    /// Opens each window in the light and in the dark theme and saves a picture of it, taken
    /// from the real screen. That catches layout code that throws or pushes controls out of
    /// the window, and the pictures show how the windows really look on Windows.
    /// </summary>
    public class WindowTests
    {
        public static IEnumerable<object[]> Themes()
        {
            yield return new object[] { "light" };
            yield return new object[] { "dark" };
        }

        private static Palette PaletteOf(string theme)
        {
            return theme == "dark" ? Palette.Dark : Palette.Light;
        }

        private static string OutputFolder
        {
            get
            {
                string folder = Environment.GetEnvironmentVariable("SCREENSHOT_TEST_OUTPUT")
                    ?? Path.Combine(Path.GetTempPath(), "screenshot-test-output");
                Directory.CreateDirectory(folder);
                return folder;
            }
        }

        private static void Pump(int milliseconds)
        {
            var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < until)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        /// <summary>Photographs a part of the real screen.</summary>
        private static void SaveScreen(Rectangle area, string name)
        {
            area.Intersect(SystemInformation.VirtualScreen);
            if (area.Width <= 0 || area.Height <= 0) return;
            using (var picture = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
            {
                using (var graphics = Graphics.FromImage(picture))
                {
                    graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
                }
                picture.Save(Path.Combine(OutputFolder, name + ".png"), ImageFormat.Png);
            }
        }

        /// <summary>A plain surface behind the window being photographed, so the pictures show nothing else.</summary>
        private static Form ShowBackdrop(bool dark)
        {
            var backdrop = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                Bounds = SystemInformation.VirtualScreen,
                BackColor = dark ? Color.FromArgb(52, 58, 66) : Color.FromArgb(203, 213, 224),
            };
            backdrop.Show();
            Pump(100);
            return backdrop;
        }

        private static void ShowAndSave(Form form, string name)
        {
            using (ShowBackdrop(name.EndsWith("dark", StringComparison.Ordinal)))
            {
                form.Show();
                Pump(300);
                SaveScreen(Rectangle.Inflate(form.Bounds, 12, 12), name);
                AssertEverythingIsVisible(form, form);
                form.Close();
                Pump(50);
            }
        }

        /// <summary>No button, switch or field may be cut off or pushed outside the window.</summary>
        private static void AssertEverythingIsVisible(Form form, Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (!child.Visible) continue;
                var bounds = form.RectangleToClient(child.RectangleToScreen(child.ClientRectangle));
                Assert.True(bounds.Width > 0 && bounds.Height > 0, child.GetType().Name + " '" + child.Text + "' has no size");
                Assert.True(form.ClientRectangle.Contains(bounds),
                    child.GetType().Name + " '" + child.Text + "' at " + bounds + " lies outside the window " + form.ClientRectangle);
                AssertEverythingIsVisible(form, child);
            }
        }

        private static Bitmap FakeScreen(Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppRgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.FromArgb(58, 110, 165));
                graphics.FillRectangle(Brushes.WhiteSmoke, 80, 60, 500, 320);
                graphics.FillRectangle(Brushes.SteelBlue, 80, 60, 500, 28);
                graphics.DrawString("Example window", SystemFonts.CaptionFont, Brushes.White, 90, 65);
                graphics.DrawString("Lorem ipsum dolor sit amet, consectetur adipiscing elit.", SystemFonts.MessageBoxFont, Brushes.Black, 96, 110);
            }
            return bitmap;
        }

        [Theory]
        [MemberData(nameof(Themes))]
        public void Preview_window_opens(string theme)
        {
            Sta.Run(() =>
            {
                var settings = new Settings();
                var form = new PreviewForm(FakeScreen(new Size(660, 440)), () => settings, new OutputActions(() => settings), Screen.PrimaryScreen!, PaletteOf(theme));
                ShowAndSave(form, "preview-" + theme);
            });
        }

        [Fact]
        public void Preview_of_a_tiny_capture_still_shows_all_buttons()
        {
            Sta.Run(() =>
            {
                var settings = new Settings();
                var form = new PreviewForm(FakeScreen(new Size(40, 24)), () => settings, new OutputActions(() => settings), Screen.PrimaryScreen!, Palette.Light);
                ShowAndSave(form, "preview-tiny");
            });
        }

        [Theory]
        [MemberData(nameof(Themes))]
        public void Settings_window_opens_and_returns_what_was_shown(string theme)
        {
            Sta.Run(() =>
            {
                var settings = new Settings { AfterCapture = AfterCapture.Save, PrintWithoutDialog = true };
                using (var form = new SettingsForm(settings, @"C:\Users\Example\Pictures\Screenshots", false, Screen.PrimaryScreen!, PaletteOf(theme)))
                {
                    ShowAndSave(form, "settings-" + theme);
                    Assert.Equal(settings.Serialize(), form.Result.Serialize());
                }
            });
        }

        /// <summary>A working area of the given size (in pixels at 100 %) on the primary monitor.</summary>
        private static Rectangle WorkingArea(int width, int height)
        {
            float scale = Ui.Scale(Screen.PrimaryScreen!);
            var origin = Screen.PrimaryScreen!.WorkingArea.Location;
            return new Rectangle(origin.X, origin.Y, (int)(width * scale), (int)(height * scale));
        }

        [Fact]
        public void Settings_window_fits_a_full_hd_laptop_at_150_percent_without_scrolling()
        {
            Sta.Run(() =>
            {
                // 1920 x 1080 at 150 % leaves the room of 1280 x 688 at 100 % above the taskbar.
                var area = WorkingArea(1280, 688);
                using (var form = new SettingsForm(new Settings(), @"C:\Users\Example\Pictures\Screenshots", false, Screen.PrimaryScreen!, Palette.Light, area))
                {
                    form.Show();
                    Pump(100);
                    Assert.False(form.IsScrolling);
                    Assert.True(form.Height <= area.Height, "settings window is " + form.Height + " high, the screen has " + area.Height);
                    AssertEverythingIsVisible(form, form);
                    form.Close();
                }
            });
        }

        [Theory]
        [MemberData(nameof(Themes))]
        public void Settings_window_scrolls_instead_of_being_cut_off_on_a_small_screen(string theme)
        {
            Sta.Run(() =>
            {
                // 1366 x 768 at 125 % leaves about 1093 x 582.
                var area = WorkingArea(1093, 582);
                using (ShowBackdrop(theme == "dark"))
                using (var form = new SettingsForm(new Settings(), @"C:\Users\Example\Pictures\Screenshots", false, Screen.PrimaryScreen!, PaletteOf(theme), area))
                {
                    form.Show();
                    Pump(300);
                    SaveScreen(Rectangle.Inflate(form.Bounds, 12, 12), "settings-small-" + theme);

                    Assert.True(form.IsScrolling);
                    Assert.True(form.Bottom <= area.Bottom && form.Top >= area.Top, "window " + form.Bounds + " does not fit " + area);
                    var save = (Control)form.AcceptButton!;
                    var saveBounds = form.RectangleToClient(save.RectangleToScreen(save.ClientRectangle));
                    Assert.True(form.ClientRectangle.Contains(saveBounds), "the Save button at " + saveBounds + " is outside " + form.ClientRectangle);
                    form.Close();
                }
            });
        }

        [Theory]
        [MemberData(nameof(Themes))]
        public void Welcome_window_opens(string theme)
        {
            Sta.Run(() =>
            {
                using (var form = new WelcomeForm(new Settings(), new List<string>(), true, Screen.PrimaryScreen!, PaletteOf(theme)))
                {
                    ShowAndSave(form, "welcome-" + theme);
                }
            });
        }

        [Fact]
        public void Confirmation_popup_appears_and_can_be_removed()
        {
            Sta.Run(() =>
            {
                using (ShowBackdrop(dark: false))
                {
                    ToastForm.Show("Gespeichert: Screenshot_2026-12-21_14-29-54.png", "Klicken, um den Ordner zu öffnen", () => { });
                    Pump(400);
                    Form? toast = null;
                    foreach (Form form in Application.OpenForms)
                    {
                        if (form is ToastForm) toast = form;
                    }
                    Assert.NotNull(toast);
                    SaveScreen(Rectangle.Inflate(toast!.Bounds, 24, 24), "toast");

                    Assert.True(ToastForm.CloseCurrent());
                    Pump(50);
                    Assert.False(ToastForm.CloseCurrent());
                }
            });
        }

        [Theory]
        [MemberData(nameof(Themes))]
        public void Menu_opens_in_the_program_style(string theme)
        {
            Sta.Run(() =>
            {
                var palette = PaletteOf(theme);
                float scale = Ui.Scale(Screen.PrimaryScreen!);
                using (var font = Ui.Font(Screen.PrimaryScreen!, 9.5f))
                using (var menu = new ContextMenuStrip())
                {
                    var region = new ToolStripMenuItem("Bereich oder Fenster auswählen") { ShortcutKeyDisplayString = "Druck" };
                    var screen = new ToolStripMenuItem("Ganzen Bildschirm aufnehmen") { ShortcutKeyDisplayString = "Strg+Druck" };
                    var settings = new ToolStripMenuItem("Einstellungen …");
                    menu.Items.AddRange(new ToolStripItem[] { region, screen, new ToolStripSeparator(), settings });
                    Screenshot.Look.MenuStyle.Apply(menu, palette, scale, font);
                    Screenshot.Look.MenuStyle.SetIcon(region, Screenshot.Look.IconKind.Region, palette, scale);
                    Screenshot.Look.MenuStyle.SetIcon(screen, Screenshot.Look.IconKind.Screen, palette, scale);
                    Screenshot.Look.MenuStyle.SetIcon(settings, Screenshot.Look.IconKind.Settings, palette, scale);

                    using (ShowBackdrop(theme == "dark"))
                    {
                        menu.AutoClose = false;   // a menu normally closes itself when its program is not in front
                        menu.Show(new Point(120, 120));
                        Pump(300);
                        Assert.True(menu.Width > 100 && menu.Height > 60);
                        SaveScreen(new Rectangle(90, 90, menu.Width + 60, menu.Height + 60), "menu-" + theme);
                        menu.Close();
                        Pump(50);
                    }
                }
            });
        }

        [Fact]
        public void Selection_overlay_opens_over_the_whole_screen()
        {
            Sta.Run(() =>
            {
                var bounds = SystemInformation.VirtualScreen;
                using (var screen = FakeScreen(bounds.Size))
                using (var overlay = new RegionOverlay(screen, bounds, new List<Rectangle> { new Rectangle(bounds.X + 80, bounds.Y + 60, 500, 320) }))
                {
                    Cursor.Position = new Point(bounds.X + 300, bounds.Y + 200);   // over the example window
                    overlay.Show();
                    Pump(300);
                    Assert.Equal(bounds, overlay.Bounds);
                    using (var picture = new Bitmap(overlay.Width, overlay.Height))
                    {
                        overlay.DrawToBitmap(picture, new Rectangle(Point.Empty, overlay.Size));
                        picture.Save(Path.Combine(OutputFolder, "overlay.png"), ImageFormat.Png);

                        // The frozen screen is shown dimmed: clearly darker than the original, but not black.
                        Color original = screen.GetPixel(screen.Width - 5, screen.Height - 5);
                        Color shown = picture.GetPixel(picture.Width - 5, picture.Height - 5);
                        Assert.True(shown.B < original.B && shown.B > 20, "expected a dimmed copy of the screen, got " + shown);
                    }
                    overlay.Close();
                    Pump(50);
                }
            });
        }
    }
}
