using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EchoChat.Client.Api
{
    public static class Images
    {
        public static BitmapImage? FromBase64(string? data)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                return null;
            }

            try
            {
                var bytes = Convert.FromBase64String(data);
                using var stream = new MemoryStream(bytes);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string ToBase64(string filePath)
        {
            var bytes = File.ReadAllBytes(filePath);
            return Convert.ToBase64String(bytes);
        }

        public static ImageBrush? BrushFromBase64(string? data, double opacity = 1)
        {
            var image = FromBase64(data);
            if (image is null)
            {
                return null;
            }

            return new ImageBrush(image)
            {
                Stretch = Stretch.UniformToFill,
                Opacity = opacity,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Center
            };
        }
    }
}
