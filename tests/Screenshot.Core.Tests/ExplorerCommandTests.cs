using System;
using Xunit;

namespace Screenshot.Core.Tests
{
    public class ExplorerCommandTests
    {
        [Fact]
        public void A_folder_is_passed_as_one_quoted_argument()
        {
            Assert.Equal("\"C:\\Users\\Anna B\\Pictures\"", ExplorerCommand.Arguments(@"C:\Users\Anna B\Pictures", null));
        }

        [Fact]
        public void A_trailing_backslash_cannot_swallow_the_closing_quote()
        {
            Assert.Equal("\"C:\\Users\\Anna B\\Pictures\"", ExplorerCommand.Arguments(@"C:\Users\Anna B\Pictures\", null));
            Assert.Equal("\"\\\\server\\share\"", ExplorerCommand.Arguments(@"\\server\share\", null));
        }

        [Fact]
        public void A_drive_root_keeps_its_backslash()
        {
            Assert.Equal(@"D:\", ExplorerCommand.Arguments(@"D:\", null));
        }

        [Fact]
        public void A_file_directly_in_the_folder_is_selected()
        {
            Assert.Equal("/select,\"C:\\Pics\\Screenshot 1.png\"", ExplorerCommand.Arguments(@"C:\Pics", @"C:\Pics\Screenshot 1.png"));
            Assert.Equal("/select,\"c:\\pics\\a.png\"", ExplorerCommand.Arguments(@"C:\Pics\", @"c:\pics\a.png"));
            Assert.Equal("/select,\"D:\\a.png\"", ExplorerCommand.Arguments(@"D:\", @"D:\a.png"));
        }

        [Theory]
        [InlineData(@"C:\Other\a.png")]
        [InlineData(@"C:\Pics\sub\a.png")]
        [InlineData(@"C:\Pics\..\Windows\a.png")]
        [InlineData(@"C:\Pics\")]
        public void A_file_from_anywhere_else_is_ignored(string file)
        {
            Assert.Equal("\"C:\\Pics\"", ExplorerCommand.Arguments(@"C:\Pics", file));
        }

        [Theory]
        [InlineData("C:\\Pics\" /root,C:\\Windows")]
        [InlineData("C:\\Pics\nX")]
        [InlineData("")]
        public void Text_that_could_break_out_of_the_argument_is_refused(string folder)
        {
            Assert.Throws<ArgumentException>(() => ExplorerCommand.Arguments(folder, null));
        }

        [Fact]
        public void A_file_name_that_could_break_out_is_ignored()
        {
            Assert.Equal("\"C:\\Pics\"", ExplorerCommand.Arguments(@"C:\Pics", "C:\\Pics\\a\".png"));
        }
    }
}
