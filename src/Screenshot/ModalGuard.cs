using System;

namespace Screenshot
{
    /// <summary>
    /// Counts the program's own open dialogs (message boxes, settings, printing). Hotkeys
    /// still arrive while one of them is open; a capture started then would run "inside"
    /// the dialog and could close the very window the dialog belongs to. So captures wait.
    /// </summary>
    internal static class ModalGuard
    {
        private static int _depth;

        public static bool IsOpen { get { return _depth > 0; } }

        public static IDisposable Enter()
        {
            _depth++;
            return new Scope();
        }

        private sealed class Scope : IDisposable
        {
            private bool _left;

            public void Dispose()
            {
                if (_left) return;
                _left = true;
                _depth--;
            }
        }
    }
}
