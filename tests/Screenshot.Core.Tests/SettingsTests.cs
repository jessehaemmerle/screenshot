using Xunit;

namespace Screenshot.Core.Tests
{
    public class SettingsTests
    {
        private static Hotkey Key(string text)
        {
            Assert.True(Hotkey.TryParse(text, out var hotkey));
            return hotkey;
        }

        [Fact]
        public void Defaults_use_the_print_screen_key_and_show_the_preview()
        {
            var settings = new Settings();
            Assert.Equal(Key("PrintScreen"), settings.RegionHotkey);
            Assert.Equal(Key("Alt+PrintScreen"), settings.WindowHotkey);
            Assert.Equal(Key("Ctrl+PrintScreen"), settings.FullScreenHotkey);
            Assert.Equal("", settings.SaveFolder);
            Assert.Equal(AfterCapture.ShowPreview, settings.AfterCapture);
            Assert.Equal(FullScreenMode.MonitorWithCursor, settings.FullScreenMode);
            Assert.True(settings.ClosePreviewAfterAction);
            Assert.False(settings.PrintWithoutDialog);
            Assert.False(settings.WelcomeShown);
        }

        [Fact]
        public void Serialized_settings_round_trip()
        {
            var original = new Settings
            {
                RegionHotkey = Key("Ctrl+Shift+S"),
                WindowHotkey = Hotkey.None,
                FullScreenHotkey = Key("F13"),
                SaveFolder = @"D:\Bilder\Äöü Fotos",
                AfterCapture = AfterCapture.Save,
                FullScreenMode = FullScreenMode.AllMonitors,
                ClosePreviewAfterAction = false,
                PrintWithoutDialog = true,
                WelcomeShown = true,
            };

            var parsed = Settings.Parse(original.Serialize());

            Assert.Equal(original.RegionHotkey, parsed.RegionHotkey);
            Assert.Equal(Hotkey.None, parsed.WindowHotkey);
            Assert.Equal(original.FullScreenHotkey, parsed.FullScreenHotkey);
            Assert.Equal(original.SaveFolder, parsed.SaveFolder);
            Assert.Equal(AfterCapture.Save, parsed.AfterCapture);
            Assert.Equal(FullScreenMode.AllMonitors, parsed.FullScreenMode);
            Assert.False(parsed.ClosePreviewAfterAction);
            Assert.True(parsed.PrintWithoutDialog);
            Assert.True(parsed.WelcomeShown);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("complete garbage \0\0 === \n===\n[]{}")]
        public void Unreadable_text_yields_defaults_instead_of_failing(string? text)
        {
            var settings = Settings.Parse(text);
            Assert.Equal(new Settings().Serialize(), settings.Serialize());
        }

        [Fact]
        public void Unknown_keys_comments_and_blank_lines_are_ignored()
        {
            var settings = Settings.Parse("# comment\r\n\r\nNoSuchSetting=1\nAfterCapture = Copy \n");
            Assert.Equal(AfterCapture.Copy, settings.AfterCapture);
        }

        [Theory]
        [InlineData("AfterCapture=Explode")]
        [InlineData("AfterCapture=17")]
        [InlineData("AfterCapture=")]
        public void An_invalid_choice_keeps_the_default(string line)
        {
            Assert.Equal(AfterCapture.ShowPreview, Settings.Parse(line).AfterCapture);
        }

        [Fact]
        public void An_unsafe_hotkey_from_the_file_keeps_the_default()
        {
            var settings = Settings.Parse("RegionHotkey=Ctrl+C\nWindowHotkey=nonsense");
            Assert.Equal(Key("PrintScreen"), settings.RegionHotkey);
            Assert.Equal(Key("Alt+PrintScreen"), settings.WindowHotkey);
        }

        [Fact]
        public void An_empty_hotkey_value_disables_that_hotkey()
        {
            Assert.Equal(Hotkey.None, Settings.Parse("WindowHotkey=").WindowHotkey);
        }

        [Fact]
        public void The_same_hotkey_cannot_be_assigned_twice()
        {
            var settings = Settings.Parse("RegionHotkey=F13\nWindowHotkey=F13\nFullScreenHotkey=F13");
            Assert.Equal(Key("F13"), settings.RegionHotkey);
            Assert.Equal(Hotkey.None, settings.WindowHotkey);
            Assert.Equal(Hotkey.None, settings.FullScreenHotkey);
        }

        [Theory]
        [InlineData(@"SaveFolder=..\..\Windows")]
        [InlineData(@"SaveFolder=relative\folder")]
        [InlineData(@"SaveFolder=\\?\C:\Temp")]
        public void An_unsafe_save_folder_falls_back_to_the_default_folder(string line)
        {
            Assert.Equal("", Settings.Parse(line).SaveFolder);
        }

        [Fact]
        public void Forward_slashes_in_the_save_folder_become_backslashes()
        {
            Assert.Equal(@"C:\Users\Anna\Bilder", Settings.Parse("SaveFolder=C:/Users/Anna/Bilder").SaveFolder);
        }

        [Fact]
        public void A_value_may_contain_equals_signs()
        {
            Assert.Equal(@"C:\a=b", Settings.Parse(@"SaveFolder=C:\a=b").SaveFolder);
        }

        [Fact]
        public void Oversized_input_is_not_processed()
        {
            var huge = "AfterCapture=Copy\n" + new string('#', 70_000);
            Assert.Equal(AfterCapture.ShowPreview, Settings.Parse(huge).AfterCapture);
        }

        [Fact]
        public void Clone_is_independent_of_the_original()
        {
            var original = new Settings { SaveFolder = @"C:\One" };
            var copy = original.Clone();
            copy.SaveFolder = @"C:\Two";
            copy.AfterCapture = AfterCapture.Print;
            Assert.Equal(@"C:\One", original.SaveFolder);
            Assert.Equal(AfterCapture.ShowPreview, original.AfterCapture);
        }
    }
}
