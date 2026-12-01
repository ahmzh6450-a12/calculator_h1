using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using calculator_h1.Controls;

namespace calculator_h1.UI
{
    public enum CalculatorTheme
    {
        Dark,
        Light
    }

    public static class ThemeManager
    {
        private const int DwmaUseImmersiveDarkMode = 20;
        private const int DwmaUseImmersiveDarkModeBefore20H1 = 19;
        private static readonly Color DarkBackground = ColorTranslator.FromHtml("#202020");
        private static readonly Color DarkNumber = ColorTranslator.FromHtml("#3B3B3B");
        private static readonly Color DarkFunction = ColorTranslator.FromHtml("#323232");
        private static readonly Color DarkText = ColorTranslator.FromHtml("#F5F5F5");
        private static readonly Color DarkSecondaryText = ColorTranslator.FromHtml("#A8A8A8");
        private static readonly Color LightBackground = ColorTranslator.FromHtml("#F3F3F3");
        private static readonly Color LightNumber = ColorTranslator.FromHtml("#FFFFFF");
        private static readonly Color LightFunction = ColorTranslator.FromHtml("#F9F9F9");
        private static readonly Color LightText = ColorTranslator.FromHtml("#1F1F1F");
        private static readonly Color LightSecondaryText = ColorTranslator.FromHtml("#626262");
        private static readonly Color Accent = ColorTranslator.FromHtml("#4CC2FF");
        private static readonly Color LightAccent = ColorTranslator.FromHtml("#0067C0");

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(
            IntPtr windowHandle,
            int attribute,
            ref int attributeValue,
            int attributeSize);

        public static void Apply(Control root, CalculatorTheme theme)
        {
            bool isDark = theme == CalculatorTheme.Dark;
            root.BackColor = isDark ? DarkBackground : LightBackground;
            root.ForeColor = isDark ? DarkText : LightText;
            ApplyToChildren(root, isDark);

            Form form = root as Form;
            if (form != null && form.IsHandleCreated)
            {
                ApplyTitleBarTheme(form, theme);
            }
        }

        public static void ApplyTitleBarTheme(Form form, CalculatorTheme theme)
        {
            if (form == null || !form.IsHandleCreated)
            {
                return;
            }

            int useDarkMode = theme == CalculatorTheme.Dark ? 1 : 0;
            try
            {
                int result = DwmSetWindowAttribute(
                    form.Handle,
                    DwmaUseImmersiveDarkMode,
                    ref useDarkMode,
                    sizeof(int));
                if (result != 0)
                {
                    DwmSetWindowAttribute(
                        form.Handle,
                        DwmaUseImmersiveDarkModeBefore20H1,
                        ref useDarkMode,
                        sizeof(int));
                }
            }
            catch (DllNotFoundException)
            {
                // DWM is unavailable on this Windows installation.
            }
            catch (EntryPointNotFoundException)
            {
                // This Windows version does not expose the DWM attribute API.
            }
        }

        private static void ApplyToChildren(Control parent, bool isDark)
        {
            foreach (Control control in parent.Controls)
            {
                string role = control.Tag as string;
                RoundedButton button = control as RoundedButton;

                if (button != null)
                {
                    ApplyButton(button, role, isDark);
                }
                else if (role == "display" || role == "history-surface" || role == "surface")
                {
                    control.BackColor = isDark ? DarkBackground : LightBackground;
                    control.ForeColor = isDark ? DarkText : LightText;
                }
                else if (role == "text-secondary")
                {
                    control.BackColor = isDark ? DarkBackground : LightBackground;
                    control.ForeColor = isDark ? DarkSecondaryText : LightSecondaryText;
                }
                else
                {
                    control.BackColor = isDark ? DarkBackground : LightBackground;
                    control.ForeColor = isDark ? DarkText : LightText;
                }

                ApplyToChildren(control, isDark);
            }
        }

        private static void ApplyButton(RoundedButton button, string role, bool isDark)
        {
            Color number = isDark ? DarkNumber : LightNumber;
            Color function = isDark ? DarkFunction : LightFunction;
            Color text = isDark ? DarkText : LightText;
            Color border = isDark ? Color.Transparent : ColorTranslator.FromHtml("#D8D8D8");

            if (role == "equals")
            {
                button.NormalBackColor = isDark ? Accent : LightAccent;
                button.HoverBackColor = isDark
                    ? ColorTranslator.FromHtml("#70CEFF")
                    : ColorTranslator.FromHtml("#1678CF");
                button.PressedBackColor = isDark
                    ? ColorTranslator.FromHtml("#2DA9E8")
                    : ColorTranslator.FromHtml("#00549B");
                button.ForeColor = isDark ? ColorTranslator.FromHtml("#00344D") : Color.White;
                button.BorderColor = Color.Transparent;
                button.BorderThickness = 0;
            }
            else if (role == "toggle-active")
            {
                button.NormalBackColor = isDark
                    ? ColorTranslator.FromHtml("#16435B")
                    : ColorTranslator.FromHtml("#DCEEFF");
                button.HoverBackColor = isDark
                    ? ColorTranslator.FromHtml("#205A78")
                    : ColorTranslator.FromHtml("#C9E3FA");
                button.PressedBackColor = isDark
                    ? ColorTranslator.FromHtml("#28749A")
                    : ColorTranslator.FromHtml("#B5D9F5");
                button.ForeColor = isDark ? DarkText : LightText;
                button.BorderColor = isDark ? Color.Transparent : ColorTranslator.FromHtml("#B7D7F2");
                button.BorderThickness = isDark ? 0 : 1;
            }
            else
            {
                Color background = role == "number" ? number : function;
                button.NormalBackColor = background;
                button.HoverBackColor = isDark
                    ? ColorTranslator.FromHtml(role == "number" ? "#484848" : "#404040")
                    : ColorTranslator.FromHtml(role == "number" ? "#F4F4F4" : "#EEEEEE");
                button.PressedBackColor = isDark
                    ? ColorTranslator.FromHtml("#505050")
                    : ColorTranslator.FromHtml("#E5E5E5");
                button.ForeColor = text;
                button.BorderColor = border;
                button.BorderThickness = isDark || role != "number" ? 0 : 1;
            }

            if (role == "memory-button")
            {
                button.DisabledBackColor = isDark ? DarkBackground : LightBackground;
                button.DisabledForeColor = isDark
                    ? ColorTranslator.FromHtml("#5E5E5E")
                    : ColorTranslator.FromHtml("#A0A0A0");
            }
        }
    }
}
