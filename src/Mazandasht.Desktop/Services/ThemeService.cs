using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Mazandasht.Desktop.Services
{
    /// <summary>Applies the shared semantic palette without changing persisted business data.</summary>
    public static class ThemeService
    {
        private static readonly IDictionary<string, string> DarkPalette = new Dictionary<string, string>
        {
            { "Forest", "#0B1713" }, { "ShellSurface", "#102019" }, { "Panel", "#14241E" },
            { "PanelLight", "#1A3026" }, { "PanelAlt", "#193027" }, { "PanelHover", "#204235" },
            { "InputBackground", "#102019" }, { "TableRowAlt", "#1E332A" }, { "ButtonHover", "#234D3A" },
            { "Emerald", "#087A43" }, { "EmeraldDeep", "#064E32" }, { "Citrus", "#F07818" },
            { "Lime", "#78C82A" }, { "TextMain", "#E8F0EA" }, { "TextMuted", "#A8B8AC" },
            { "TextSubtle", "#84968A" }, { "Line", "#294238" }, { "Error", "#C83D45" },
            { "ErrorText", "#FF8B83" }, { "ErrorSurface", "#3A201D" }, { "Warning", "#D99B26" },
            { "WarningSurface", "#2B261A" }, { "WarningBorder", "#73572B" }, { "WarningText", "#EACB8C" },
            { "Info", "#3D83B9" }, { "Danger", "#69342D" }, { "WarnDark", "#8A5424" },
            { "AccentFocus", "#F3D494" }, { "TransparentBrush", "#00FFFFFF" }
        };

        private static readonly IDictionary<string, string> LightPalette = new Dictionary<string, string>
        {
            { "Forest", "#F4F7F4" }, { "ShellSurface", "#FFFFFF" }, { "Panel", "#FFFFFF" },
            { "PanelLight", "#EAF2EC" }, { "PanelAlt", "#F5F8F5" }, { "PanelHover", "#E2EEE6" },
            { "InputBackground", "#FFFFFF" }, { "TableRowAlt", "#F1F5F2" }, { "ButtonHover", "#DDE9E0" },
            { "Emerald", "#087A43" }, { "EmeraldDeep", "#064E32" }, { "Citrus", "#E56B0B" },
            { "Lime", "#4D9412" }, { "TextMain", "#17231D" }, { "TextMuted", "#52675C" },
            { "TextSubtle", "#697A71" }, { "Line", "#DCE5DE" }, { "Error", "#B8363F" },
            { "ErrorText", "#9B3B31" }, { "ErrorSurface", "#FCE8E6" }, { "Warning", "#A66B08" },
            { "WarningSurface", "#FFF4D9" }, { "WarningBorder", "#E1C47B" }, { "WarningText", "#77561B" },
            { "Info", "#226A9A" }, { "Danger", "#8F2F2B" }, { "WarnDark", "#A15B17" },
            { "AccentFocus", "#78571B" }, { "TransparentBrush", "#00FFFFFF" }
        };

        public static string CurrentTheme { get; private set; } = "Dark";

        public static void Apply(string theme)
        {
            bool useLight = string.Equals(theme, "Light", StringComparison.OrdinalIgnoreCase);
            var palette = useLight ? LightPalette : DarkPalette;
            if (Application.Current != null)
            {
                var converter = new ColorConverter();
                foreach (var entry in palette)
                {
                    var color = (Color)converter.ConvertFromString(entry.Value);
                    var brush = new SolidColorBrush(color);
                    brush.Freeze();
                    Application.Current.Resources[entry.Key] = brush;
                }
            }
            CurrentTheme = useLight ? "Light" : "Dark";
        }
    }
}
