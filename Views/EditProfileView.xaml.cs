using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class EditProfileView : UserControl
    {
        private readonly ApiClient api;
        private string? avatarBase64;
        private string? bannerBase64;

        public event EventHandler? BackRequested;
        public event EventHandler? Saved;

        public EditProfileView(ApiClient api)
        {
            InitializeComponent();
            this.api = api;

            var profile = Session.Profile;
            FirstNameBox.Text = profile?.FirstName;
            LastNameBox.Text = profile?.LastName;
            PhoneBox.Text = profile?.Phone;
            BioBox.Text = profile?.Bio;
            avatarBase64 = profile?.AvatarBase64;
            bannerBase64 = profile?.BannerBase64;

            ApplyImages();
        }

        private void ApplyImages()
        {
            var avatar = Images.FromBase64(avatarBase64);
            AvatarImage.Source = avatar;
            AvatarText.Visibility = avatar is null ? Visibility.Visible : Visibility.Collapsed;
            AvatarText.Text = UiText.Initials($"{FirstNameBox.Text} {LastNameBox.Text}".Trim());
            AvatarBorder.Background = avatar is null
                ? UiText.AvatarBrush($"{FirstNameBox.Text} {LastNameBox.Text}")
                : new ImageBrush(avatar) { Stretch = Stretch.UniformToFill };

            var banner = Images.FromBase64(bannerBase64);
            BannerImage.Source = banner;
            BannerHint.Visibility = banner is null ? Visibility.Visible : Visibility.Collapsed;

            if (banner is null)
            {
                BannerBorder.Background = (Brush)FindResource("InputBackgroundBrush");
            }
            else
            {
                BannerBorder.Background = new ImageBrush(banner) { Stretch = Stretch.UniformToFill };
            }
        }

        private void AvatarBorder_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Аватарка профиля",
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
            ApplyImages();
        }

        private void BannerBorder_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Баннер профиля",
                Filter = "Картинки|*.png;*.jpg;*.jpeg;*.bmp;*.gif"
            };

            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            {
                return;
            }

            var info = new FileInfo(dialog.FileName);
            if (info.Length > 6 * 1024 * 1024)
            {
                ShowError("Баннер слишком большой. Выберите файл до 6 МБ.");
                return;
            }

            bannerBase64 = Images.ToBase64(dialog.FileName);
            ApplyImages();
        }

        private void PhoneBox_LostFocus(object sender, System.Windows.RoutedEventArgs e)
        {
            PhoneBox.Text = PhoneNumberFormatter.FormatRussian(PhoneBox.Text);
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (string.IsNullOrWhiteSpace(FirstNameBox.Text) || string.IsNullOrWhiteSpace(LastNameBox.Text))
            {
                ShowError("Введите имя и фамилию.");
                return;
            }

            var request = new UpdateProfileRequest(
                FirstNameBox.Text.Trim(),
                LastNameBox.Text.Trim(),
                string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneNumberFormatter.Normalize(PhoneBox.Text),
                string.IsNullOrWhiteSpace(BioBox.Text) ? null : BioBox.Text.Trim(),
                avatarBase64,
                bannerBase64);

            SaveButton.IsEnabled = false;
            var result = await api.UpdateProfileAsync(request);
            SaveButton.IsEnabled = true;

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            Session.SetProfile(result.Data!);
            Saved?.Invoke(this, EventArgs.Empty);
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
