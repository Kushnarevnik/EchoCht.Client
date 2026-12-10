using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class UserProfileView : UserControl
    {
        private readonly ApiClient api;
        private readonly ChatDetails details;
        private ContactDto? contact;
        private bool muted;
        private bool blocked;

        public event EventHandler? BackRequested;
        public event EventHandler? Changed;

        public UserProfileView(ApiClient api, ChatDetails details)
        {
            InitializeComponent();
            this.api = api;
            this.details = details;
            muted = details.IsMuted;
            blocked = details.ContactBlocked;

            UsernameText.Text = string.IsNullOrWhiteSpace(details.PeerUsername) ? "@username" : "@" + details.PeerUsername;
            StatusText.Text = UiText.StatusText(details.PeerStatus, details.PeerLastSeenAt);
            FirstNameBox.Text = details.PeerFirstName;
            LastNameBox.Text = details.PeerLastName;

            AvatarText.Text = UiText.Initials(details.Title);
            AvatarBorder.Background = UiText.AvatarBrush(details.Title);

            var avatar = Images.FromBase64(details.PeerAvatarBase64);
            if (avatar is not null)
            {
                AvatarBorder.Background = new ImageBrush(avatar) { Stretch = Stretch.UniformToFill };
                AvatarText.Visibility = Visibility.Collapsed;
            }

            UpdateButtons();
            Loaded += UserProfileView_Loaded;
        }

        private async void UserProfileView_Loaded(object sender, RoutedEventArgs e)
        {
            var result = await api.GetContactsAsync();
            if (!result.Ok)
            {
                return;
            }

            contact = result.Data!.FirstOrDefault(item => item.Id == details.ContactId);
            if (contact is not null)
            {
                FirstNameBox.Text = contact.FirstName;
                LastNameBox.Text = contact.LastName;
            }
        }

        private async void SaveNameButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FirstNameBox.Text) || string.IsNullOrWhiteSpace(LastNameBox.Text))
            {
                MessageBox.Show(Window.GetWindow(this), "Введите имя и фамилию.", "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ApiResult<ContactDto> result;

            if (contact is null)
            {
                var request = new SaveContactRequest(
                    FirstNameBox.Text.Trim(),
                    LastNameBox.Text.Trim(),
                    details.PeerUsername ?? "user",
                    null,
                    details.PeerAvatarBase64);

                result = await api.CreateContactAsync(request);
            }
            else
            {
                var request = new SaveContactRequest(
                    FirstNameBox.Text.Trim(),
                    LastNameBox.Text.Trim(),
                    contact.Username,
                    contact.Phone,
                    contact.AvatarBase64);

                result = await api.UpdateContactAsync(contact.Id, request);
            }

            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            contact = result.Data!;
            HintTextBlock.Text = "Имя сохранено только у вас.";
            Changed?.Invoke(this, EventArgs.Empty);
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

            UpdateButtons();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private async void BlockButton_Click(object sender, RoutedEventArgs e)
        {
            if (contact is null)
            {
                var created = await api.CreateContactAsync(new SaveContactRequest(
                    details.PeerFirstName ?? "Пользователь",
                    details.PeerLastName ?? string.Empty,
                    details.PeerUsername ?? "user",
                    null,
                    details.PeerAvatarBase64));

                if (!created.Ok)
                {
                    MessageBox.Show(Window.GetWindow(this), created.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                contact = created.Data!;
            }

            var result = await api.BlockContactAsync(contact.Id, !blocked);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            blocked = result.Data!.IsBlocked;
            UpdateButtons();
            HintTextBlock.Text = blocked ? "Пользователь добавлен в черный список." : "Пользователь разблокирован.";
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateButtons()
        {
            MuteButton.Content = muted ? "🔔 Включить уведомления" : "🔕 Выключить уведомления";
            BlockButton.Content = blocked ? "✕ Разблокировать" : "⛔ Заблокировать";
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
