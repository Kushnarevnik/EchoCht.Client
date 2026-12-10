using System.Diagnostics;
using System.IO;

namespace EchoChat.Client.Api
{
    public static class AppSettings
    {
        public const string DefaultServerUrl = "http://localhost:5090";
        private const string LegacyServerUrl = "http://localhost:5080";

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EchoChat",
            "server-url.txt");

        public static string LoadServerUrl()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return DefaultServerUrl;
                }

                var url = File.ReadAllText(FilePath).Trim();
                if (string.IsNullOrWhiteSpace(url) || string.Equals(url, LegacyServerUrl, StringComparison.OrdinalIgnoreCase))
                {
                    return DefaultServerUrl;
                }

                return url;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось прочитать адрес сервера: {ex.Message}");
                return DefaultServerUrl;
            }
        }

        public static void SaveServerUrl(string url)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, url.Trim());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Не удалось сохранить адрес сервера: {ex.Message}");
            }
        }
    }
}
