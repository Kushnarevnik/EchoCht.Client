namespace EchoChat.Client.Api
{
    public static class PhoneNumberFormatter
    {
        public static string FormatRussian(string? value)
        {
            var digits = new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return string.Empty;
            if (digits.Length == 10) digits = "7" + digits;
            if (digits[0] == '8' && digits.Length == 11) digits = "7" + digits[1..];
            if (digits[0] == '7' && digits.Length == 11)
                return $"+7 {digits[1..4]} {digits[4..7]} {digits[7..9]} {digits[9..11]}";
            return value?.Trim() ?? string.Empty;
        }

        public static string Normalize(string? value)
        {
            var digits = new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length == 10) digits = "7" + digits;
            if (digits.Length == 11 && digits[0] == '8') digits = "7" + digits[1..];
            return digits.Length == 11 && digits[0] == '7' ? "+" + digits : (value ?? string.Empty).Trim();
        }
    }
}
