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
    /// Opens each window once and saves a picture of it. That catches layout code that
    /// throws, and the pictures (uploaded by CI) show how the windows really look on Windows.
    /// </summary>
    public class WindowTests
    {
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

        private static void ShowAndSave(Form form, string name)
        {
            form.Show();
            Application.DoEvents();
            using (var picture = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(picture, new Rectangle(Point.Empty, form.Size));
                picture.Save(Path.Combine(OutputFolder, name + ".png"), ImageFormat.Png);
            }
            AssertEverythingIsVisible(form, form);
            form.Close();
            Application.DoEvents();
        }

        /// <summary>No button, label or field may be cut off or pushed outside the window.</summary>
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
                graphics.DrawString("Example window", SystemFonts.CaptionFont, Brushes.Black, 92, 70);
            }
            return bitmap;
        }

        [Fact]
        public void Preview_window_opens()
        {
            Sta.Run(() =>
            {
                var settings = new Settings();
                var form = new PreviewForm(FakeScreen(new Size(640, 400)), () => settings, new OutputActions(() => settings), Screen.PrimaryScreen!);
                ShowAndSave(form, "preview");
            });
        }

        [Fact]
        public void Settings_window_opens_and_returns_what_was_shown()
        {
            Sta.Run(() =>
            {
                var settings = new Settings { AfterCapture = AfterCapture.Save, PrintWithoutDialog = true };
                using (var form = new SettingsForm(settings, @"C:\Users\Example\Pictures\Screenshots", false, Screen.PrimaryScreen!))
                {
                    ShowAndSave(form, "settings");
                    Assert.Equal(settings.Serialize(), form.Result.Serialize());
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
                    overlay.Show();
                    Application.DoEvents();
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
                    Application.DoEvents();
                }
            });
        }
    }
}
