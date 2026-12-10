using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class BlacklistView : UserControl
    {
        private readonly ApiClient api;
        private List<ContactDto> contacts;

        public event EventHandler? BackRequested;

        public BlacklistView(ApiClient api, List<ContactDto> contacts)
        {
            InitializeComponent();
            this.api = api;
            this.contacts = contacts;
            BuildList();
        }

        private void BuildList()
        {
            BlacklistPanel.Children.Clear();

            if (contacts.Count == 0)
            {
                EmptyTextBlock.Visibility = Visibility.Visible;
                return;
            }

            EmptyTextBlock.Visibility = Visibility.Collapsed;

            foreach (var contact in contacts)
            {
                BlacklistPanel.Children.Add(CreateCard(contact));
            }
        }

        private Border CreateCard(ContactDto contact)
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
                Width = 44,
                Height = 44,
                CornerRadius = new CornerRadius(22),
                Background = UiText.AvatarBrush($"{contact.FirstName} {contact.LastName}")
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
                    FontSize = 16,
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
                FontWeight = FontWeights.SemiBold
            });
            info.Children.Add(new TextBlock
            {
                Text = "@" + contact.Username,
                FontSize = 12,
                Foreground = (Brush)FindResource("MutedTextBrush"),
                Margin = new Thickness(0, 3, 0, 0)
            });

            var unblock = new Button
            {
                Content = "Убрать из ЧС",
                Style = (Style)FindResource("GhostButton"),
                Padding = new Thickness(12, 7, 12, 7),
                FontSize = 12
            };
            unblock.Click += async (_, _) => await UnblockAsync(contact);

            Grid.SetColumn(avatar, 0);
            Grid.SetColumn(info, 1);
            Grid.SetColumn(unblock, 2);
            grid.Children.Add(avatar);
            grid.Children.Add(info);
            grid.Children.Add(unblock);

            card.Child = grid;
            return card;
        }

        private async Task UnblockAsync(ContactDto contact)
        {
            var result = await api.BlockContactAsync(contact.Id, false);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            var result = await api.GetContactsAsync(true);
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
    }
}
