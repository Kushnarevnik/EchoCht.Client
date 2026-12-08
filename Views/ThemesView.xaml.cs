using EchoChat.Client.Api;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class ThemesView : UserControl
    {
        public event EventHandler? BackRequested;
        public event EventHandler<string>? ThemeChanged;

        public ThemesView()
        {
            InitializeComponent();
            BuildThemes();
            UpdateCurrentText();
        }

        private void BuildThemes()
        {
            ThemePanel.Children.Clear();

            foreach (var theme in ThemeManager.Themes.Where(item => item.Key != "custom"))
            {
                ThemePanel.Children.Add(CreateThemeCard(theme));
            }
        }

        private Border CreateThemeCard(ThemeDefinition theme)
        {
            var accent = ThemeManager.ParseColor(theme.Accent);

            var card = new Border
            {
                Width = 180,
                Height = 110,
                Margin = new Thickness(0, 0, 12, 12),
                CornerRadius = new CornerRadius(12),
                BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(ThemeManager.ParseColor(theme.BackgroundMiddle)),
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(14)
            };
            card.SetResourceReference(Border.BorderBrushProperty, "PanelBorderBrush");

            var panel = new StackPanel();
            panel.Children.Add(new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = new SolidColorBrush(accent),
                HorizontalAlignment = HorizontalAlignment.Left
            });
            panel.Children.Add(new TextBlock
            {
                Text = theme.Title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 0)
            });
            panel.Children.Add(new TextBlock
            {
                Text = theme.Accent,
                FontSize = 11,
                Foreground = new SolidColorBrush(accent),
                Margin = new Thickness(0, 2, 0, 0)
            });

            card.Child = panel;
            card.MouseLeftButtonUp += (_, _) =>
            {
                ThemeChanged?.Invoke(this, theme.Key);
                UpdateCurrentText();
            };

            return card;
        }

        private void ApplyCustomButton_Click(object sender, RoutedEventArgs e)
        {
            var value = CustomAccentBox.Text.Trim();
            if (!IsValidColor(value))
            {
                CustomHintText.Text = "Цвет должен быть в формате #RRGGBB.";
                return;
            }

            CustomHintText.Text = "Пользовательская тема применена.";
            ThemeChanged?.Invoke(this, "custom:" + value);
            UpdateCurrentText();
        }

        private static bool IsValidColor(string value)
        {
            if (value.Length != 7 || !value.StartsWith("#"))
            {
                return false;
            }

            return value.Skip(1).All(symbol => Uri.IsHexDigit(symbol));
        }

        private void UpdateCurrentText()
        {
            var current = ThemeManager.Resolve(Session.Settings?.Theme).Title;
            CurrentThemeText.Text = "Текущая тема: " + current;
        }

        public void RefreshCurrentText() => UpdateCurrentText();

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
