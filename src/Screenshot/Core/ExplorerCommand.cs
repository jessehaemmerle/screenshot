using System;

namespace Screenshot.Core
{
    /// <summary>Builds the command-line arguments for showing a folder in Windows Explorer.</summary>
    public static class ExplorerCommand
    {
        /// <summary>
        /// Arguments that open <paramref name="folder"/>, with <paramref name="fileInFolder"/> selected
        /// if it lies directly in that folder. The result is always exactly one argument:
        /// text that could end the quoting is refused (folder) or ignored (file).
        /// </summary>
        public static string Arguments(string folder, string? fileInFolder)
        {
            if (string.IsNullOrEmpty(folder) || !IsPlain(folder)) throw new ArgumentException("Not a usable folder path.", nameof(folder));

            // A backslash directly before the closing quote would escape it.
            string trimmed = folder.TrimEnd('\\');
            bool isDriveRoot = trimmed.Length == 2 && trimmed[1] == ':';

            if (fileInFolder != null && IsPlain(fileInFolder))
            {
                string prefix = trimmed + "\\";
                string name = fileInFolder.Length > prefix.Length ? fileInFolder.Substring(prefix.Length) : "";
                if (fileInFolder.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && name.Length > 0
                    && name.IndexOf('\\') < 0 && name.IndexOf('/') < 0)
                {
                    return "/select,\"" + fileInFolder + "\"";
                }
            }

            return isDriveRoot ? trimmed + "\\" : "\"" + trimmed + "\"";
        }

        private static bool IsPlain(string text)
        {
            foreach (char c in text)
            {
                if (c == '"' || c < ' ') return false;
            }
            return true;
        }
    }
}
