namespace Screenshot.Core
{
    /// <summary>
    /// Windows 11 can reserve the Print Screen key for its own Snipping Tool. While it
    /// does, a program in the background does not receive that key, even though
    /// registering it as a hotkey succeeds (see the RegisterHotKey documentation).
    /// </summary>
    public static class PrintScreenConflict
    {
        private const int VkPrintScreen = 0x2C;

        /// <summary>From this Windows 11 build on, the key opens the Snipping Tool unless switched off.</summary>
        private const int FirstBuildWithSnippingByDefault = 22621;

        /// <param name="windowsSetting">
        /// The user's "PrintScreenKeyForSnippingEnabled" value (1 = on, 0 = off), or null if it was never set.
        /// </param>
        /// <param name="windowsBuild">The Windows build number, e.g. 19045 (Windows 10) or 22631 (Windows 11).</param>
        public static bool IsLikely(int? windowsSetting, int windowsBuild)
        {
            if (windowsSetting.HasValue) return windowsSetting.Value != 0;
            return windowsBuild >= FirstBuildWithSnippingByDefault;
        }

        /// <summary>True if one of the hotkeys is the Print Screen key on its own.</summary>
        public static bool Concerns(Settings settings)
        {
            var plain = new Hotkey(HotkeyModifiers.None, VkPrintScreen);
            return settings.RegionHotkey == plain || settings.WindowHotkey == plain || settings.FullScreenHotkey == plain;
        }
    }
}
