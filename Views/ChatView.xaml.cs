using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace EchoChat.Client.Views
{
    public partial class ChatView : UserControl
    {
        private readonly ApiClient api;
        private readonly ChatDetails details;
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Dictionary<long, string?> senderAvatars = new Dictionary<long, string?>();
        private readonly Dictionary<string, string?> senderAvatarsByName = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        private string lastSignature = string.Empty;
        private int? editingMessageId;
        private bool muted;
        private bool firstLoad = true;
        private int lastCount;

        public event EventHandler? BackRequested;
        public event EventHandler? ChatUpdated;
        public event EventHandler<ChatDetails>? UserProfileRequested;
        public event EventHandler<ChatDetails>? GroupProfileRequested;

        public ChatView(ApiClient api, ChatDetails details)
        {
            InitializeComponent();
            this.api = api;
            this.details = details;
            muted = details.IsMuted;

            HeaderTitleText.Text = details.Title;
            HeaderStatusText.Text = details.Type == "group"
                ? "Групповой чат"
                : UiText.StatusText(details.PeerStatus, details.PeerLastSeenAt);
            HeaderAvatarText.Text = UiText.Initials(details.Title);
            HeaderAvatar.Background = UiText.AvatarBrush(details.Title);

            var avatar = Images.FromBase64(details.Type == "group" ? details.AvatarBase64 : details.PeerAvatarBase64 ?? details.AvatarBase64);
            if (avatar is not null)
            {
                HeaderAvatar.Background = new ImageBrush(avatar) { Stretch = Stretch.UniformToFill };
                HeaderAvatarText.Visibility = Visibility.Collapsed;
            }

            UpdateMuteButton();
            if (details.Type == "personal" && details.ContactBlocked)
            {
                InputBox.IsEnabled = false;
                SendButton.IsEnabled = false;
                InputBox.ToolTip = "Нельзя отправить сообщение: пользователь заблокирован.";
            }

            Loaded += ChatView_Loaded;
            Unloaded += ChatView_Unloaded;

            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += Timer_Tick;
        }

        private async void ChatView_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadContactsAsync();
            await LoadMessagesAsync(true);
            await api.MarkReadAsync(details.Id);
            timer.Start();
            InputBox.Focus();
        }

        private async Task LoadContactsAsync()
        {
            if (details.Type != "group")
            {
                return;
            }

            var result = await api.GetContactsAsync();
            if (!result.Ok)
            {
                return;
            }

            senderAvatars.Clear();
            senderAvatarsByName.Clear();

            foreach (var contact in result.Data!)
            {
                var fullName = $"{contact.FirstName} {contact.LastName}".Trim();
                if (contact.ContactUserId is long userId)
                {
                    senderAvatars[userId] = contact.AvatarBase64;
                }

                senderAvatarsByName[fullName] = contact.AvatarBase64;
                senderAvatarsByName[contact.Username] = contact.AvatarBase64;
                senderAvatarsByName["@" + contact.Username] = contact.AvatarBase64;
            }
        }

        private void ChatView_Unloaded(object sender, RoutedEventArgs e)
        {
            timer.Stop();
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            if (editingMessageId is null)
            {
                await LoadMessagesAsync(false);
            }
        }

        private async Task LoadMessagesAsync(bool force)
        {
            var result = await api.GetMessagesAsync(details.Id);
            if (!result.Ok)
            {
                return;
            }

            var list = result.Data!;
            var signature = string.Join("|", list.Select(item => $"{item.Id}:{item.IsPinned}:{item.EditedAt?.Ticks}:{item.Text}"));

            if (!force && signature == lastSignature)
            {
                return;
            }

            lastSignature = signature;
            var wasAtBottom = firstLoad || MessagesScroll.VerticalOffset >= MessagesScroll.ScrollableHeight - 40;

            MessagesPanel.Children.Clear();
            foreach (var message in list)
            {
                MessagesPanel.Children.Add(CreateMessageRow(message));
            }

            UpdatePinned(list);

            if (list.Count > lastCount && list.Any(item => !item.IsMine))
            {
                await api.MarkReadAsync(details.Id);
                ChatUpdated?.Invoke(this, EventArgs.Empty);
            }

            lastCount = list.Count;

            if (wasAtBottom)
            {
                ScrollToEnd();
            }

            firstLoad = false;
        }

        private FrameworkElement CreateMessageRow(MessageDto message)
        {
            var bubble = new Border
            {
                MaxWidth = 640,
                Padding = new Thickness(14, 10, 14, 8),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 4, 0, 4),
                Background = (Brush)FindResource(message.IsMine ? "BubbleMineBrush" : "BubbleOtherBrush"),
                HorizontalAlignment = message.IsMine ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            var panel = new StackPanel();

            if (details.Type == "group" && !message.IsMine)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = message.SenderName,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)FindResource("AccentBrush"),
                    Margin = new Thickness(0, 0, 0, 3)
                });
            }

            panel.Children.Add(new TextBlock
            {
                Text = message.Text,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap
            });

            var footer = new Grid { Margin = new Thickness(0, 5, 0, 0) };
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var time = new TextBlock
            {
                Text = UiText.TimeText(message.SentAt) + (message.EditedAt is null ? string.Empty : " · изм.") + (message.IsMine ? "  ✓" : string.Empty),
                FontSize = 10,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                VerticalAlignment = VerticalAlignment.Center
            };

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var pinText = message.IsPinned ? "📌" : "📍";
            var pinButton = CreateActionButton(pinText, message.IsPinned ? "Открепить" : "Закрепить", async (_, _) => await TogglePinAsync(message));
            actions.Children.Add(pinButton);

            if (message.IsMine || details.IsAdmin)
            {
                var editButton = CreateActionButton("✎", "Редактировать", (_, _) => StartEditing(message));
                actions.Children.Add(editButton);
            }

            if (message.IsMine || details.IsAdmin)
            {
                var deleteButton = CreateActionButton("✕", "Удалить", async (_, _) => await DeleteMessageAsync(message));
                actions.Children.Add(deleteButton);
            }

            Grid.SetColumn(time, 0);
            Grid.SetColumn(actions, 1);
            footer.Children.Add(time);
            footer.Children.Add(actions);

            panel.Children.Add(footer);
            bubble.Child = panel;

            if (details.Type == "group" && !message.IsMine)
            {
                return CreateGroupMessageRow(message, bubble);
            }

            return bubble;
        }

        private FrameworkElement CreateGroupMessageRow(MessageDto message, Border bubble)
        {
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var avatar = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Margin = new Thickness(0, 2, 8, 0),
                VerticalAlignment = VerticalAlignment.Top,
                ClipToBounds = true,
                Background = UiText.AvatarBrush(message.SenderName)
            };

            var image = Images.FromBase64(FindSenderAvatar(message));
            if (image is not null)
            {
                avatar.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            }
            else
            {
                avatar.Child = new TextBlock
                {
                    Text = UiText.Initials(message.SenderName),
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            bubble.Margin = new Thickness(0);
            bubble.HorizontalAlignment = HorizontalAlignment.Left;

            Grid.SetColumn(avatar, 0);
            Grid.SetColumn(bubble, 1);
            row.Children.Add(avatar);
            row.Children.Add(bubble);
            return row;
        }

        private string? FindSenderAvatar(MessageDto message)
        {
            if (senderAvatars.TryGetValue(message.SenderId, out var avatar))
            {
                return avatar;
            }

            return senderAvatarsByName.TryGetValue(message.SenderName, out avatar) ? avatar : null;
        }

        private Button CreateActionButton(string glyph, string tooltip, RoutedEventHandler handler)
        {
            var button = new Button
            {
                Content = glyph,
                Style = (Style)FindResource("LinkButton"),
                ToolTip = tooltip,
                FontSize = 12,
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(2, 0, 0, 0)
            };

            button.Click += handler;
            return button;
        }

        private void UpdatePinned(List<MessageDto> list)
        {
            var pinned = list.Where(item => item.IsPinned).OrderByDescending(item => item.SentAt).ToList();

            if (pinned.Count == 0)
            {
                PinnedBar.Visibility = Visibility.Collapsed;
                PinnedPopup.IsOpen = false;
                return;
            }

            PinnedBar.Visibility = Visibility.Visible;
            PinnedText.Text = pinned[0].Text.Replace("\n", " ");
            PinnedMoreText.Text = pinned.Count > 1 ? $"+{pinned.Count - 1}" : string.Empty;

            PinnedListPanel.Children.Clear();
            foreach (var message in pinned)
            {
                var item = new Border
                {
                    Background = (Brush)FindResource("InputBackgroundBrush"),
                    BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };

                var stack = new StackPanel();
                stack.Children.Add(new TextBlock
                {
                    Text = message.SenderName,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)FindResource("AccentBrush")
                });
                stack.Children.Add(new TextBlock
                {
                    Text = message.Text,
                    FontSize = 12,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
                stack.Children.Add(new TextBlock
                {
                    Text = UiText.TimeText(message.SentAt),
                    FontSize = 10,
                    Foreground = (Brush)FindResource("MutedTextBrush"),
                    Margin = new Thickness(0, 3, 0, 0)
                });

                item.Child = stack;
                PinnedListPanel.Children.Add(item);
            }
        }

        private async Task TogglePinAsync(MessageDto message)
        {
            var result = await api.PinMessageAsync(details.Id, message.Id);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await LoadMessagesAsync(true);
        }

        private void StartEditing(MessageDto message)
        {
            editingMessageId = message.Id;
            InputBox.Text = message.Text;
            InputBox.CaretIndex = InputBox.Text.Length;
            InputBox.Focus();
            SendButton.Content = "Сохранить";
            CancelEditButton.Visibility = Visibility.Visible;
        }

        private async Task DeleteMessageAsync(MessageDto message)
        {
            var answer = MessageBox.Show(Window.GetWindow(this), "Удалить сообщение?", "Echo", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.DeleteMessageAsync(details.Id, message.Id);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await LoadMessagesAsync(true);
            ChatUpdated?.Invoke(this, EventArgs.Empty);
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            await SendAsync();
        }

        private async void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                e.Handled = true;
                await SendAsync();
            }
        }

        private async Task SendAsync()
        {
            if (details.Type == "personal" && details.ContactBlocked)
            {
                MessageBox.Show(Window.GetWindow(this), "Нельзя отправить сообщение заблокированному пользователю.", "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var text = InputBox.Text.Trim();
            if (text.Length == 0)
            {
                return;
            }

            SendButton.IsEnabled = false;
            ApiResult<object> status;

            if (editingMessageId is int messageId)
            {
                var result = await api.EditMessageAsync(details.Id, messageId, text);
                status = result.Ok ? ApiResult<object>.Success(new object()) : ApiResult<object>.Fail(result.Error!);
            }
            else
            {
                var result = await api.SendMessageAsync(details.Id, text);
                status = result.Ok ? ApiResult<object>.Success(new object()) : ApiResult<object>.Fail(result.Error!);
            }

            SendButton.IsEnabled = true;

            if (!status.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), status.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            InputBox.Clear();
            ResetEditing();
            await LoadMessagesAsync(true);
            await api.MarkReadAsync(details.Id);
            ChatUpdated?.Invoke(this, EventArgs.Empty);
            ScrollToEnd();
            InputBox.Focus();
        }

        private void CancelEditButton_Click(object sender, RoutedEventArgs e)
        {
            InputBox.Clear();
            ResetEditing();
        }

        private void ResetEditing()
        {
            editingMessageId = null;
            SendButton.Content = "Отправить";
            CancelEditButton.Visibility = Visibility.Collapsed;
        }

        private async void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            muted = !muted;
            var result = await api.MuteChatAsync(details.Id, muted);
            if (!result.Ok)
            {
                muted = !muted;
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            UpdateMuteButton();
            ChatUpdated?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateMuteButton()
        {
            MuteButton.Content = muted ? "🔔 Включить" : "🔕 Без звука";
        }

        private void HeaderInfo_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (details.Type == "group")
            {
                GroupProfileRequested?.Invoke(this, details);
                return;
            }

            if (details.PeerUserId is not null)
            {
                UserProfileRequested?.Invoke(this, details);
            }
        }

        private void PinnedBar_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            PinnedPopup.IsOpen = !PinnedPopup.IsOpen;
        }

        private void ScrollToEnd()
        {
            Dispatcher.BeginInvoke(new Action(() => MessagesScroll.ScrollToEnd()), DispatcherPriority.Background);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            timer.Stop();
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
