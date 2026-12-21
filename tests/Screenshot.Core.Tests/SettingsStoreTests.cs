using System;
using System.IO;
using Xunit;

namespace Screenshot.Core.Tests
{
    public class SettingsStoreTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "screenshot-tests-" + Guid.NewGuid().ToString("N"));

        private string FilePath { get { return Path.Combine(_folder, "nested", "settings.ini"); } }

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        [Fact]
        public void A_missing_file_yields_defaults()
        {
            Assert.Equal(new Settings().Serialize(), SettingsStore.Load(FilePath).Serialize());
        }

        [Fact]
        public void Saved_settings_are_loaded_again()
        {
            var settings = new Settings { AfterCapture = AfterCapture.Print, SaveFolder = @"C:\Bilder\Größe" };

            SettingsStore.Save(FilePath, settings);

            var loaded = SettingsStore.Load(FilePath);
            Assert.Equal(AfterCapture.Print, loaded.AfterCapture);
            Assert.Equal(@"C:\Bilder\Größe", loaded.SaveFolder);
        }

        [Fact]
        public void Saving_replaces_the_previous_file_and_leaves_no_temporary_files()
        {
            SettingsStore.Save(FilePath, new Settings { AfterCapture = AfterCapture.Copy });
            SettingsStore.Save(FilePath, new Settings { AfterCapture = AfterCapture.Save });

            Assert.Equal(AfterCapture.Save, SettingsStore.Load(FilePath).AfterCapture);
            Assert.Equal(new[] { FilePath }, Directory.GetFiles(Path.GetDirectoryName(FilePath)!));
        }

        [Fact]
        public void An_oversized_file_is_ignored_without_reading_it_into_memory()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            using (var stream = File.Create(FilePath))
            {
                var line = System.Text.Encoding.UTF8.GetBytes("AfterCapture=Copy\n");
                stream.Write(line, 0, line.Length);
                stream.SetLength(5 * 1024 * 1024);
            }

            Assert.Equal(AfterCapture.ShowPreview, SettingsStore.Load(FilePath).AfterCapture);
        }

        [Fact]
        public void A_path_that_cannot_be_read_yields_defaults()
        {
            Directory.CreateDirectory(FilePath);   // a directory where the file should be

            Assert.Equal(new Settings().Serialize(), SettingsStore.Load(FilePath).Serialize());
        }
    }
}
