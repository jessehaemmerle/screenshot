using Xunit;

namespace Screenshot.Core.Tests
{
    public class PrintScreenConflictTests
    {
        private const int Windows10 = 19045;
        private const int Windows11 = 22631;

        [Fact]
        public void An_explicit_windows_setting_decides()
        {
            Assert.True(PrintScreenConflict.IsLikely(1, Windows10));
            Assert.True(PrintScreenConflict.IsLikely(1, Windows11));
            Assert.False(PrintScreenConflict.IsLikely(0, Windows10));
            Assert.False(PrintScreenConflict.IsLikely(0, Windows11));
        }

        [Fact]
        public void Without_a_setting_windows_11_gives_the_key_to_its_snipping_tool()
        {
            Assert.True(PrintScreenConflict.IsLikely(null, Windows11));
        }

        [Fact]
        public void Without_a_setting_windows_10_leaves_the_key_alone()
        {
            Assert.False(PrintScreenConflict.IsLikely(null, Windows10));
        }

        [Fact]
        public void Only_the_plain_print_screen_key_is_affected()
        {
            Assert.True(PrintScreenConflict.Concerns(new Settings()));   // default: Print Screen selects an area

            Hotkey other;
            Assert.True(Hotkey.TryParse("Ctrl+Shift+S", out other));
            var settings = new Settings { RegionHotkey = other };        // Alt+ and Ctrl+Print Screen remain
            Assert.False(PrintScreenConflict.Concerns(settings));

            settings.FullScreenHotkey = new Settings().RegionHotkey;     // plain Print Screen again
            Assert.True(PrintScreenConflict.Concerns(settings));
        }
    }
}
