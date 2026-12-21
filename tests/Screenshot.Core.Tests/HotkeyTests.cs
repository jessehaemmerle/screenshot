using Xunit;

namespace Screenshot.Core.Tests
{
    public class HotkeyTests
    {
        private const int VkPrintScreen = 0x2C;
        private const int VkF4 = 0x73;
        private const int VkF13 = 0x7C;
        private const int VkS = 0x53;

        [Fact]
        public void Parses_a_single_key()
        {
            Assert.True(Hotkey.TryParse("PrintScreen", out var hotkey));
            Assert.Equal(new Hotkey(HotkeyModifiers.None, VkPrintScreen), hotkey);
        }

        [Fact]
        public void Parses_modifiers_in_any_order_and_case()
        {
            Assert.True(Hotkey.TryParse(" shift + CTRL+s ", out var hotkey));
            Assert.Equal(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Shift, VkS), hotkey);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Ctrl")]
        [InlineData("Ctrl+")]
        [InlineData("Ctrl+A+B")]
        [InlineData("Ctrl+NoSuchKey")]
        [InlineData("Ctrl++A")]
        public void Rejects_text_that_is_not_exactly_one_known_key(string? text)
        {
            Assert.False(Hotkey.TryParse(text, out var hotkey));
            Assert.Equal(Hotkey.None, hotkey);
        }

        [Fact]
        public void Text_form_round_trips()
        {
            var original = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift | HotkeyModifiers.Win, VkF13);
            Assert.Equal("Ctrl+Alt+Shift+Win+F13", original.ToString());
            Assert.True(Hotkey.TryParse(original.ToString(), out var parsed));
            Assert.Equal(original, parsed);
        }

        [Fact]
        public void Empty_hotkey_has_empty_text()
        {
            Assert.True(Hotkey.None.IsEmpty);
            Assert.Equal("", Hotkey.None.ToString());
            Assert.Equal("", Hotkey.None.ToDisplayString(german: true));
        }

        [Fact]
        public void Display_text_uses_german_key_names_when_asked()
        {
            var hotkey = new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Shift, VkPrintScreen);
            Assert.Equal("Strg+Umschalt+Druck", hotkey.ToDisplayString(german: true));
            Assert.Equal("Ctrl+Shift+Print Screen", hotkey.ToDisplayString(german: false));
        }

        [Fact]
        public void The_settings_file_keeps_its_own_spelling_whatever_is_displayed()
        {
            var hotkey = new Hotkey(HotkeyModifiers.Alt, VkPrintScreen);
            Assert.Equal("Alt+PrintScreen", hotkey.ToString());
            Assert.True(Hotkey.TryParse(hotkey.ToString(), out var parsed));
            Assert.Equal(hotkey, parsed);
        }

        [Fact]
        public void Print_screen_may_be_used_without_modifiers()
        {
            Assert.True(new Hotkey(HotkeyModifiers.None, VkPrintScreen).IsValid);
        }

        // A global hotkey swallows the key for every other program, so combinations
        // people type or rely on all day must not be assignable.
        [Theory]
        [InlineData("S")]            // would break typing
        [InlineData("Shift+S")]      // would break typing capitals
        [InlineData("Ctrl+C")]       // would break copy everywhere
        [InlineData("Alt+S")]        // menu accelerators
        [InlineData("F5")]           // refresh
        [InlineData("Shift+F5")]
        [InlineData("Alt+F4")]       // close window
        [InlineData("Ctrl+Alt+F4")]
        public void Combinations_that_would_break_everyday_typing_are_invalid(string text)
        {
            Assert.True(Hotkey.TryParse(text, out var hotkey));
            Assert.False(hotkey.IsValid);
        }

        [Theory]
        [InlineData("Ctrl+Shift+S")]
        [InlineData("Ctrl+Alt+1")]
        [InlineData("Win+Shift+A")]
        [InlineData("Ctrl+F5")]
        [InlineData("Alt+PrintScreen")]
        [InlineData("F13")]
        [InlineData("Pause")]
        public void Deliberate_combinations_are_valid(string text)
        {
            Assert.True(Hotkey.TryParse(text, out var hotkey));
            Assert.True(hotkey.IsValid);
        }

        [Fact]
        public void An_unknown_virtual_key_is_invalid()
        {
            Assert.False(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x5B).IsValid);
            Assert.False(Hotkey.None.IsValid);
        }
    }
}
