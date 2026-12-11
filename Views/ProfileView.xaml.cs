using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class ProfileView : UserControl
    {
        private readonly ApiClient api;

        public event EventHandler? BackRequested;
        public event EventHandler? EditProfileRequested;
        public event EventHandler? ContactsRequested;
        public event EventHandler? BlacklistRequested;
        public event EventHandler? MusicRequested;
        public event EventHandler? ThemesRequested;

        public ProfileView(ApiClient api)
        {
            InitializeComponent();
            this.api = api;

            LoadProfile();
            Loaded += ProfileView_Loaded;
        }

        private async void ProfileView_Loaded(object sender, RoutedEventArgs e)
        {
            var tracks = await api.GetMusicAsync();
            if (!tracks.Ok)
            {
                return;
            }

            var profileTrack = tracks.Data!.FirstOrDefault(item => item.IsProfileMusic);
            if (profileTrack is null)
            {
                MusicTitleText.Text = "Музыка профиля";
                MusicHintText.Text = "Песня не прикреплена";
                return;
            }

            var metadata = AudioMetadata.Read(profileTrack.FilePath);
            MusicTitleText.Text = string.IsNullOrWhiteSpace(metadata.Title) ? profileTrack.Title : metadata.Title;
            var artist = string.IsNullOrWhiteSpace(metadata.Artist) ? profileTrack.Artist : metadata.Artist;
            MusicHintText.Text = string.IsNullOrWhiteSpace(artist) || artist == "Неизвестный исполнитель"
                ? "Исполнитель не указан"
                : artist;
        }

        private void LoadProfile()
        {
            var profile = Session.Profile;

            FullNameTextBlock.Text = string.IsNullOrWhiteSpace(Session.FullName)
                ? "Имя Фамилия"
                : Session.FullName;
            UsernameTextBlock.Text = string.IsNullOrWhiteSpace(Session.Username)
                ? "@username"
                : "@" + Session.Username;
            BioTextBlock.Text = string.IsNullOrWhiteSpace(profile?.Bio)
                ? "Пока не заполнено"
                : profile!.Bio!;
            StatusTextBlock.Text = UiText.StatusText(profile?.Status, profile?.LastSeenAt);
            AvatarInitials.Text = UiText.Initials(Session.FullName);

            var avatar = Images.BrushFromBase64(profile?.AvatarBase64);
            if (avatar is not null)
            {
                AvatarBorder.Background = avatar;
                AvatarInitials.Visibility = Visibility.Collapsed;
            }
            else
            {
                AvatarBorder.Background = UiText.AvatarBrush(Session.FullName);
            }

            var banner = Images.BrushFromBase64(profile?.BannerBase64, 0.9);
            if (banner is not null)
            {
                BannerBorder.Background = banner;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void EditProfileButton_Click(object sender, RoutedEventArgs e)
        {
            EditProfileRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ContactsButton_Click(object sender, RoutedEventArgs e)
        {
            ContactsRequested?.Invoke(this, EventArgs.Empty);
        }

        private void BlacklistButton_Click(object sender, RoutedEventArgs e)
        {
            BlacklistRequested?.Invoke(this, EventArgs.Empty);
        }

        private void MusicButton_Click(object sender, RoutedEventArgs e)
        {
            MusicRequested?.Invoke(this, EventArgs.Empty);
        }

        private void MusicOpenButton_Click(object sender, RoutedEventArgs e)
        {
            MusicRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ThemesButton_Click(object sender, RoutedEventArgs e)
        {
            ThemesRequested?.Invoke(this, EventArgs.Empty);
        }

    }
}
