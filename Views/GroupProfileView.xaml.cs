using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class GroupProfileView : UserControl
    {
        private readonly ApiClient api;
        private readonly ChatDetails details;
        private string? avatarBase64;
        private bool muted;

        public event EventHandler? BackRequested;
        public event EventHandler? Changed;
        public event EventHandler? Left;

        public GroupProfileView(ApiClient api, ChatDetails details)
        {
            InitializeComponent();
            this.api = api;
            this.details = details;
            muted = details.IsMuted;
            avatarBase64 = details.AvatarBase64;

            TitleBox.Text = details.Title;
            DescriptionBox.Text = details.Description;
            RoleText.Text = details.IsAdmin ? "Вы администратор группы" : "Вы участник группы";
            TitleBox.IsReadOnly = !details.IsAdmin;
            DescriptionBox.IsReadOnly = !details.IsAdmin;
            SaveButton.Visibility = details.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

            UpdateAvatar();
            UpdateMuteButton();
        }

        private void UpdateAvatar()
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
            if (!details.IsAdmin)
            {
                return;
            }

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
                HintTextBlock.Text = "Аватарка слишком большая. Выберите файл до 3 МБ.";
                return;
            }

            avatarBase64 = Images.ToBase64(dialog.FileName);
            UpdateAvatar();
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
            {
                HintTextBlock.Text = "Введите название группы.";
                return;
            }

            var request = new UpdateGroupChatRequest(
                TitleBox.Text.Trim(),
                string.IsNullOrWhiteSpace(DescriptionBox.Text) ? null : DescriptionBox.Text.Trim(),
                avatarBase64);

            SaveButton.IsEnabled = false;
            var result = await api.UpdateGroupChatAsync(details.Id, request);
            SaveButton.IsEnabled = true;

            if (!result.Ok)
            {
                HintTextBlock.Text = result.Error!;
                return;
            }

            HintTextBlock.Text = "Профиль группы сохранён.";
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private async void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            muted = !muted;
            var result = await api.MuteChatAsync(details.Id, muted);
            if (!result.Ok)
            {
                muted = !muted;
                HintTextBlock.Text = result.Error!;
                return;
            }

            UpdateMuteButton();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateMuteButton()
        {
            MuteButton.Content = muted ? "🔔 Включить уведомления" : "🔕 Выключить уведомления";
        }

        private async void LeaveButton_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                "Выйти из группы?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.LeaveChatAsync(details.Id);
            if (!result.Ok)
            {
                HintTextBlock.Text = result.Error!;
                return;
            }

            Left?.Invoke(this, EventArgs.Empty);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
