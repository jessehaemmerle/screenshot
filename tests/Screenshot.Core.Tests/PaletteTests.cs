using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace Screenshot.Core.Tests
{
    public class ThemeChoiceTests
    {
        [Fact]
        public void Follows_the_windows_app_mode()
        {
            Assert.Equal(ThemeKind.Light, ThemeChoice.From(1, highContrast: false));
            Assert.Equal(ThemeKind.Dark, ThemeChoice.From(0, highContrast: false));
        }

        [Fact]
        public void Is_light_when_windows_has_no_such_setting()
        {
            Assert.Equal(ThemeKind.Light, ThemeChoice.From(null, highContrast: false));
        }

        [Fact]
        public void High_contrast_mode_wins_over_light_and_dark()
        {
            Assert.Equal(ThemeKind.HighContrast, ThemeChoice.From(0, highContrast: true));
            Assert.Equal(ThemeKind.HighContrast, ThemeChoice.From(1, highContrast: true));
        }
    }

    public class ContrastTests
    {
        [Fact]
        public void Black_on_white_has_the_maximum_ratio()
        {
            Assert.Equal(21.0, Contrast.Ratio(Color.Black, Color.White), 1);
            Assert.Equal(21.0, Contrast.Ratio(Color.White, Color.Black), 1);
        }

        [Fact]
        public void A_colour_has_no_contrast_with_itself()
        {
            Assert.Equal(1.0, Contrast.Ratio(Color.Gray, Color.Gray), 3);
        }

        [Fact]
        public void Blend_moves_from_the_background_to_the_foreground()
        {
            Assert.Equal(Color.FromArgb(0, 0, 0).ToArgb(), Contrast.Blend(Color.Black, Color.White, 0).ToArgb());
            Assert.Equal(Color.FromArgb(255, 255, 255).ToArgb(), Contrast.Blend(Color.Black, Color.White, 1).ToArgb());
            Assert.Equal(Color.FromArgb(128, 128, 128).ToArgb(), Contrast.Blend(Color.Black, Color.White, 0.5).ToArgb());
        }
    }

    /// <summary>
    /// Readability is not a matter of taste: text must reach the WCAG AA contrast of 4.5:1
    /// against every background it is drawn on, in the light and in the dark theme.
    /// </summary>
    public class PaletteTests
    {
        public static IEnumerable<object[]> Palettes()
        {
            yield return new object[] { "light", Palette.Light };
            yield return new object[] { "dark", Palette.Dark };
        }

        [Theory]
        [MemberData(nameof(Palettes))]
        public void Text_is_readable_on_every_background(string name, Palette p)
        {
            foreach (var background in new[] { p.Window, p.Surface, p.ControlFill, p.ControlHover, p.ControlPressed })
            {
                Assert.True(Contrast.Ratio(p.Text, background) >= 7.0, name + ": text on " + background);
                Assert.True(Contrast.Ratio(p.TextMuted, background) >= 4.5, name + ": muted text on " + background);
            }
        }

        [Theory]
        [MemberData(nameof(Palettes))]
        public void The_primary_button_is_readable_in_every_state(string name, Palette p)
        {
            foreach (var accent in new[] { p.Accent, p.AccentHover, p.AccentPressed })
            {
                Assert.True(Contrast.Ratio(p.OnAccent, accent) >= 4.5, name + ": label on " + accent);
            }
        }

        [Theory]
        [MemberData(nameof(Palettes))]
        public void Accent_and_status_colours_are_readable_as_text(string name, Palette p)
        {
            foreach (var background in new[] { p.Window, p.Surface })
            {
                Assert.True(Contrast.Ratio(p.Accent, background) >= 4.5, name + ": accent on " + background);
                Assert.True(Contrast.Ratio(p.Success, background) >= 4.5, name + ": success on " + background);
                Assert.True(Contrast.Ratio(p.Danger, background) >= 4.5, name + ": danger on " + background);
            }
        }

        [Theory]
        [MemberData(nameof(Palettes))]
        public void Controls_can_be_told_apart_from_what_they_sit_on(string name, Palette p)
        {
            // WCAG asks for 3:1 for the outline of an input field or a switch.
            Assert.True(Contrast.Ratio(p.ControlBorder, p.Surface) >= 3.0, name + ": control border on surface");
            Assert.True(Contrast.Ratio(p.ControlBorder, p.Window) >= 3.0, name + ": control border on window");
        }

        [Fact]
        public void The_dark_palette_is_dark_and_the_light_one_is_light()
        {
            Assert.True(Palette.Dark.IsDark);
            Assert.False(Palette.Light.IsDark);
            Assert.True(Palette.Dark.Window.GetBrightness() < 0.25);
            Assert.True(Palette.Light.Window.GetBrightness() > 0.85);
        }
    }

    public class PathTextTests
    {
        [Fact]
        public void A_short_path_is_left_alone()
        {
            Assert.Equal(@"C:\Bilder", PathText.Shorten(@"C:\Bilder", 40));
        }

        [Fact]
        public void A_long_path_keeps_its_drive_and_its_last_folders()
        {
            string shortened = PathText.Shorten(@"C:\Users\Annabella Musterfrau\OneDrive - Firma GmbH\Bilder\Screenshots", 40);
            Assert.True(shortened.Length <= 40, shortened);
            Assert.StartsWith(@"C:\…\", shortened);
            Assert.EndsWith(@"\Bilder\Screenshots", shortened);
        }

        [Fact]
        public void A_network_path_keeps_its_server()
        {
            string shortened = PathText.Shorten(@"\\server\freigabe\Abteilung\Projekte\2026\Bilder\Screenshots", 36);
            Assert.True(shortened.Length <= 36, shortened);
            Assert.StartsWith(@"\\server\…\", shortened);
            Assert.EndsWith(@"\Screenshots", shortened);
        }

        [Fact]
        public void When_even_the_last_folder_is_too_long_its_end_is_shown()
        {
            string shortened = PathText.Shorten(@"C:\" + new string('a', 80), 20);
            Assert.Equal(20, shortened.Length);
            Assert.StartsWith("…", shortened);
        }
    }
}
