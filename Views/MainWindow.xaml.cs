using EchoChat.Client.Api;
using EchoChat.Contracts;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace EchoChat.Client.Views
{
    public partial class MainWindow : Window
    {
        private enum MusicPanelState
        {
            Collapsed,
            Normal,
            Expanded
        }

        private readonly ApiClient api;
        private readonly MediaPlayer player = new MediaPlayer();
        private readonly DispatcherTimer crystalTimer = new DispatcherTimer();
        private readonly DispatcherTimer chatTimer = new DispatcherTimer();
        private readonly DispatcherTimer musicTimer = new DispatcherTimer();

        private MusicTrackDto? currentTrack;
        private MusicPanelState musicState = MusicPanelState.Collapsed;
        private bool sliderDragging;
        private bool isPlaying;
        private int unreadCount;
        private int notifyUnreadCount;
        private bool unreadInitialized;
        private double rotationAngle;

        public MainWindow(ApiClient api)
        {
            InitializeComponent();
            this.api = api;

            Loaded += MainWindow_Loaded;

            crystalTimer.Interval = TimeSpan.FromMilliseconds(33);
            crystalTimer.Tick += CrystalTimer_Tick;

            chatTimer.Interval = TimeSpan.FromSeconds(6);
            chatTimer.Tick += ChatTimer_Tick;

            musicTimer.Interval = TimeSpan.FromMilliseconds(400);
            musicTimer.Tick += MusicTimer_Tick;

            player.ScrubbingEnabled = true;
            player.MediaOpened += Player_MediaOpened;
            player.MediaEnded += Player_MediaEnded;
            player.MediaFailed += Player_MediaFailed;

            SetMusicState(MusicPanelState.Collapsed);
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var profile = await api.LoadProfileAsync();
            if (!profile.Ok)
            {
                MessageBox.Show(this, profile.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            var settings = await api.GetSettingsAsync();
            if (settings.Ok)
            {
                Session.Settings = settings.Data;
                ThemeManager.Apply(settings.Data!.Theme);
                ThemeManager.ApplyFontScale(RootGrid, settings.Data.FontSize);
                player.Volume = settings.Data.Volume / 100.0;
            }
            else
            {
                ThemeManager.Apply(Session.Settings?.Theme);
            }

            UpdateStatusView();
            StartCrystalAnimations();
            crystalTimer.Start();
            chatTimer.Start();
            musicTimer.Start();

            await RefreshUnreadAsync();
        }

        private void CreateButton_Click(object sender, RoutedEventArgs e)
        {
            ShowCreateSelection();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowSettings();
        }

        private void GroupChatsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowChats(true);
        }

        private void PersonalChatsButton_Click(object sender, RoutedEventArgs e)
        {
            ShowChats(false);
        }

        private void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            ShowProfile();
        }

        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            var view = new SearchView(api);
            view.BackRequested += (_, _) => ShowHome();
            view.ChatSelected += (_, chatId) => ShowChat(chatId);
            PageHost.Content = view;
            OverlayHost.Content = null;
            UpdateCrystalVisibility();
        }

        private void ShowHome()
        {
            PageHost.Content = null;
            OverlayHost.Content = null;
            UpdateCrystalVisibility();
        }

        private void ShowCreateSelection()
        {
            OverlayHost.Content = null;

            var view = new CreateSelectionView();
            view.BackRequested += (_, _) => ShowHome();
            view.TargetSelected += (_, target) =>
            {
                switch (target)
                {
                    case CreateTarget.Contact:
                        ShowCreateContact(null);
                        break;
                    case CreateTarget.Group:
                        ShowCreateGroup(null);
                        break;
                    case CreateTarget.PersonalChat:
                        ShowCreatePersonalChat();
                        break;
                }
            };

            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowCreateContact(ContactDto? contact)
        {
            OverlayHost.Content = null;

            var view = new CreateContactView(api, contact);
            view.BackRequested += (_, _) => ShowCreateSelection();
            view.Saved += (_, _) => ShowContacts();
            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowCreateGroup(ChatDetails? chat)
        {
            OverlayHost.Content = null;

            var view = new CreateGroupView(api, chat);
            view.BackRequested += (_, _) => ShowCreateSelection();
            view.Saved += (_, chatId) => ShowChat(chatId);
            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowCreatePersonalChat()
        {
            OverlayHost.Content = null;

            var view = new CreatePersonalChatView(api);
            view.BackRequested += (_, _) => ShowCreateSelection();
            view.ChatOpened += (_, chatId) => ShowChat(chatId);
            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowSettings()
        {
            OverlayHost.Content = null;

            var view = new SettingsView(api);
            view.BackRequested += (_, _) => ShowHome();
            view.SettingsChanged += (_, settings) =>
            {
                ThemeManager.Apply(settings.Theme);
                ThemeManager.ApplyFontScale(RootGrid, settings.FontSize);
                player.Volume = settings.Volume / 100.0;
            };
            view.LogoutRequested += (_, _) => SwitchAccount();
            view.AdminRequested += (_, _) => ShowAdmin();
            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowAdmin()
        {
            PageHost.Content = null;
            OverlayHost.Content = null;

            var view = new AdminView(api);
            view.BackRequested += (_, _) => ShowSettings();
            view.ChatOpenRequested += (_, chatId) => ShowChat(chatId);
            PageHost.Content = view;
            UpdateCrystalVisibility();
        }

        private async void ShowChats(bool isGroup)
        {
            PageHost.Content = null;
            OverlayHost.Content = new TextBlock
            {
                Text = "Загрузка...",
                Style = (Style)FindResource("HintText"),
                VerticalAlignment = VerticalAlignment.Center
            };

            UpdateCrystalVisibility();

            var result = await api.GetChatsAsync(isGroup ? "group" : "personal");
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShowHome();
                return;
            }

            var view = new ChatsView(isGroup, result.Data!);
            view.BackRequested += (_, _) => ShowHome();
            view.ChatSelected += (_, chatId) => ShowChat(chatId);
            view.CreateRequested += (_, _) =>
            {
                if (isGroup)
                {
                    ShowCreateGroup(null);
                }
                else
                {
                    ShowCreatePersonalChat();
                }
            };

            OverlayHost.Content = view;
            AnimateChatList(view);
            UpdateCrystalVisibility();
        }

        private async void ShowChat(int chatId)
        {
            var details = await api.GetChatAsync(chatId);
            if (!details.Ok)
            {
                MessageBox.Show(this, details.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await api.MarkReadAsync(chatId);

            var view = new ChatView(api, details.Data!);
            view.BackRequested += (_, _) => ShowHome();
            view.ChatUpdated += async (_, _) => await RefreshUnreadAsync();
            view.UserProfileRequested += (_, chat) => ShowUserProfile(chat);
            view.GroupProfileRequested += (_, chat) => ShowGroupProfile(chat);
            PageHost.Content = view;
            OverlayHost.Content = null;
            UpdateCrystalVisibility();

            await RefreshUnreadAsync();
        }

        private void ShowProfile()
        {
            PageHost.Content = null;

            var view = new ProfileView(api);
            view.BackRequested += (_, _) => ShowHome();
            view.EditProfileRequested += (_, _) => ShowEditProfile();
            view.ContactsRequested += (_, _) => ShowContacts();
            view.BlacklistRequested += (_, _) => ShowBlacklist();
            view.MusicRequested += (_, _) => ShowMusic();
            view.ThemesRequested += (_, _) => ShowThemes();
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowEditProfile()
        {
            PageHost.Content = null;

            var view = new EditProfileView(api);
            view.BackRequested += (_, _) => ShowProfile();
            view.Saved += (_, _) => ShowProfile();
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private async void ShowContacts()
        {
            PageHost.Content = null;
            OverlayHost.Content = new TextBlock
            {
                Text = "Загрузка...",
                Style = (Style)FindResource("HintText"),
                VerticalAlignment = VerticalAlignment.Center
            };
            UpdateCrystalVisibility();

            var result = await api.GetContactsAsync();
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShowHome();
                return;
            }

            var view = new ContactsView(api, result.Data!);
            view.BackRequested += (_, _) => ShowProfile();
            view.CreateRequested += (_, _) => ShowCreateContact(null);
            view.EditRequested += (_, contact) => ShowCreateContact(contact);
            view.ChatRequested += (_, contactId) => OpenPersonalChat(contactId);

            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private async void OpenPersonalChat(int contactId)
        {
            var result = await api.CreatePersonalChatAsync(contactId);
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ShowChat(result.Data!.Id);
        }

        private async void ShowBlacklist()
        {
            PageHost.Content = null;
            OverlayHost.Content = new TextBlock
            {
                Text = "Загрузка...",
                Style = (Style)FindResource("HintText"),
                VerticalAlignment = VerticalAlignment.Center
            };
            UpdateCrystalVisibility();

            var result = await api.GetContactsAsync(true);
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShowProfile();
                return;
            }

            var view = new BlacklistView(api, result.Data!);
            view.BackRequested += (_, _) => ShowProfile();
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowMusic()
        {
            PageHost.Content = null;

            var view = new MusicView(api, currentTrack);
            view.BackRequested += (_, _) => ShowProfile();
            view.PlayRequested += (_, track) => PlayTrack(track);
            view.ProfileMusicChanged += (_, _) => { };
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowThemes()
        {
            PageHost.Content = null;

            var view = new ThemesView();
            view.BackRequested += (_, _) => ShowProfile();
            view.ThemeChanged += async (_, theme) =>
            {
                await SaveThemeAsync(theme);
                view.RefreshCurrentText();
            };
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowUserProfile(ChatDetails chat)
        {
            var view = new UserProfileView(api, chat);
            view.BackRequested += (_, _) => ShowChat(chat.Id);
            view.Changed += (_, _) => ShowChat(chat.Id);
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void ShowGroupProfile(ChatDetails chat)
        {
            var view = new GroupProfileView(api, chat);
            view.BackRequested += (_, _) => ShowChat(chat.Id);
            view.Changed += (_, _) => ShowChat(chat.Id);
            view.Left += (_, _) => ShowHome();
            OverlayHost.Content = view;
            UpdateCrystalVisibility();
        }

        private void UpdateCrystalVisibility()
        {
            var isHome = PageHost.Content is null && OverlayHost.Content is null;
            CrystalHost.Visibility = isHome ? Visibility.Visible : Visibility.Collapsed;

            if (!isHome)
            {
                StatusPopup.IsOpen = false;
            }
        }

        private void AnimateChatList(FrameworkElement view)
        {
            var transform = new TranslateTransform(-46, 0);
            view.RenderTransform = transform;
            view.Opacity = 0;

            var slide = new DoubleAnimation(0, TimeSpan.FromMilliseconds(260))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            var fade = new DoubleAnimation(1, TimeSpan.FromMilliseconds(220));
            transform.BeginAnimation(TranslateTransform.XProperty, slide);
            view.BeginAnimation(OpacityProperty, fade);
        }

        private async Task RefreshUnreadAsync()
        {
            var personal = await api.GetChatsAsync("personal");
            var group = await api.GetChatsAsync("group");

            var total = 0;
            var notify = 0;

            if (personal.Ok)
            {
                total += personal.Data!.Sum(item => item.UnreadCount);
                notify += personal.Data!.Where(item => !item.IsMuted).Sum(item => item.UnreadCount);
            }

            if (group.Ok)
            {
                total += group.Data!.Sum(item => item.UnreadCount);
                notify += group.Data!.Where(item => !item.IsMuted).Sum(item => item.UnreadCount);
            }

            if (unreadInitialized && notify > notifyUnreadCount)
            {
                NotifyCrystal();
            }

            unreadCount = total;
            notifyUnreadCount = notify;
            unreadInitialized = true;
        }

        private async void ChatTimer_Tick(object? sender, EventArgs e)
        {
            await RefreshUnreadAsync();
        }

        private void CrystalTimer_Tick(object? sender, EventArgs e)
        {
            rotationAngle = (rotationAngle + 0.035 + unreadCount * 0.001) % (Math.PI * 2);
            CrystalHorizontalScale.ScaleX = Math.Cos(rotationAngle);
        }

        private void StartCrystalAnimations()
        {
            var floatAnimation = new DoubleAnimation(-7, 7, TimeSpan.FromSeconds(2.6))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            CrystalFloat.BeginAnimation(TranslateTransform.YProperty, floatAnimation);
            StartGlowPulse();
        }

        private void StartGlowPulse()
        {
            var pulse = new DoubleAnimation(0.34, 0.52, TimeSpan.FromSeconds(1.7))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            CrystalGlow.BeginAnimation(OpacityProperty, pulse);
        }

        private void NotifyCrystal()
        {
            var shake = new DoubleAnimationUsingKeyFrames();
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(-10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(70))));
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(9, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140))));
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(210))));
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300))));
            CrystalShake.BeginAnimation(TranslateTransform.XProperty, shake);

            var glow = new DoubleAnimation(1, 0.45, TimeSpan.FromMilliseconds(700));
            glow.Completed += (_, _) => StartGlowPulse();
            CrystalGlow.BeginAnimation(OpacityProperty, glow);

            if (Session.Settings?.SoundEnabled == true && Session.Profile?.Status != "dnd")
            {
                SystemSounds.Asterisk.Play();
            }
        }

        private void CrystalHost_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            StatusPopup.IsOpen = !StatusPopup.IsOpen;
        }

        private async void StatusOnlineButton_Click(object sender, RoutedEventArgs e)
        {
            await SetStatusAsync("online");
        }

        private async void StatusGhostButton_Click(object sender, RoutedEventArgs e)
        {
            await SetStatusAsync("ghost");
        }

        private async void StatusDndButton_Click(object sender, RoutedEventArgs e)
        {
            await SetStatusAsync("dnd");
        }

        private async Task SetStatusAsync(string status)
        {
            var result = await api.UpdateStatusAsync(status);
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Session.SetProfile(result.Data!);
            StatusPopup.IsOpen = false;
            UpdateStatusView();
        }

        private void UpdateStatusView()
        {
            var status = Session.Profile?.Status ?? "online";
            var color = status switch
            {
                "ghost" => Color.FromRgb(186, 230, 253),
                "dnd" => Color.FromRgb(254, 240, 138),
                _ => Color.FromRgb(248, 250, 252)
            };

            CrystalBody.Fill = CreateCrystalBrush(color);
            CrystalGlow.Fill = CreateGlowBrush(color);
            CrystalShadow.Color = color;
            CrystalStatusText.Text = status switch
            {
                "ghost" => "призрак",
                "dnd" => "не тревожить",
                _ => "в сети"
            };
            CrystalStatusText.Foreground = new SolidColorBrush(color);
        }

        private static Brush CreateCrystalBrush(Color color)
        {
            return new RadialGradientBrush
            {
                Center = new Point(0.42, 0.34),
                GradientOrigin = new Point(0.42, 0.34),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Colors.White, 0),
                    new GradientStop(color, 0.52),
                    new GradientStop(Color.FromArgb(255, (byte)(color.R / 3), (byte)(color.G / 3), (byte)(color.B / 3)), 1)
                }
            };
        }

        private static Brush CreateGlowBrush(Color color)
        {
            return new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(color, 0),
                    new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1)
                }
            };
        }

        private void MusicPlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentTrack is null)
            {
                ShowMusic();
                return;
            }

            if (player.Source is null)
            {
                PlayTrack(currentTrack);
                return;
            }

            if (isPlaying)
            {
                player.Pause();
                isPlaying = false;
            }
            else
            {
                player.Play();
                isPlaying = true;
            }

            UpdatePlayIcon();
        }

        private void MusicStopButton_Click(object sender, RoutedEventArgs e)
        {
            player.Stop();
            isPlaying = false;
            UpdatePlayIcon();
            MusicSlider.Value = 0;
            MusicCurrentText.Text = "0:00";
        }

        private async void MusicAddButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentTrack is null)
            {
                ShowMusic();
                return;
            }

            var result = await api.SetProfileMusicAsync(currentTrack.Id);
            if (!result.Ok)
            {
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show(this, "Песня прикреплена к профилю.", "Echo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void MusicCoverButton_Click(object sender, RoutedEventArgs e)
        {
            ShowMusic();
        }

        private void MusicExpandButton_Click(object sender, RoutedEventArgs e)
        {
            SetMusicState(MusicPanelState.Expanded);
        }

        private void MusicCollapseButton_Click(object sender, RoutedEventArgs e)
        {
            SetMusicState(MusicPanelState.Collapsed);
        }

        private void SetMusicState(MusicPanelState state)
        {
            musicState = state;
            var height = new DoubleAnimation(
                state switch
                {
                    MusicPanelState.Collapsed => 54,
                    MusicPanelState.Expanded => 210,
                    _ => 112
                },
                TimeSpan.FromMilliseconds(180));

            MusicBar.BeginAnimation(HeightProperty, height);

            var cover = state switch
            {
                MusicPanelState.Collapsed => 34,
                MusicPanelState.Expanded => 100,
                _ => 72
            };

            MusicCoverButton.Width = cover;
            MusicCoverButton.Height = cover;
            MusicProgressPanel.Visibility = state == MusicPanelState.Collapsed ? Visibility.Collapsed : Visibility.Visible;
            MusicArtistText.Visibility = state == MusicPanelState.Collapsed ? Visibility.Collapsed : Visibility.Visible;
            MusicPlayButton.Visibility = state == MusicPanelState.Collapsed ? Visibility.Collapsed : Visibility.Visible;
            MusicStopButton.Visibility = state == MusicPanelState.Collapsed ? Visibility.Collapsed : Visibility.Visible;
            MusicAddButton.Visibility = state == MusicPanelState.Collapsed ? Visibility.Collapsed : Visibility.Visible;
            MusicExpandButton.Visibility = state == MusicPanelState.Expanded ? Visibility.Collapsed : Visibility.Visible;
            MusicCollapseButton.Visibility = state == MusicPanelState.Expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PlayTrack(MusicTrackDto track)
        {
            try
            {
                currentTrack = track;
                var metadata = AudioMetadata.Read(track.FilePath);
                var title = string.IsNullOrWhiteSpace(metadata.Title) ? track.Title : metadata.Title;
                var artist = string.IsNullOrWhiteSpace(metadata.Artist) ? track.Artist : metadata.Artist;
                player.Open(new Uri(Path.GetFullPath(track.FilePath)));
                player.Play();
                isPlaying = true;
                UpdatePlayIcon();
                MusicTitleText.Text = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(track.FilePath) : title;
                MusicArtistText.Text = string.IsNullOrWhiteSpace(artist) || artist == "Неизвестный исполнитель" ? "Исполнитель не указан" : artist;
                MusicCoverPlaceholder.Visibility = Visibility.Visible;
                MusicCoverImage.Source = null;
                MusicSlider.Value = 0;
                MusicCurrentText.Text = "0:00";
                MusicDurationText.Text = "0:00";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Не удалось воспроизвести песню: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Player_MediaOpened(object? sender, EventArgs e)
        {
            if (player.NaturalDuration.HasTimeSpan)
            {
                var duration = player.NaturalDuration.TimeSpan;
                MusicSlider.Maximum = Math.Max(1, duration.TotalSeconds);
                MusicDurationText.Text = FormatTime(duration);
            }
        }

        private void Player_MediaEnded(object? sender, EventArgs e)
        {
            isPlaying = false;
            UpdatePlayIcon();
            MusicSlider.Value = 0;
            MusicCurrentText.Text = "0:00";
        }

        private void Player_MediaFailed(object? sender, ExceptionEventArgs e)
        {
            Debug.WriteLine($"Не удалось воспроизвести песню: {e.ErrorException.Message}");
            isPlaying = false;
            UpdatePlayIcon();
            MusicSlider.Value = 0;
            MusicCurrentText.Text = "0:00";
        }

        private void UpdatePlayIcon()
        {
            MusicPlayIcon.Visibility = isPlaying ? Visibility.Collapsed : Visibility.Visible;
            MusicPauseIcon.Visibility = isPlaying ? Visibility.Visible : Visibility.Collapsed;
        }

        private void MusicTimer_Tick(object? sender, EventArgs e)
        {
            if (currentTrack is null || !player.NaturalDuration.HasTimeSpan || sliderDragging)
            {
                return;
            }

            var duration = player.NaturalDuration.TimeSpan;
            MusicSlider.Maximum = Math.Max(1, duration.TotalSeconds);
            MusicSlider.Value = player.Position.TotalSeconds;
            MusicCurrentText.Text = FormatTime(player.Position);
            MusicDurationText.Text = FormatTime(duration);
        }

        private void MusicSlider_DragStarted(object sender, RoutedEventArgs e)
        {
            sliderDragging = true;
        }

        private void MusicSlider_DragCompleted(object sender, RoutedEventArgs e)
        {
            sliderDragging = false;
            SeekToSlider();
        }

        private void MusicSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            SeekToSlider();
        }

        private void SeekToSlider()
        {
            if (currentTrack is null || !player.NaturalDuration.HasTimeSpan)
            {
                return;
            }

            player.Position = TimeSpan.FromSeconds(MusicSlider.Value);
            MusicCurrentText.Text = FormatTime(TimeSpan.FromSeconds(MusicSlider.Value));
        }

        private static string FormatTime(TimeSpan time) =>
            time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");

        private async Task SaveThemeAsync(string theme)
        {
            var settings = Session.Settings;
            if (settings is null)
            {
                return;
            }

            var request = new SaveSettingsRequest(
                settings.FontSize,
                settings.SoundEnabled,
                settings.Volume,
                theme,
                settings.ShowLastSeen,
                settings.ShowBio,
                settings.ShowMusic);

            Session.Settings = settings with { Theme = theme };
            ThemeManager.Apply(theme);

            var result = await api.SaveSettingsAsync(request);
            if (!result.Ok)
            {
                Session.Settings = settings;
                ThemeManager.Apply(settings.Theme);
                MessageBox.Show(this, result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Session.Settings = result.Data;
            ThemeManager.Apply(result.Data!.Theme);
        }

        private void SwitchAccount()
        {
            try
            {
                api.LogoutAsync().Wait(TimeSpan.FromSeconds(3));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось завершить сессию: {ex.Message}");
            }

            var login = new LoginWindow();
            login.Show();
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            crystalTimer.Stop();
            chatTimer.Stop();
            musicTimer.Stop();
            player.Close();

            base.OnClosed(e);

            try
            {
                api.LogoutAsync().Wait(TimeSpan.FromSeconds(2));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось завершить сессию: {ex.Message}");
            }

            api.Dispose();
        }
    }
}
