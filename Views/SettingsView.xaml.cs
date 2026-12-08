using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;

namespace EchoChat.Client.Views
{
    public partial class SettingsView : UserControl
    {
        private readonly ApiClient api;

        public event EventHandler? BackRequested;
        public event EventHandler<UserSettingsDto>? SettingsChanged;
        public event EventHandler? LogoutRequested;
        public event EventHandler? AdminRequested;

        public SettingsView(ApiClient api)
        {
            InitializeComponent();
            this.api = api;

            AccountText.Text = "@" + Session.Username + (Session.IsAdmin ? " · администратор" : string.Empty);

            if (Session.IsAdmin)
            {
                AdminSectionTitle.Visibility = Visibility.Visible;
                AdminPanel.Visibility = Visibility.Visible;
            }

            var settings = Session.Settings;
            if (settings is not null)
            {
                FontSizeSlider.Value = settings.FontSize;
                SoundCheckBox.IsChecked = settings.SoundEnabled;
                VolumeSlider.Value = settings.Volume;
                ShowLastSeenCheckBox.IsChecked = settings.ShowLastSeen;
                ShowBioCheckBox.IsChecked = settings.ShowBio;
                ShowMusicCheckBox.IsChecked = settings.ShowMusic;
            }

            UpdateLabels();
        }

        private void FontSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            UpdateLabels();
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (FontSizeLabel is null || VolumeLabel is null)
            {
                return;
            }

            FontSizeLabel.Text = $"Размер шрифта: {(int)FontSizeSlider.Value}%";
            VolumeLabel.Text = $"Громкость: {(int)VolumeSlider.Value}%";
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            var request = new SaveSettingsRequest(
                (int)FontSizeSlider.Value,
                SoundCheckBox.IsChecked == true,
                (int)VolumeSlider.Value,
                Session.Settings?.Theme ?? "echo",
                ShowLastSeenCheckBox.IsChecked == true,
                ShowBioCheckBox.IsChecked == true,
                ShowMusicCheckBox.IsChecked == true);

            SaveButton.IsEnabled = false;
            var result = await api.SaveSettingsAsync(request);
            SaveButton.IsEnabled = true;

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            Session.Settings = result.Data;
            SettingsChanged?.Invoke(this, result.Data!);
            MessageBox.Show(Window.GetWindow(this), "Настройки сохранены.", "Echo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            PasswordStatusText.Text = string.Empty;

            if (string.IsNullOrEmpty(CurrentPasswordBox.Password) || string.IsNullOrEmpty(NewPasswordBox.Password))
            {
                PasswordStatusText.Text = "Введите текущий и новый пароль.";
                return;
            }

            var result = await api.ChangePasswordAsync(CurrentPasswordBox.Password, NewPasswordBox.Password);
            if (!result.Ok)
            {
                PasswordStatusText.Text = result.Error!;
                return;
            }

            CurrentPasswordBox.Clear();
            NewPasswordBox.Clear();
            PasswordStatusText.Text = "Пароль изменён.";
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                "Выйти из аккаунта?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes)
            {
                LogoutRequested?.Invoke(this, EventArgs.Empty);
            }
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

        private void AdminButton_Click(object sender, RoutedEventArgs e)
        {
            AdminRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
