using System.Globalization;

namespace Screenshot
{
    /// <summary>User interface texts: German on a German Windows, English everywhere else.</summary>
    internal static class L
    {
        public static readonly bool German = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

        public static string T(string german, string english)
        {
            return German ? german : english;
        }
    }
}
