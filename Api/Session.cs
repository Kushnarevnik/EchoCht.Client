using EchoChat.Contracts;

namespace EchoChat.Client.Api
{
    public static class Session
    {
        public static long? UserId { get; private set; }
        public static string Username { get; private set; } = string.Empty;
        public static string FirstName { get; private set; } = string.Empty;
        public static string LastName { get; private set; } = string.Empty;
        public static string? Token { get; private set; }
        public static UserProfile? Profile { get; private set; }
        public static UserSettingsDto? Settings { get; set; }

        public static string FullName => $"{FirstName} {LastName}".Trim();

        public static string? AvatarBase64 => Profile?.AvatarBase64;
        public static bool IsAdmin => Profile?.IsAdmin == true;

        public static void Start(AuthResponse auth)
        {
            UserId = auth.UserId;
            Username = auth.Username;
            FirstName = auth.FirstName;
            LastName = auth.LastName;
            Token = auth.Token;
            Profile = null;
            Settings = null;
        }

        public static void SetProfile(UserProfile profile)
        {
            UserId = profile.Id;
            Username = profile.Username;
            FirstName = profile.FirstName;
            LastName = profile.LastName;
            Profile = profile;
        }

        public static void Clear()
        {
            UserId = null;
            Username = string.Empty;
            FirstName = string.Empty;
            LastName = string.Empty;
            Token = null;
            Profile = null;
            Settings = null;
        }
    }
}
