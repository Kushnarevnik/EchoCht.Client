using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class CreateGroupView : UserControl
    {
        private readonly ApiClient api;
        private readonly ChatDetails? chat;
        private readonly List<CheckBox> memberBoxes = new List<CheckBox>();
        private string? avatarBase64;

        public event EventHandler? BackRequested;
        public event EventHandler<int>? Saved;

        public CreateGroupView(ApiClient api, ChatDetails? chat)
        {
            InitializeComponent();
            this.api = api;
            this.chat = chat;

            if (chat is not null)
            {
                TitleText.Text = "Редактирование группы";
                SaveButton.Content = "Сохранить";
                TitleBox.Text = chat.Title;
                DescriptionBox.Text = chat.Description;
                avatarBase64 = chat.AvatarBase64;
                ApplyAvatar();
                MembersHint.Text = "Состав участников задаётся при создании группы.";
            }

            Loaded += CreateGroupView_Loaded;
        }

        private async void CreateGroupView_Loaded(object sender, RoutedEventArgs e)
        {
            if (chat is not null)
            {
                MembersPanel.Children.Add(new TextBlock
                {
                    Text = "Редактирование группы доступно администратору.",
                    Style = (Style)FindResource("MutedText")
                });
                return;
            }

            var contacts = await api.GetContactsAsync();
            if (!contacts.Ok)
            {
                MembersPanel.Children.Add(new TextBlock
                {
                    Text = contacts.Error,
                    Style = (Style)FindResource("MutedText"),
                    TextWrapping = TextWrapping.Wrap
                });
                return;
            }

            var available = contacts.Data!.Where(item => item.ContactUserId is not null).ToList();
            if (available.Count == 0)
            {
                MembersPanel.Children.Add(new TextBlock
                {
                    Text = "Нет контактов, привязанных к пользователям.",
                    Style = (Style)FindResource("MutedText")
                });
                return;
            }

            foreach (var contact in available)
            {
                var fullName = $"{contact.FirstName} {contact.LastName}".Trim();
                var avatar = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    ClipToBounds = true,
                    Background = UiText.AvatarBrush(fullName)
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
                        Text = UiText.Initials(fullName),
                        FontSize = 10,
                        FontWeight = FontWeights.Bold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                var content = new StackPanel { Orientation = Orientation.Horizontal };
                content.Children.Add(avatar);
                content.Children.Add(new TextBlock
                {
                    Text = $"{fullName} (@{contact.Username})",
                    VerticalAlignment = VerticalAlignment.Center
                });

                var box = new CheckBox
                {
                    Content = content,
                    Tag = contact.Id
                };

                memberBoxes.Add(box);
                MembersPanel.Children.Add(box);
            }
        }

        private void ApplyAvatar()
        {
            var name = string.IsNullOrWhiteSpace(TitleBox.Text) ? "Группа" : TitleBox.Text;
            AvatarText.Text = UiText.Initials(name);
            AvatarBorder.Background = UiText.AvatarBrush(name);

            var image = Images.FromBase64(avatarBase64);
            if (image is not null)
            {
                AvatarBorder.Background = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
                AvatarText.Visibility = Visibility.Collapsed;
            }
            else
            {
                AvatarText.Visibility = Visibility.Visible;
            }
        }

        private void AvatarBorder_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            AvatarButton_Click(sender, e);
        }

        private void AvatarButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Аватарка группы",
                Filter = "Картинки|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };

            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            {
                return;
            }

            var info = new FileInfo(dialog.FileName);
            if (info.Length > 3 * 1024 * 1024)
            {
                ShowError("Аватарка слишком большая. Выберите файл до 3 МБ.");
                return;
            }

            avatarBase64 = Images.ToBase64(dialog.FileName);
            ApplyAvatar();
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (string.IsNullOrWhiteSpace(TitleBox.Text))
            {
                ShowError("Введите название группы.");
                return;
            }

            SaveButton.IsEnabled = false;
            ApiResult<ChatDetails> result;

            if (chat is null)
            {
                var memberIds = memberBoxes
                    .Where(item => item.IsChecked == true)
                    .Select(item => (int)item.Tag)
                    .ToArray();

                var request = new CreateGroupChatRequest(
                    TitleBox.Text.Trim(),
                    string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(),
                    avatarBase64,
                    memberIds);

                result = await api.CreateGroupChatAsync(request);
            }
            else
            {
                var request = new UpdateGroupChatRequest(
                    TitleBox.Text.Trim(),
                    string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(),
                    avatarBase64);

                result = await api.UpdateGroupChatAsync(chat.Id, request);
            }

            SaveButton.IsEnabled = true;

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            Saved?.Invoke(this, result.Data!.Id);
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

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
