using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class CreateContactView : UserControl
    {
        private readonly ApiClient api;
        private readonly ContactDto? contact;
        private string? avatarBase64;

        public event EventHandler? BackRequested;
        public event EventHandler? Saved;

        public CreateContactView(ApiClient api, ContactDto? contact)
        {
            InitializeComponent();
            this.api = api;
            this.contact = contact;

            if (contact is not null)
            {
                TitleText.Text = "Редактирование контакта";
                SaveButton.Content = "Сохранить";
                FirstNameBox.Text = contact.FirstName;
                LastNameBox.Text = contact.LastName;
                UsernameBox.Text = contact.Username;
                PhoneBox.Text = contact.Phone;
                avatarBase64 = contact.AvatarBase64;
                ApplyAvatar();
            }
        }

        private void ApplyAvatar()
        {
            AvatarText.Text = UiText.Initials($"{FirstNameBox.Text} {LastNameBox.Text}".Trim());
            AvatarBorder.Background = UiText.AvatarBrush($"{FirstNameBox.Text} {LastNameBox.Text}");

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

        private void AvatarButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Аватарка контакта",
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

        private async void LookupButton_Click(object sender, RoutedEventArgs e)
        {
            await LookupAsync(true);
        }

        private async void PhoneBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(PhoneBox.Text))
            {
                PhoneBox.Text = PhoneNumberFormatter.FormatRussian(PhoneBox.Text);
                await LookupAsync(false);
            }
        }

        private async void UsernameBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(UsernameBox.Text))
            {
                await LookupAsync(false);
            }
        }

        private async Task LookupAsync(bool manual)
        {
            var value = !string.IsNullOrWhiteSpace(PhoneBox.Text) ? PhoneNumberFormatter.Normalize(PhoneBox.Text) : UsernameBox.Text.Trim();
            if (value.Length < 2)
            {
                if (manual)
                {
                    LookupText.Text = "Введите номер или юзер.";
                }

                return;
            }

            var result = await api.FindUserAsync(value);
            if (!result.Ok)
            {
                LookupText.Text = result.Error!;
                return;
            }

            if (!result.Data!.Found)
            {
                LookupText.Text = manual ? "Пользователь не найден в базе." : string.Empty;
                return;
            }

            FirstNameBox.Text = result.Data.FirstName;
            LastNameBox.Text = result.Data.LastName;
            UsernameBox.Text = result.Data.Username;
            PhoneBox.Text = PhoneNumberFormatter.FormatRussian(result.Data.Phone);
            avatarBase64 = result.Data.AvatarBase64;
            LookupText.Text = $"Найден пользователь @{result.Data.Username}. Данные подставлены.";
            ApplyAvatar();
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            if (string.IsNullOrWhiteSpace(FirstNameBox.Text) || string.IsNullOrWhiteSpace(LastNameBox.Text))
            {
                ShowError("Введите имя и фамилию.");
                return;
            }

            if (string.IsNullOrWhiteSpace(UsernameBox.Text))
            {
                ShowError("Введите юзер контакта.");
                return;
            }

            var request = new SaveContactRequest(
                FirstNameBox.Text.Trim(),
                LastNameBox.Text.Trim(),
                UsernameBox.Text.Trim(),
                string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneNumberFormatter.Normalize(PhoneBox.Text),
                avatarBase64);

            SaveButton.IsEnabled = false;
            var result = contact is null
                ? await api.CreateContactAsync(request)
                : await api.UpdateContactAsync(contact.Id, request);
            SaveButton.IsEnabled = true;

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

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
