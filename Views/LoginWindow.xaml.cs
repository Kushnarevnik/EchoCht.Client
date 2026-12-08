using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Input;

namespace EchoChat.Client.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            ServerTextBox.Text = AppSettings.LoadServerUrl();
            Loaded += LoginWindow_Loaded;
        }

        private void LoginWindow_Loaded(object sender, RoutedEventArgs e)
        {
            ServerTextBox.Focus();
            ServerTextBox.CaretIndex = ServerTextBox.Text.Length;
        }

        private void LoginTabButton_Click(object sender, RoutedEventArgs e)
        {
            SetRegisterMode(false);
        }

        private void RegisterTabButton_Click(object sender, RoutedEventArgs e)
        {
            SetRegisterMode(true);
        }

        private void SetRegisterMode(bool register)
        {
            LoginPanel.Visibility = register ? Visibility.Collapsed : Visibility.Visible;
            RegisterPanel.Visibility = register ? Visibility.Visible : Visibility.Collapsed;
            LoginTabButton.Style = (Style)FindResource(register ? "TabInactiveButton" : "TabActiveButton");
            RegisterTabButton.Style = (Style)FindResource(register ? "TabActiveButton" : "TabInactiveButton");
            HideError();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            await SubmitAsync(false);
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            await SubmitAsync(true);
        }

        private async Task SubmitAsync(bool register)
        {
            HideError();

            var serverUrl = ServerTextBox.Text.Trim();
            if (!ApiClient.IsValidUrl(serverUrl))
            {
                ShowError("Укажите адрес сервера, например http://localhost:5090");
                return;
            }

            if (register)
            {
                if (string.IsNullOrWhiteSpace(RegisterFirstNameTextBox.Text) ||
                    string.IsNullOrWhiteSpace(RegisterLastNameTextBox.Text))
                {
                    ShowError("Введите имя и фамилию.");
                    return;
                }

                if (RegisterUsernameTextBox.Text.Trim().Length < 3)
                {
                    ShowError("Логин должен быть не короче 3 символов.");
                    return;
                }

                if (RegisterPasswordBox.Password.Length < 8)
                {
                    ShowError("Пароль должен быть не короче 8 символов.");
                    return;
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(LoginUsernameTextBox.Text) ||
                    string.IsNullOrEmpty(LoginPasswordBox.Password))
                {
                    ShowError("Введите логин и пароль.");
                    return;
                }
            }

            SetBusy(true);

            using var api = new ApiClient(serverUrl);
            ApiResult<AuthResponse> result = register
                ? await api.RegisterAsync(
                    RegisterFirstNameTextBox.Text.Trim(),
                    RegisterLastNameTextBox.Text.Trim(),
                    RegisterUsernameTextBox.Text.Trim(),
                    RegisterPasswordBox.Password)
                : await api.LoginAsync(LoginUsernameTextBox.Text.Trim(), LoginPasswordBox.Password);

            SetBusy(false);

            if (!result.Ok)
            {
                ShowError(result.Error!);
                return;
            }

            AppSettings.SaveServerUrl(serverUrl);

            Hide();
            var mainWindow = new MainWindow(api);
            mainWindow.ShowDialog();
            Close();
        }

        private void SetBusy(bool busy)
        {
            LoginButton.IsEnabled = !busy;
            RegisterButton.IsEnabled = !busy;
            LoginTabButton.IsEnabled = !busy;
            RegisterTabButton.IsEnabled = !busy;
            Cursor = busy ? Cursors.Wait : Cursors.Arrow;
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
