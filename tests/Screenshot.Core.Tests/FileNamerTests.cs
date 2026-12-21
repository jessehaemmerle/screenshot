using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Screenshot.Core.Tests
{
    public class FileNamerTests : IDisposable
    {
        private static readonly DateTime Moment = new DateTime(2026, 12, 21, 9, 5, 7);
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "screenshot-tests-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        private static Action<Stream> Text(string text)
        {
            return stream =>
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                stream.Write(bytes, 0, bytes.Length);
            };
        }

        [Fact]
        public void First_candidate_is_the_timestamp()
        {
            Assert.Equal("Screenshot_2026-12-21_09-05-07.png", FileNamer.CandidateName(Moment, 0));
        }

        [Fact]
        public void Later_candidates_are_numbered_from_two()
        {
            Assert.Equal("Screenshot_2026-12-21_09-05-07 (2).png", FileNamer.CandidateName(Moment, 1));
            Assert.Equal("Screenshot_2026-12-21_09-05-07 (3).png", FileNamer.CandidateName(Moment, 2));
        }

        [Fact]
        public void Name_does_not_depend_on_the_current_culture()
        {
            var previous = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("ar-SA");
                Assert.Equal("Screenshot_2026-12-21_09-05-07.png", FileNamer.CandidateName(Moment, 0));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Creates_the_folder_and_writes_the_file()
        {
            var path = UniqueFile.Create(_folder, Moment, Text("one"));

            Assert.Equal(Path.Combine(_folder, "Screenshot_2026-12-21_09-05-07.png"), path);
            Assert.Equal("one", File.ReadAllText(path));
        }

        [Fact]
        public void Never_overwrites_an_existing_file()
        {
            var first = UniqueFile.Create(_folder, Moment, Text("one"));
            var second = UniqueFile.Create(_folder, Moment, Text("two"));
            var third = UniqueFile.Create(_folder, Moment, Text("three"));

            Assert.Equal("one", File.ReadAllText(first));
            Assert.Equal("two", File.ReadAllText(second));
            Assert.Equal("three", File.ReadAllText(third));
            Assert.Equal(3, new[] { first, second, third }.Distinct().Count());
            Assert.EndsWith(" (2).png", second);
            Assert.EndsWith(" (3).png", third);
        }

        [Fact]
        public void A_failed_write_leaves_no_partial_file_behind()
        {
            Assert.Throws<InvalidOperationException>(() =>
                UniqueFile.Create(_folder, Moment, stream =>
                {
                    stream.WriteByte(1);
                    throw new InvalidOperationException("disk trouble");
                }));

            Assert.Empty(Directory.GetFiles(_folder));
        }
    }
}
