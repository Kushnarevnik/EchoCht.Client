using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class ContactsView : UserControl
    {
        private readonly ApiClient api;
        private List<ContactDto> contacts;

        public event EventHandler? BackRequested;
        public event EventHandler? CreateRequested;
        public event EventHandler<ContactDto>? EditRequested;
        public event EventHandler<int>? ChatRequested;

        public ContactsView(ApiClient api, List<ContactDto> contacts)
        {
            InitializeComponent();
            this.api = api;
            this.contacts = contacts;
            BuildList();
        }

        private void BuildList()
        {
            ContactsPanel.Children.Clear();

            if (contacts.Count == 0)
            {
                EmptyTextBlock.Visibility = Visibility.Visible;
                return;
            }

            EmptyTextBlock.Visibility = Visibility.Collapsed;

            foreach (var contact in contacts)
            {
                ContactsPanel.Children.Add(CreateContactCard(contact));
            }
        }

        private Border CreateContactCard(ContactDto contact)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(140, 18, 26, 36)),
                BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 5, 0, 5)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var avatar = new Border
            {
                Width = 46,
                Height = 46,
                CornerRadius = new CornerRadius(23),
                Background = UiText.AvatarBrush($"{contact.FirstName} {contact.LastName}"),
                ClipToBounds = true
            };

            var image = Images.FromBase64(contact.AvatarBase64);
            if (image is not null)
            {
                avatar.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            }
            else
            {
                avatar.Child = new TextBlock
                {
                    Text = UiText.Initials($"{contact.FirstName} {contact.LastName}"),
                    FontSize = 17,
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

            info.Children.Add(new TextBlock
            {
                Text = $"{contact.FirstName} {contact.LastName}".Trim(),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            var subtitle = "@" + contact.Username;
            if (!string.IsNullOrWhiteSpace(contact.Phone))
            {
                subtitle += "  ·  " + contact.Phone;
            }

            info.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 0, 0)
            });

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var chatButton = new Button
            {
                Content = "💬",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Открыть личный чат",
                Padding = new Thickness(9, 6, 9, 6),
                IsEnabled = contact.ContactUserId is not null
            };
            chatButton.Click += (_, _) => ChatRequested?.Invoke(this, contact.Id);

            var editButton = new Button
            {
                Content = "✎",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Редактировать",
                Padding = new Thickness(9, 6, 9, 6)
            };
            editButton.Click += (_, _) => EditRequested?.Invoke(this, contact);

            var blockButton = new Button
            {
                Content = "⛔",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Добавить в черный список",
                Padding = new Thickness(9, 6, 9, 6)
            };
            blockButton.Click += async (_, _) => await BlockAsync(contact);

            var deleteButton = new Button
            {
                Content = "✕",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Удалить",
                Padding = new Thickness(9, 6, 9, 6)
            };
            deleteButton.Click += async (_, _) => await DeleteAsync(contact);

            actions.Children.Add(chatButton);
            actions.Children.Add(editButton);
            actions.Children.Add(blockButton);
            actions.Children.Add(deleteButton);

            Grid.SetColumn(avatar, 0);
            Grid.SetColumn(info, 1);
            Grid.SetColumn(actions, 2);
            grid.Children.Add(avatar);
            grid.Children.Add(info);
            grid.Children.Add(actions);

            card.Child = grid;
            card.MouseLeftButtonUp += (_, _) =>
            {
                if (contact.ContactUserId is not null)
                {
                    ChatRequested?.Invoke(this, contact.Id);
                }
            };

            return card;
        }

        private async Task BlockAsync(ContactDto contact)
        {
            var result = await api.BlockContactAsync(contact.Id, true);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await ReloadAsync();
        }

        private async Task DeleteAsync(ContactDto contact)
        {
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                $"Удалить контакт «{contact.FirstName} {contact.LastName}»?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.DeleteContactAsync(contact.Id);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            var result = await api.GetContactsAsync();
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            contacts = result.Data!;
            BuildList();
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
