using System.Windows.Media;

namespace EchoChat.Client.Api
{
    public static class UiText
    {
        private static readonly Color[] AvatarColors =
        {
            Color.FromRgb(45, 89, 134),
            Color.FromRgb(94, 63, 130),
            Color.FromRgb(46, 110, 91),
            Color.FromRgb(132, 85, 45),
            Color.FromRgb(116, 51, 77),
            Color.FromRgb(56, 78, 120)
        };

        public static string StatusText(string? status, DateTime? lastSeenAt)
        {
            return status switch
            {
                "online" => "в сети",
                "dnd" => "не беспокоить",
                "ghost" => LastSeenText(lastSeenAt),
                _ => LastSeenText(lastSeenAt)
            };
        }

        public static string LastSeenText(DateTime? lastSeenAt)
        {
            if (lastSeenAt is null)
            {
                return "был(а) давно";
            }

            var value = ToLocal(lastSeenAt.Value);
            var diff = DateTime.Now - value;

            if (diff.TotalMinutes < 1)
            {
                return "был(а) только что";
            }

            if (diff.TotalMinutes < 60)
            {
                return $"был(а) {(int)diff.TotalMinutes} мин. назад";
            }

            if (value.Date == DateTime.Today)
            {
                return $"был(а) в {value:HH:mm}";
            }

            if (value.Date == DateTime.Today.AddDays(-1))
            {
                return $"был(а) вчера в {value:HH:mm}";
            }

            return $"был(а) {value:dd.MM.yyyy}";
        }

        public static DateTime ToLocal(DateTime value)
        {
            return value.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime()
                : value.ToLocalTime();
        }

        public static string TimeText(DateTime? value)
        {
            if (value is null)
            {
                return string.Empty;
            }

            var local = ToLocal(value.Value);
            return local.Date == DateTime.Today ? local.ToString("HH:mm") : local.ToString("dd.MM HH:mm");
        }

        public static string Initials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "?";
            }

            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1)
            {
                return parts[0][..1].ToUpperInvariant();
            }

            return (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }

        public static Brush AvatarBrush(string? name)
        {
            var hash = 0;
            foreach (var symbol in name ?? string.Empty)
            {
                hash = (hash * 31 + symbol) & 0x7FFFFFFF;
            }

            return new SolidColorBrush(AvatarColors[hash % AvatarColors.Length]);
        }
    }
}
