using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class AdminView : UserControl
    {
        private readonly ApiClient api;

        public event EventHandler? BackRequested;
        public event EventHandler<int>? ChatOpenRequested;

        public AdminView(ApiClient api)
        {
            InitializeComponent();
            this.api = api;
            Loaded += AdminView_Loaded;
        }

        private async void AdminView_Loaded(object sender, RoutedEventArgs e)
        {
            await RefreshAsync();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            HideError();

            var overview = await api.GetAdminOverviewAsync();
            if (!overview.Ok)
            {
                ShowError(overview.Error!);
                return;
            }

            var data = overview.Data!;
            UsersCountText.Text = data.Users.ToString();
            OnlineCountText.Text = data.Online.ToString();
            ChatsCountText.Text = data.Chats.ToString();
            MessagesCountText.Text = data.Messages.ToString();
            BannedHintText.Text = $"Администраторов: {data.Admins} · заблокировано: {data.Banned}";

            var users = await api.GetAdminUsersAsync();
            if (!users.Ok)
            {
                ShowError(users.Error!);
                return;
            }

            RenderUsers(users.Data!);

            var chats = await api.GetAdminChatsAsync();
            if (!chats.Ok)
            {
                ShowError(chats.Error!);
                return;
            }

            RenderChats(chats.Data!);
        }

        private void RenderUsers(List<AdminUserDto> users)
        {
            UsersList.Children.Clear();

            foreach (var user in users)
            {
                var row = new Border
                {
                    Background = (Brush)FindResource("InputBackgroundBrush"),
                    BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel();
                info.Children.Add(new TextBlock
                {
                    Text = $"{user.FirstName} {user.LastName}".Trim(),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold
                });
                info.Children.Add(new TextBlock
                {
                    Text = $"@{user.Username} · {UiText.StatusText(user.Status, user.LastSeenAt)}",
                    Style = (Style)FindResource("MutedText"),
                    FontSize = 11
                });
                info.Children.Add(new TextBlock
                {
                    Text = $"{user.ChatCount} чатов · {user.MessageCount} сообщений · создан {UiText.TimeText(user.CreatedAt)}",
                    Style = (Style)FindResource("MutedText"),
                    FontSize = 11
                });

                Grid.SetColumn(info, 0);
                grid.Children.Add(info);

                var badges = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 10, 0)
                };

                if (user.IsAdmin)
                {
                    badges.Children.Add(CreateBadge("ADMIN", (Brush)FindResource("AccentBrush")));
                }

                if (user.IsBanned)
                {
                    badges.Children.Add(CreateBadge("БАН", (Brush)FindResource("DangerBrush")));
                }

                Grid.SetColumn(badges, 1);
                grid.Children.Add(badges);

                if (!user.IsAdmin && user.Id != Session.UserId)
                {
                    var action = new Button
                    {
                        Content = user.IsBanned ? "Разблокировать" : "Заблокировать",
                        Style = (Style)FindResource(user.IsBanned ? "GhostButton" : "DangerButton"),
                        Padding = new Thickness(12, 6, 12, 6),
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    action.Click += async (_, _) => await ToggleBanAsync(user);
                    Grid.SetColumn(action, 2);
                    grid.Children.Add(action);
                }

                row.Child = grid;
                UsersList.Children.Add(row);
            }
        }

        private void RenderChats(List<AdminChatDto> chats)
        {
            ChatsPanel.Children.Clear();

            foreach (var chat in chats)
            {
                var row = new Border
                {
                    Background = (Brush)FindResource("InputBackgroundBrush"),
                    BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 0, 8)
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel();
                info.Children.Add(new TextBlock
                {
                    Text = chat.Title,
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var details = chat.Type == "group" ? "Группа" : "Личный чат";
                if (!string.IsNullOrWhiteSpace(chat.OwnerName))
                {
                    details += $" · владелец {chat.OwnerName}";
                }

                info.Children.Add(new TextBlock
                {
                    Text = $"{details} · {chat.MemberCount} участников · {chat.MessageCount} сообщений",
                    Style = (Style)FindResource("MutedText"),
                    FontSize = 11
                });

                Grid.SetColumn(info, 0);
                grid.Children.Add(info);

                var open = new Button
                {
                    Content = "Открыть",
                    Style = (Style)FindResource("GhostButton"),
                    Padding = new Thickness(12, 6, 12, 6),
                    Margin = new Thickness(8, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                open.Click += (_, _) => ChatOpenRequested?.Invoke(this, chat.Id);
                Grid.SetColumn(open, 1);
                grid.Children.Add(open);

                var delete = new Button
                {
                    Content = "Удалить",
                    Style = (Style)FindResource("DangerButton"),
                    Padding = new Thickness(12, 6, 12, 6),
                    VerticalAlignment = VerticalAlignment.Center
                };
                delete.Click += async (_, _) => await DeleteChatAsync(chat);
                Grid.SetColumn(delete, 2);
                grid.Children.Add(delete);

                row.Child = grid;
                ChatsPanel.Children.Add(row);
            }
        }

        private Border CreateBadge(string text, Brush brush)
        {
            return new Border
            {
                Background = brush,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(0, 0, 6, 0),
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White
                }
            };
        }

        private async Task ToggleBanAsync(AdminUserDto user)
        {
            var action = user.IsBanned ? "разблокировать" : "заблокировать";
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                $"Действительно {action} пользователя @{user.Username}?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.SetUserBannedAsync(user.Id, !user.IsBanned);
            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            await RefreshAsync();
        }

        private async Task DeleteChatAsync(AdminChatDto chat)
        {
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                $"Удалить чат «{chat.Title}» со всеми сообщениями?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.DeleteAdminChatAsync(chat.Id);
            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            await RefreshAsync();
        }

        private void UsersTabButton_Click(object sender, RoutedEventArgs e)
        {
            ShowTab(true);
        }

        private void ChatsTabButton_Click(object sender, RoutedEventArgs e)
        {
            ShowTab(false);
        }

        private void ShowTab(bool users)
        {
            UsersPanel.Visibility = users ? Visibility.Visible : Visibility.Collapsed;
            ChatsPanel.Visibility = users ? Visibility.Collapsed : Visibility.Visible;
            UsersTabButton.Style = (Style)FindResource(users ? "PrimaryButton" : "GhostButton");
            ChatsTabButton.Style = (Style)FindResource(users ? "GhostButton" : "PrimaryButton");
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            ErrorTextBlock.Text = string.Empty;
            ErrorTextBlock.Visibility = Visibility.Collapsed;
        }
    }
}
