using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class MusicView : UserControl
    {
        private readonly ApiClient api;
        private readonly List<MusicTrackDto> tracks = new List<MusicTrackDto>();
        private MusicTrackDto? selected;

        public event EventHandler? BackRequested;
        public event EventHandler<MusicTrackDto>? PlayRequested;
        public event EventHandler? ProfileMusicChanged;

        public MusicView(ApiClient api, MusicTrackDto? currentTrack)
        {
            InitializeComponent();
            this.api = api;

            if (currentTrack is not null)
            {
                Select(currentTrack);
            }

            Loaded += MusicView_Loaded;
        }

        private async void MusicView_Loaded(object sender, RoutedEventArgs e)
        {
            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            var result = await api.GetMusicAsync();
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            tracks.Clear();
            tracks.AddRange(result.Data!.Select(track =>
            {
                var metadata = AudioMetadata.Read(track.FilePath);
                var fallbackTitle = Path.GetFileNameWithoutExtension(track.FilePath);
                return track with
                {
                    Title = string.IsNullOrWhiteSpace(metadata.Title)
                        ? (string.IsNullOrWhiteSpace(track.Title) ? fallbackTitle : track.Title)
                        : metadata.Title,
                    Artist = string.IsNullOrWhiteSpace(metadata.Artist)
                        ? (string.IsNullOrWhiteSpace(track.Artist) || track.Artist == "Неизвестный исполнитель" ? "Исполнитель не указан" : track.Artist)
                        : metadata.Artist
                };
            }));
            BuildList();

            if (selected is not null)
            {
                selected = tracks.FirstOrDefault(item => item.Id == selected.Id);
                if (selected is not null)
                {
                    Select(selected);
                }
            }
        }

        private void BuildList()
        {
            TracksPanel.Children.Clear();

            if (tracks.Count == 0)
            {
                EmptyTextBlock.Visibility = Visibility.Visible;
                return;
            }

            EmptyTextBlock.Visibility = Visibility.Collapsed;

            foreach (var track in tracks)
            {
                TracksPanel.Children.Add(CreateTrackCard(track));
            }
        }

        private Border CreateTrackCard(MusicTrackDto track)
        {
            var card = new Border
            {
                Background = track.IsProfileMusic
                    ? (Brush)FindResource("AccentSoftBrush")
                    : (Brush)FindResource("SurfaceBrush"),
                BorderBrush = (Brush)FindResource("PanelBorderBrush"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 4, 0, 4)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var titleStack = new StackPanel { Orientation = Orientation.Horizontal };
            titleStack.Children.Add(new TextBlock
            {
                Text = track.Title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold
            });

            if (track.IsProfileMusic)
            {
                titleStack.Children.Add(new TextBlock
                {
                    Text = "  ★ музыка профиля",
                    FontSize = 11,
                    Foreground = (Brush)FindResource("AccentBrush"),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            info.Children.Add(titleStack);
            info.Children.Add(new TextBlock
            {
                Text = $"{track.Artist}  ·  {UiText.TimeText(track.AddedAt)}",
                Style = (Style)FindResource("MutedText"),
                Margin = new Thickness(0, 3, 0, 0)
            });

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var play = new Button
            {
                Content = "▶",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Слушать",
                Padding = new Thickness(9, 6, 9, 6)
            };
            play.Click += (_, _) =>
            {
                Select(track);
                PlayRequested?.Invoke(this, track);
            };

            var attach = new Button
            {
                Content = "★",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Прикрепить к профилю",
                Padding = new Thickness(9, 6, 9, 6)
            };
            attach.Click += async (_, _) => await SetProfileMusicAsync(track);

            var delete = new Button
            {
                Content = "✕",
                Style = (Style)FindResource("IconButton"),
                ToolTip = "Удалить",
                Padding = new Thickness(9, 6, 9, 6)
            };
            delete.Click += async (_, _) => await DeleteAsync(track);

            actions.Children.Add(play);
            actions.Children.Add(attach);
            actions.Children.Add(delete);

            Grid.SetColumn(info, 0);
            Grid.SetColumn(actions, 1);
            grid.Children.Add(info);
            grid.Children.Add(actions);

            card.Child = grid;
            card.MouseLeftButtonUp += (_, _) => Select(track);
            return card;
        }

        private void Select(MusicTrackDto track)
        {
            selected = track;
            var metadata = AudioMetadata.Read(track.FilePath);
            NowPlayingTitle.Text = string.IsNullOrWhiteSpace(metadata.Title) ? track.Title : metadata.Title;
            var artist = string.IsNullOrWhiteSpace(metadata.Artist) ? track.Artist : metadata.Artist;
            NowPlayingArtist.Text = string.IsNullOrWhiteSpace(artist) || artist == "Неизвестный исполнитель"
                ? "Исполнитель не указан"
                : artist;
            BigCoverImage.Source = null;
            BigCoverText.Visibility = Visibility.Visible;
        }

        private async Task SetProfileMusicAsync(MusicTrackDto track)
        {
            var result = await api.SetProfileMusicAsync(track.Id);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await ReloadAsync();
            ProfileMusicChanged?.Invoke(this, EventArgs.Empty);
        }

        private async Task DeleteAsync(MusicTrackDto track)
        {
            var answer = MessageBox.Show(
                Window.GetWindow(this),
                $"Удалить песню «{track.Title}» из сборника?",
                "Echo",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            var result = await api.DeleteMusicAsync(track.Id);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selected?.Id == track.Id)
            {
                selected = null;
                NowPlayingTitle.Text = "Песня не выбрана";
                NowPlayingArtist.Text = "Выберите песню из сборника";
            }

            await ReloadAsync();
            ProfileMusicChanged?.Invoke(this, EventArgs.Empty);
        }

        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Добавить песню в сборник",
                Filter = "Аудио|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.ogg"
            };

            if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            {
                return;
            }

            var metadata = AudioMetadata.Read(dialog.FileName);
            var request = new SaveMusicTrackRequest(
                string.IsNullOrWhiteSpace(metadata.Title) ? Path.GetFileNameWithoutExtension(dialog.FileName) : metadata.Title,
                string.IsNullOrWhiteSpace(metadata.Artist) ? "Исполнитель не указан" : metadata.Artist,
                dialog.FileName);

            var result = await api.AddMusicAsync(request);
            if (!result.Ok)
            {
                MessageBox.Show(Window.GetWindow(this), result.Error!, "Echo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await ReloadAsync();
            var addedTrack = tracks.FirstOrDefault(track => track.Id == result.Data!.Id);
            if (addedTrack is not null)
            {
                Select(addedTrack);
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (selected is null)
            {
                MessageBox.Show(Window.GetWindow(this), "Выберите песню из сборника.", "Echo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            PlayRequested?.Invoke(this, selected);
        }

        private async void ProfileButton_Click(object sender, RoutedEventArgs e)
        {
            if (selected is null)
            {
                MessageBox.Show(Window.GetWindow(this), "Выберите песню из сборника.", "Echo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await SetProfileMusicAsync(selected);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
