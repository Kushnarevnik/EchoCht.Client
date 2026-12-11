using System.Windows;
using System.Windows.Media;

namespace EchoChat.Client.Api
{
    public sealed class ThemeDefinition
    {
        public string Key { get; init; } = "echo";
        public string Title { get; init; } = "Echo";
        public string Accent { get; init; } = "#5EEAD4";
        public string BackgroundTop { get; init; } = "#0A0F15";
        public string BackgroundMiddle { get; init; } = "#111A23";
        public string BackgroundBottom { get; init; } = "#080D12";
        public string Surface { get; init; } = "#141B23";
        public string NavPanel { get; init; } = "#1A2230";
        public string Input { get; init; } = "#0E141B";
        public string Border { get; init; } = "#2A3542";
    }

    public static class ThemeManager
    {
        public static readonly ThemeDefinition[] Themes =
        {
            new ThemeDefinition
            {
                Key = "echo",
                Title = "Echo",
                Accent = "#5EEAD4",
                BackgroundTop = "#0A0F15",
                BackgroundMiddle = "#111A23",
                BackgroundBottom = "#080D12",
                Surface = "#141B23",
                NavPanel = "#1A2230",
                Input = "#0E141B",
                Border = "#2A3542"
            },
            new ThemeDefinition
            {
                Key = "neon",
                Title = "Neon",
                Accent = "#C084FC",
                BackgroundTop = "#120A1E",
                BackgroundMiddle = "#1B1030",
                BackgroundBottom = "#0B0714",
                Surface = "#1C1430",
                NavPanel = "#241A3A",
                Input = "#150E24",
                Border = "#3B2A58"
            },
            new ThemeDefinition
            {
                Key = "forest",
                Title = "Forest",
                Accent = "#86EFAC",
                BackgroundTop = "#07140F",
                BackgroundMiddle = "#0C2019",
                BackgroundBottom = "#05100B",
                Surface = "#102219",
                NavPanel = "#16281F",
                Input = "#0B1913",
                Border = "#24402F"
            },
            new ThemeDefinition
            {
                Key = "sunset",
                Title = "Sunset",
                Accent = "#FDBA74",
                BackgroundTop = "#180D08",
                BackgroundMiddle = "#24140C",
                BackgroundBottom = "#120806",
                Surface = "#241710",
                NavPanel = "#2E1D14",
                Input = "#1B100B",
                Border = "#4A2E1F"
            },
            new ThemeDefinition
            {
                Key = "custom",
                Title = "Своя тема",
                Accent = "#F472B6",
                BackgroundTop = "#101018",
                BackgroundMiddle = "#171724",
                BackgroundBottom = "#0B0B12",
                Surface = "#1A1A26",
                NavPanel = "#222231",
                Input = "#13131D",
                Border = "#34344A"
            }
        };

        public static ThemeDefinition Current { get; private set; } = Themes[0];

        public static ThemeDefinition Resolve(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Themes[0];
            }

            var parts = value.Split(':', 2);
            var key = parts[0].Trim().ToLowerInvariant();
            var theme = Themes.FirstOrDefault(item => item.Key == key) ?? Themes[0];

            if (key == "custom" && parts.Length == 2 && TryParseColor(parts[1], out var accent))
            {
                return CreateCustomTheme(parts[1].Trim(), accent);
            }

            return theme;
        }

        private static ThemeDefinition CreateCustomTheme(string accentValue, Color accent)
        {
            return new ThemeDefinition
            {
                Key = "custom",
                Title = "Своя тема",
                Accent = accentValue,
                BackgroundTop = ToHex(Blend(ParseColor("#05070A"), accent, 0.12)),
                BackgroundMiddle = ToHex(Blend(ParseColor("#0B1018"), accent, 0.22)),
                BackgroundBottom = ToHex(Blend(ParseColor("#030507"), accent, 0.08)),
                Surface = ToHex(Blend(ParseColor("#101720"), accent, 0.2)),
                NavPanel = ToHex(Blend(ParseColor("#141C27"), accent, 0.26)),
                Input = ToHex(Blend(ParseColor("#080C12"), accent, 0.15)),
                Border = ToHex(Blend(ParseColor("#2A3542"), accent, 0.45))
            };
        }

        public static void Apply(string? value)
        {
            var theme = Resolve(value);
            Current = theme;

            var resources = Application.Current.Resources;
            var accent = ParseColor(theme.Accent);

            SetBrush(resources, "AccentBrush", accent);
            SetBrush(resources, "AccentDarkBrush", Blend(accent, Colors.Black, 0.45));
            SetBrush(resources, "AccentSoftBrush", WithAlpha(accent, 0x26));
            SetBrush(resources, "SurfaceSolidBrush", ParseColor(theme.Surface));
            SetBrush(resources, "InputBackgroundBrush", ParseColor(theme.Input));
            SetBrush(resources, "PanelBorderBrush", ParseColor(theme.Border));
            SetBrush(resources, "NavPanelBrush", WithAlpha(ParseColor(theme.NavPanel), 179));
            SetBrush(resources, "SurfaceBrush", WithAlpha(ParseColor(theme.Surface), 204));
            SetBrush(resources, "HoverBrush", WithAlpha(accent, 0x22));
            SetBrush(resources, "BubbleMineBrush", Blend(ParseColor(theme.Surface), accent, 0.32));
            SetBrush(resources, "BubbleOtherBrush", Blend(ParseColor(theme.Surface), ParseColor(theme.Input), 0.28));
            SetBrush(resources, "OverlayBrush", WithAlpha(ParseColor(theme.Surface), 230));

            if (theme.Key == "custom")
            {
                SetBrush(resources, "TextBrush", Blend(Colors.White, accent, 0.14));
                SetBrush(resources, "MutedTextBrush", Blend(ParseColor("#8B98A5"), accent, 0.38));
            }
            else
            {
                SetBrush(resources, "TextBrush", ParseColor("#E6EDF3"));
                SetBrush(resources, "MutedTextBrush", ParseColor("#8B98A5"));
            }

            SetWindowBackground(resources, theme);
        }

        public static void ApplyFontScale(FrameworkElement root, int percent)
        {
            var scale = Math.Clamp(percent, 85, 160) / 100.0;
            root.LayoutTransform = new ScaleTransform(scale, scale);
        }

        public static string ThemeValue(string key, string? customAccent)
        {
            if (key == "custom" && !string.IsNullOrWhiteSpace(customAccent))
            {
                return "custom:" + customAccent.Trim();
            }

            return key;
        }

        private static void SetBrush(ResourceDictionary resources, string key, Color color)
        {
            if (resources[key] is SolidColorBrush brush && !brush.IsFrozen)
            {
                brush.Color = color;
                return;
            }

            resources[key] = new SolidColorBrush(color);
        }

        private static void SetWindowBackground(ResourceDictionary resources, ThemeDefinition theme)
        {
            if (resources["WindowBackgroundBrush"] is LinearGradientBrush brush && !brush.IsFrozen)
            {
                brush.GradientStops[0].Color = ParseColor(theme.BackgroundTop);
                brush.GradientStops[1].Color = ParseColor(theme.BackgroundMiddle);
                brush.GradientStops[2].Color = ParseColor(theme.BackgroundBottom);
                return;
            }

            resources["WindowBackgroundBrush"] = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(ParseColor(theme.BackgroundTop), 0),
                    new GradientStop(ParseColor(theme.BackgroundMiddle), 0.5),
                    new GradientStop(ParseColor(theme.BackgroundBottom), 1)
                }
            };
        }

        public static Color ParseColor(string value)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(value);
            }
            catch (Exception)
            {
                return Color.FromRgb(94, 234, 212);
            }
        }

        private static bool TryParseColor(string value, out Color color)
        {
            try
            {
                color = (Color)ColorConverter.ConvertFromString(value.Trim());
                return true;
            }
            catch (Exception)
            {
                color = Colors.Transparent;
                return false;
            }
        }

        private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

        private static Color WithAlpha(Color color, byte alpha) =>
            Color.FromArgb(alpha, color.R, color.G, color.B);

        private static Color Blend(Color source, Color target, double amount)
        {
            byte Mix(byte a, byte b) => (byte)(a + (b - a) * amount);
            return Color.FromArgb(source.A, Mix(source.R, target.R), Mix(source.G, target.G), Mix(source.B, target.B));
        }
    }
}
