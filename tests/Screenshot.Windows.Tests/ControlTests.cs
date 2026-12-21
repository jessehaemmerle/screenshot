using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Screenshot.Core;
using Screenshot.Look;
using Xunit;

namespace Screenshot.Windows.Tests
{
    /// <summary>
    /// The program draws its own switches, lists and hotkey fields. These tests send them
    /// the messages Windows sends for key presses and clicks, to check that they still
    /// behave like the standard controls they replace.
    /// </summary>
    public class ControlTests
    {
        private const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, ButtonClick = 0x00F5;
        private const int VkDown = 0x28, VkUp = 0x26, VkDelete = 0x2E, VkF13 = 0x7C, VkS = 0x53;

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static void Pump(int milliseconds)
        {
            var until = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < until)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        private static void PressKey(Control control, int virtualKey)
        {
            PostMessage(control.Handle, WmKeyDown, (IntPtr)virtualKey, IntPtr.Zero);
            PostMessage(control.Handle, WmKeyUp, (IntPtr)virtualKey, IntPtr.Zero);
            Pump(120);
        }

        private static List<T> Find<T>(Control parent) where T : Control
        {
            var found = new List<T>();
            foreach (Control child in parent.Controls)
            {
                var match = child as T;
                if (match != null) found.Add(match);
                found.AddRange(Find<T>(child));
            }
            return found;
        }

        private static void WithSettingsForm(Action<SettingsForm> test)
        {
            Sta.Run(() =>
            {
                using (var form = new SettingsForm(new Settings(), @"C:\Users\Example\Pictures\Screenshots", false, Screen.PrimaryScreen!, Palette.Light))
                {
                    form.Show();
                    Pump(200);
                    test(form);
                    form.Close();
                }
            });
        }

        [Fact]
        public void A_switch_toggles_when_clicked()
        {
            WithSettingsForm(form =>
            {
                var toggle = Find<ToggleSwitch>(form)[0];
                bool before = toggle.Checked;

                PostMessage(toggle.Handle, ButtonClick, IntPtr.Zero, IntPtr.Zero);
                Pump(120);
                Assert.Equal(!before, toggle.Checked);

                PostMessage(toggle.Handle, ButtonClick, IntPtr.Zero, IntPtr.Zero);
                Pump(120);
                Assert.Equal(before, toggle.Checked);
            });
        }

        [Fact]
        public void The_arrow_keys_step_through_a_list_without_leaving_it()
        {
            WithSettingsForm(form =>
            {
                var list = Find<ChoiceBox>(form)[0];   // "after the capture": four entries
                Assert.Equal(0, list.SelectedIndex);

                PressKey(list, VkDown);
                PressKey(list, VkDown);
                Assert.Equal(2, list.SelectedIndex);

                PressKey(list, VkUp);
                Assert.Equal(1, list.SelectedIndex);

                for (int i = 0; i < 6; i++) PressKey(list, VkDown);
                Assert.Equal(3, list.SelectedIndex);   // stops at the last entry
            });
        }

        [Fact]
        public void A_hotkey_field_takes_a_safe_key_refuses_an_unsafe_one_and_can_be_cleared()
        {
            WithSettingsForm(form =>
            {
                var field = Find<HotkeyBox>(form)[0];
                string? refused = null;
                field.Rejected += text => refused = text;

                PressKey(field, VkF13);
                Assert.Equal(new Hotkey(HotkeyModifiers.None, VkF13), field.Value);
                Assert.Null(refused);

                PressKey(field, VkS);                  // a plain letter would break typing everywhere
                Assert.Equal("S", refused);
                Assert.Equal(new Hotkey(HotkeyModifiers.None, VkF13), field.Value);

                PressKey(field, VkDelete);
                Assert.True(field.Value.IsEmpty);
            });
        }
    }
}
