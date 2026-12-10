using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class CreatePersonalChatView : UserControl
    {
        private readonly ApiClient api;
        private readonly List<ContactDto> contacts = new List<ContactDto>();
        private ContactDto? selected;

        public event EventHandler? BackRequested;
        public event EventHandler<int>? ChatOpened;

        public CreatePersonalChatView(ApiClient api)
        {
            InitializeComponent();
            this.api = api;
            Loaded += CreatePersonalChatView_Loaded;
        }

        private async void CreatePersonalChatView_Loaded(object sender, RoutedEventArgs e)
        {
            var result = await api.GetContactsAsync();
            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            contacts.AddRange(result.Data!.Where(item => !item.IsBlocked));
            BuildList();
        }

        private void BuildList()
        {
            ContactsPanel.Children.Clear();

            if (contacts.Count == 0)
            {
                ContactsPanel.Children.Add(new TextBlock
                {
                    Text = "Сначала создайте контакт.",
                    Style = (Style)FindResource("MutedText")
                });
                return;
            }

            foreach (var contact in contacts)
            {
                var button = new Button
                {
                    Style = (Style)FindResource("CardButton"),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    IsEnabled = contact.ContactUserId is not null,
                    Tag = contact
                };

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var avatar = new Border
                {
                    Width = 38,
                    Height = 38,
                    CornerRadius = new CornerRadius(19),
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
                        FontSize = 14,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                var info = new StackPanel
                {
                    Margin = new Thickness(10, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                info.Children.Add(new TextBlock
                {
                    Text = $"{contact.FirstName} {contact.LastName}".Trim(),
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold
                });
                info.Children.Add(new TextBlock
                {
                    Text = contact.ContactUserId is null ? "не привязан к пользователю" : "@" + contact.Username,
                    Style = (Style)FindResource("MutedText"),
                    Margin = new Thickness(0, 2, 0, 0)
                });

                Grid.SetColumn(avatar, 0);
                Grid.SetColumn(info, 1);
                grid.Children.Add(avatar);
                grid.Children.Add(info);
                button.Content = grid;

                button.Click += (_, _) =>
                {
                    selected = contact;
                    CreateButton.IsEnabled = true;
                    HintTextBlock.Text = $"Выбран: {contact.FirstName} {contact.LastName}";
                };

                ContactsPanel.Children.Add(button);
            }
        }

        private async void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            if (selected is null)
            {
                ShowError("Выберите контакт.");
                return;
            }

            CreateButton.IsEnabled = false;
            var result = await api.CreatePersonalChatAsync(selected.Id);
            CreateButton.IsEnabled = true;

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            ChatOpened?.Invoke(this, result.Data!.Id);
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
