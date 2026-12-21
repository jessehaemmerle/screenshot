using System;
using System.Globalization;
using System.IO;

namespace Screenshot.Core
{
    /// <summary>Fixed, sortable file names: the user never types one, so none can be unsafe.</summary>
    public static class FileNamer
    {
        public const string Extension = ".png";

        /// <summary>Attempt 0 is the plain time stamp, attempt 1 adds " (2)", and so on.</summary>
        public static string CandidateName(DateTime timestamp, int attempt)
        {
            string name = "Screenshot_" + timestamp.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            if (attempt > 0) name += " (" + (attempt + 1).ToString(CultureInfo.InvariantCulture) + ")";
            return name + Extension;
        }
    }

    public static class UniqueFile
    {
        private const int MaxAttempts = 1000;

        /// <summary>
        /// Writes a new file into <paramref name="folder"/> (created if missing) and returns its path.
        /// The file is opened with "create new", so an existing file can never be overwritten -
        /// not even one that appears between checking and writing.
        /// </summary>
        public static string Create(string folder, DateTime timestamp, Action<Stream> write)
        {
            if (folder == null) throw new ArgumentNullException(nameof(folder));
            if (write == null) throw new ArgumentNullException(nameof(write));

            Directory.CreateDirectory(folder);

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                string path = Path.Combine(folder, FileNamer.CandidateName(timestamp, attempt));

                FileStream stream;
                try
                {
                    stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                }
                catch (IOException) when (File.Exists(path) || Directory.Exists(path))
                {
                    continue;   // name is taken, try the next one
                }

                try
                {
                    using (stream) write(stream);
                }
                catch
                {
                    TryDelete(path);   // do not leave half a picture behind
                    throw;
                }
                return path;
            }

            throw new IOException("No free file name found in " + folder);
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
