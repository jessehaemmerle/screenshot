using System;

namespace Screenshot.Core
{
    /// <summary>
    /// Decides which folder paths the program is willing to write screenshots to.
    /// Works on the text alone (no file system access), so the same answer is
    /// given everywhere and nothing is touched before the path has been checked.
    /// </summary>
    public static class PathRules
    {
        public const int MaxLength = 240;

        private static readonly string[] ReservedNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

        /// <summary>
        /// True for a plain absolute folder such as "C:\Users\Anna\Pictures" or
        /// "\\server\share\folder". Relative paths, ".." segments, device paths
        /// ("\\?\", "\\.\"), alternate data streams and reserved device names are refused.
        /// </summary>
        public static bool IsSafeFolder(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            if (path!.Length > MaxLength) return false;

            string normalized = path.Replace('/', '\\');
            foreach (char c in normalized)
            {
                if (c < ' ' || c == '<' || c == '>' || c == '"' || c == '|' || c == '?' || c == '*') return false;
            }

            string rest;
            int minimumSegments;
            if (normalized.StartsWith(@"\\", StringComparison.Ordinal))
            {
                rest = normalized.Substring(2);     // server\share[\folder...]
                minimumSegments = 2;
            }
            else if (normalized.Length >= 3 && IsDriveLetter(normalized[0]) && normalized[1] == ':' && normalized[2] == '\\')
            {
                rest = normalized.Substring(3);
                minimumSegments = 0;
            }
            else
            {
                return false;
            }

            if (rest.EndsWith(@"\", StringComparison.Ordinal)) rest = rest.Substring(0, rest.Length - 1);
            if (rest.Length == 0) return minimumSegments == 0;

            var segments = rest.Split('\\');
            if (segments.Length < minimumSegments) return false;

            foreach (var segment in segments)
            {
                if (!IsSafeSegment(segment)) return false;
            }
            return true;
        }

        private static bool IsSafeSegment(string segment)
        {
            if (segment.Length == 0) return false;                       // "a\\b"
            if (segment.IndexOf(':') >= 0) return false;                 // alternate data stream
            char last = segment[segment.Length - 1];
            if (last == '.' || last == ' ') return false;                // includes "." and ".."

            int dot = segment.IndexOf('.');
            string stem = (dot >= 0 ? segment.Substring(0, dot) : segment).TrimEnd(' ');
            foreach (var reserved in ReservedNames)
            {
                if (string.Equals(stem, reserved, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        private static bool IsDriveLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }
    }
}
