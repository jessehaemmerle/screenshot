using Xunit;

namespace Screenshot.Core.Tests
{
    public class PathRulesTests
    {
        [Theory]
        [InlineData(@"C:\Users\Anna\Pictures\Screenshots")]
        [InlineData(@"D:\")]
        [InlineData(@"C:\Ordner mit Leerzeichen\Äöü")]
        [InlineData(@"\\server\freigabe\Screenshots")]
        [InlineData(@"C:/Users/Anna/Pictures")]
        [InlineData(@"C:\Users\Anna\Pictures\")]
        public void Ordinary_absolute_folders_are_accepted(string path)
        {
            Assert.True(PathRules.IsSafeFolder(path));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(@"Screenshots")]                 // relative
        [InlineData(@"\Screenshots")]                // drive-relative
        [InlineData(@"C:Screenshots")]               // drive-relative
        [InlineData(@"C:\Users\..\Windows")]         // traversal
        [InlineData(@"C:\Users\.\Anna")]
        [InlineData(@"\\?\C:\Temp")]                 // device / extended paths
        [InlineData(@"\\.\PhysicalDrive0")]
        [InlineData(@"\\server")]                    // UNC without share
        [InlineData(@"\\server\")]
        [InlineData(@"C:\Temp\file.txt:stream")]     // alternate data stream
        [InlineData("C:\\Temp\\a\"b")]
        [InlineData(@"C:\Temp\a<b")]
        [InlineData(@"C:\Temp\a|b")]
        [InlineData(@"C:\Temp\a?b")]
        [InlineData(@"C:\Temp\a*b")]
        [InlineData("C:\\Temp\\line\nbreak")]
        [InlineData(@"C:\Temp\CON")]                 // reserved device names
        [InlineData(@"C:\Temp\nul.txt\x")]
        [InlineData(@"C:\Temp\COM1")]
        [InlineData(@"C:\Temp\trailingdot.")]
        [InlineData(@"C:\Temp\trailingspace \x")]
        [InlineData(@"1:\Temp")]
        public void Anything_else_is_rejected(string? path)
        {
            Assert.False(PathRules.IsSafeFolder(path));
        }

        [Fact]
        public void Overlong_paths_are_rejected()
        {
            Assert.False(PathRules.IsSafeFolder(@"C:\" + new string('a', 240)));
        }
    }
}
