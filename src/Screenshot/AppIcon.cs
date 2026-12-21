using System.Drawing;

namespace Screenshot
{
    internal static class AppIcon
    {
        public static Icon Load(Size size)
        {
            using (var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("Screenshot.app.ico"))
            {
                return stream == null ? (Icon)SystemIcons.Application.Clone() : new Icon(stream, size);
            }
        }
    }
}
