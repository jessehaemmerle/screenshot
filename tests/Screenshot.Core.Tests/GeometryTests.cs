using System.Drawing;
using Xunit;

namespace Screenshot.Core.Tests
{
    public class GeometryTests
    {
        [Fact]
        public void Rectangle_from_a_drag_is_the_same_in_every_direction()
        {
            var expected = new Rectangle(10, 20, 30, 40);
            Assert.Equal(expected, Geometry.FromPoints(new Point(10, 20), new Point(40, 60)));
            Assert.Equal(expected, Geometry.FromPoints(new Point(40, 60), new Point(10, 20)));
            Assert.Equal(expected, Geometry.FromPoints(new Point(40, 20), new Point(10, 60)));
        }

        [Fact]
        public void Rectangle_from_a_drag_works_left_of_the_primary_monitor()
        {
            Assert.Equal(new Rectangle(-1920, -10, 100, 50), Geometry.FromPoints(new Point(-1820, 40), new Point(-1920, -10)));
        }

        [Fact]
        public void A_dragged_selection_includes_the_pixels_under_both_ends()
        {
            // From the top-left pixel to the bottom-right pixel of a 1920x1080 screen: all of it.
            Assert.Equal(new Rectangle(0, 0, 1920, 1080), Geometry.FromDrag(new Point(0, 0), new Point(1919, 1079)));
            Assert.Equal(new Rectangle(0, 0, 1920, 1080), Geometry.FromDrag(new Point(1919, 1079), new Point(0, 0)));
            Assert.Equal(new Rectangle(10, 20, 1, 1), Geometry.FromDrag(new Point(10, 20), new Point(10, 20)));
        }

        [Fact]
        public void Clamp_cuts_off_what_lies_outside_the_bounds()
        {
            var bounds = new Rectangle(0, 0, 1920, 1080);
            Assert.Equal(new Rectangle(0, 0, 92, 100), Geometry.Clamp(new Rectangle(-8, -8, 100, 108), bounds));
            Assert.Equal(new Rectangle(1900, 1000, 20, 80), Geometry.Clamp(new Rectangle(1900, 1000, 500, 500), bounds));
        }

        [Fact]
        public void Clamp_of_a_rectangle_fully_outside_is_empty()
        {
            Assert.True(Geometry.Clamp(new Rectangle(5000, 5000, 10, 10), new Rectangle(0, 0, 1920, 1080)).IsEmpty);
        }

        [Theory]
        [InlineData(100, 100, true)]
        [InlineData(103, 97, true)]
        [InlineData(104, 100, false)]
        [InlineData(100, 96, false)]
        public void Small_mouse_movement_still_counts_as_a_click(int upX, int upY, bool expected)
        {
            Assert.Equal(expected, Geometry.IsClick(new Point(100, 100), new Point(upX, upY), tolerance: 3));
        }

        [Fact]
        public void Topmost_window_under_the_point_wins()
        {
            var windows = new[]
            {
                new Rectangle(100, 100, 200, 200),   // on top
                new Rectangle(0, 0, 1000, 1000),     // behind
            };
            Assert.Equal(0, Geometry.IndexOfTopmostContaining(windows, new Point(150, 150)));
            Assert.Equal(1, Geometry.IndexOfTopmostContaining(windows, new Point(50, 50)));
            Assert.Equal(-1, Geometry.IndexOfTopmostContaining(windows, new Point(2000, 50)));
        }
    }

    public class PrintLayoutTests
    {
        // Letter-ish page with one-inch margins, in hundredths of an inch.
        private static readonly Rectangle Margins = new Rectangle(100, 100, 650, 900);

        [Fact]
        public void A_small_image_prints_at_natural_size_centred_at_the_top()
        {
            // 192 x 96 pixels at 96 dpi = 2 x 1 inch
            Assert.Equal(new Rectangle(325, 100, 200, 100), PrintLayout.Fit(new Size(192, 96), Margins));
        }

        [Fact]
        public void A_wide_image_is_shrunk_to_the_printable_width()
        {
            // 1920 x 960 px = 20 x 10 inch, must fit 6.5 inch wide
            Assert.Equal(new Rectangle(100, 100, 650, 325), PrintLayout.Fit(new Size(1920, 960), Margins));
        }

        [Fact]
        public void A_tall_image_is_shrunk_to_the_printable_height()
        {
            // 960 x 1920 px = 10 x 20 inch, must fit 9 inch high -> 4.5 inch wide
            Assert.Equal(new Rectangle(200, 100, 450, 900), PrintLayout.Fit(new Size(960, 1920), Margins));
        }

        [Fact]
        public void A_degenerate_image_never_produces_an_empty_print_area()
        {
            var fitted = PrintLayout.Fit(new Size(20000, 1), Margins);
            Assert.True(fitted.Width >= 1 && fitted.Height >= 1);
        }

        [Theory]
        [InlineData(1920, 1080, true)]
        [InlineData(1080, 1920, false)]
        [InlineData(500, 500, false)]
        public void Landscape_is_preferred_only_for_wide_images(int width, int height, bool expected)
        {
            Assert.Equal(expected, PrintLayout.PreferLandscape(new Size(width, height)));
        }
    }
}
