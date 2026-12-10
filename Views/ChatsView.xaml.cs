using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class ChatsView : UserControl
    {
        private readonly List<ChatSummary> chats;

        public event EventHandler? BackRequested;
        public event EventHandler<int>? ChatSelected;
        public event EventHandler? CreateRequested;

        public ChatsView(bool isGroup, List<ChatSummary> chats)
        {
            InitializeComponent();
            this.chats = chats;

            if (isGroup)
            {
                TitleTextBlock.Text = "Групповые чаты";
                RootBorder.Background = new SolidColorBrush(Color.FromRgb(20, 29, 44));
                AccentBar.Background = new SolidColorBrush(Color.FromRgb(124, 158, 255));
            }
            else
            {
                TitleTextBlock.Text = "Личные чаты";
                RootBorder.Background = new SolidColorBrush(Color.FromRgb(18, 31, 26));
                AccentBar.Background = new SolidColorBrush(Color.FromRgb(110, 231, 183));
            }

            BuildList();
        }

        private void BuildList()
        {
            ChatListPanel.Children.Clear();

            if (chats.Count == 0)
            {
                EmptyTextBlock.Visibility = Visibility.Visible;
                return;
            }

            EmptyTextBlock.Visibility = Visibility.Collapsed;

            foreach (var chat in chats)
            {
                ChatListPanel.Children.Add(CreateChatCard(chat));
            }
        }

        private Border CreateChatCard(ChatSummary chat)
        {
            var card = new Border
            {
                Background = chat.UnreadCount > 0
                    ? (Brush)FindResource("AccentSoftBrush")
                    : new SolidColorBrush(Color.FromArgb(140, 18, 26, 36)),
                BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 5, 0, 5),
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var avatar = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(24),
                Background = UiText.AvatarBrush(chat.Title),
                ClipToBounds = true
            };

            var image = Images.FromBase64(chat.AvatarBase64);
            if (image is not null)
            {
                avatar.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            }
            else
            {
                avatar.Child = new TextBlock
                {
                    Text = UiText.Initials(chat.Title),
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            var info = new StackPanel
            {
                Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
            titleRow.Children.Add(new TextBlock
            {
                Text = chat.Title,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            if (chat.IsMuted)
            {
                titleRow.Children.Add(new TextBlock
                {
                    Text = "🔕",
                    FontSize = 11,
                    Margin = new Thickness(6, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            info.Children.Add(titleRow);
            info.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(chat.LastMessage) ? "Нет сообщений" : chat.LastMessage,
                FontSize = 12,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            });

            var right = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            right.Children.Add(new TextBlock
            {
                Text = UiText.TimeText(chat.LastMessageAt),
                FontSize = 11,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                HorizontalAlignment = HorizontalAlignment.Right
            });

            if (chat.UnreadCount > 0 && !chat.IsMuted)
            {
                right.Children.Add(new Border
                {
                    Background = (Brush)FindResource("BadgeBrush"),
                    CornerRadius = new CornerRadius(10),
                    MinWidth = 22,
                    Height = 20,
                    Margin = new Thickness(0, 5, 0, 0),
                    Padding = new Thickness(6, 0, 6, 0),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Child = new TextBlock
                    {
                        Text = chat.UnreadCount > 99 ? "99+" : chat.UnreadCount.ToString(),
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
            }

            Grid.SetColumn(avatar, 0);
            Grid.SetColumn(info, 1);
            Grid.SetColumn(right, 2);
            grid.Children.Add(avatar);
            grid.Children.Add(info);
            grid.Children.Add(right);

            card.Child = grid;
            card.MouseLeftButtonUp += (_, _) => ChatSelected?.Invoke(this, chat.Id);
            return card;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            CreateRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
