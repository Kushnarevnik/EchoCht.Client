using EchoChat.Client.Api;
using EchoChat.Contracts;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EchoChat.Client.Views
{
    public partial class EditProfileView : UserControl
    {
        private readonly ApiClient api;
        private string? avatarBase64;
        private string? bannerSourceBase64;
        private string? bannerBase64;
        private double bannerZoom = 1;
        private double bannerOffsetX;
        private double bannerOffsetY;
        private bool bannerDragging;
        private bool bannerMoved;
        private Point bannerDragStart;
        private double bannerStartLeft;
        private double bannerStartTop;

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
            bannerSourceBase64 = profile?.BannerBase64;

            ApplyImages();
            Loaded += EditProfileView_Loaded;
        }

        private void EditProfileView_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateBannerLayout(true);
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

            var banner = Images.FromBase64(bannerSourceBase64);
            BannerImage.Source = banner;
            BannerHint.Visibility = banner is null ? Visibility.Visible : Visibility.Collapsed;
            BannerZoomSlider.IsEnabled = banner is not null;

            if (banner is null)
            {
                BannerBorder.Background = (Brush)FindResource("InputBackgroundBrush");
                return;
            }

            BannerBorder.Background = Brushes.Transparent;
            UpdateBannerLayout(true);
        }

        private void UpdateBannerLayout(bool center = false)
        {
            if (BannerImage.Source is not BitmapImage image || image.PixelWidth == 0 || image.PixelHeight == 0)
            {
                return;
            }

            var viewWidth = BannerViewport.ActualWidth > 0 ? BannerViewport.ActualWidth : 520;
            var viewHeight = BannerViewport.ActualHeight > 0 ? BannerViewport.ActualHeight : 150;
            var baseScale = Math.Max(viewWidth / image.PixelWidth, viewHeight / image.PixelHeight);
            var scale = baseScale * bannerZoom;
            var width = image.PixelWidth * scale;
            var height = image.PixelHeight * scale;

            BannerImage.Width = width;
            BannerImage.Height = height;

            if (center)
            {
                bannerOffsetX = (viewWidth - width) / 2;
                bannerOffsetY = (viewHeight - height) / 2;
            }

            bannerOffsetX = Math.Clamp(bannerOffsetX, Math.Min(0, viewWidth - width), 0);
            bannerOffsetY = Math.Clamp(bannerOffsetY, Math.Min(0, viewHeight - height), 0);

            Canvas.SetLeft(BannerImage, bannerOffsetX);
            Canvas.SetTop(BannerImage, bannerOffsetY);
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

        private void BannerBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            bannerMoved = false;
            if (BannerImage.Source is null)
            {
                return;
            }

            bannerDragging = true;
            bannerDragStart = e.GetPosition(BannerViewport);
            bannerStartLeft = bannerOffsetX;
            bannerStartTop = bannerOffsetY;
            BannerViewport.CaptureMouse();
        }

        private void BannerBorder_MouseMove(object sender, MouseEventArgs e)
        {
            if (!bannerDragging)
            {
                return;
            }

            var point = e.GetPosition(BannerViewport);
            var dx = point.X - bannerDragStart.X;
            var dy = point.Y - bannerDragStart.Y;

            if (Math.Abs(dx) + Math.Abs(dy) > 3)
            {
                bannerMoved = true;
            }

            bannerOffsetX = bannerStartLeft + dx;
            bannerOffsetY = bannerStartTop + dy;
            UpdateBannerLayout();
        }

        private void BannerBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (bannerDragging)
            {
                bannerDragging = false;
                BannerViewport.ReleaseMouseCapture();
            }

            if (bannerMoved)
            {
                return;
            }

            ChooseBanner();
        }

        private void ChooseBanner()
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

            bannerSourceBase64 = Images.ToBase64(dialog.FileName);
            bannerZoom = 1;
            BannerZoomSlider.Value = 100;
            BannerZoomLabel.Text = "100%";
            ApplyImages();
        }

        private void BannerZoomSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (BannerZoomLabel is null)
            {
                return;
            }

            bannerZoom = e.NewValue / 100;
            BannerZoomLabel.Text = $"{(int)e.NewValue}%";
            UpdateBannerLayout();
        }

        private void CaptureBanner()
        {
            if (BannerImage.Source is null)
            {
                return;
            }

            var viewWidth = (int)Math.Round(BannerViewport.ActualWidth > 0 ? BannerViewport.ActualWidth : 520);
            var viewHeight = (int)Math.Round(BannerViewport.ActualHeight > 0 ? BannerViewport.ActualHeight : 150);

            if (viewWidth < 2 || viewHeight < 2)
            {
                return;
            }

            BannerHint.Visibility = Visibility.Collapsed;
            BannerViewport.UpdateLayout();

            var bitmap = new RenderTargetBitmap(viewWidth, viewHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(BannerViewport);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using var stream = new MemoryStream();
            encoder.Save(stream);
            bannerBase64 = Convert.ToBase64String(stream.ToArray());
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

            CaptureBanner();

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
