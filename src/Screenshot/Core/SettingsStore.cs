using System;
using System.IO;
using System.Text;

namespace Screenshot.Core
{
    /// <summary>Reads and writes the settings file. Reading never fails; a broken file means defaults.</summary>
    public static class SettingsStore
    {
        public static Settings Load(string path)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > Settings.MaxTextLength) return new Settings();
                return Settings.Parse(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
            return new Settings();
        }

        /// <summary>Writes to a temporary file first, so a crash never leaves half a settings file.</summary>
        public static void Save(string path, Settings settings)
        {
            string folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(folder);

            string temporary = path + ".tmp";
            File.WriteAllText(temporary, settings.Serialize(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            try
            {
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                throw;
            }
        }
    }
}
