namespace EchoChat.Contracts
{
    public sealed record RegisterRequest(string FirstName, string LastName, string Username, string Password);

    public sealed record LoginRequest(string Username, string Password);

    public sealed record AuthResponse(long UserId, string Username, string FirstName, string LastName, string Token);

    public sealed record UserProfile(long Id, string Username, string FirstName, string LastName, string? Phone, string? Bio, string? AvatarBase64, string? BannerBase64, string Status, DateTime LastSeenAt, bool IsAdmin);

    public sealed record UpdateProfileRequest(string FirstName, string LastName, string? Phone, string? Bio, string? AvatarBase64, string? BannerBase64);

    public sealed record UpdateStatusRequest(string Status);

    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    public sealed record UserLookup(bool Found, long? UserId, string? Username, string? FirstName, string? LastName, string? Phone, string? AvatarBase64);

    public sealed record ContactDto(int Id, string FirstName, string LastName, string Username, string? Phone, string? AvatarBase64, bool IsBlocked, long? ContactUserId);

    public sealed record SaveContactRequest(string FirstName, string LastName, string Username, string? Phone, string? AvatarBase64);

    public sealed record BlockContactRequest(bool Blocked);

    public sealed record ChatSummary(int Id, string Type, string Title, string? AvatarBase64, int? OwnerId, bool IsMuted, int UnreadCount, string? LastMessage, DateTime? LastMessageAt, long? PeerUserId, string? PeerStatus, DateTime? PeerLastSeenAt);

    public sealed record ChatDetails(int Id, string Type, string Title, string? Description, string? AvatarBase64, int? OwnerId, bool IsAdmin, bool IsMuted, long? PeerUserId, string? PeerFirstName, string? PeerLastName, string? PeerUsername, string? PeerStatus, DateTime? PeerLastSeenAt, string? PeerAvatarBase64, int? ContactId, bool ContactBlocked);

    public sealed record CreatePersonalChatRequest(int ContactId);

    public sealed record CreateGroupChatRequest(string Title, string? Description, string? AvatarBase64, int[] MemberContactIds);

    public sealed record UpdateGroupChatRequest(string Title, string? Description, string? AvatarBase64);

    public sealed record MessageDto(int Id, int ChatId, long SenderId, string SenderName, string Text, bool IsPinned, bool IsDeleted, DateTime SentAt, DateTime? EditedAt, bool IsMine);

    public sealed record SendMessageRequest(string Text);

    public sealed record EditMessageRequest(string Text);

    public sealed record MuteChatRequest(bool Muted);

    public sealed record MusicTrackDto(int Id, string Title, string Artist, string FilePath, bool IsProfileMusic, DateTime AddedAt);

    public sealed record SaveMusicTrackRequest(string Title, string Artist, string FilePath);

    public sealed record UserSettingsDto(int FontSize, bool SoundEnabled, int Volume, string Theme, bool ShowLastSeen, bool ShowBio, bool ShowMusic);

    public sealed record SaveSettingsRequest(int FontSize, bool SoundEnabled, int Volume, string Theme, bool ShowLastSeen, bool ShowBio, bool ShowMusic);

    public sealed record AdminOverviewDto(int Users, int Admins, int Banned, int Online, int Chats, int Messages);

    public sealed record AdminUserDto(int Id, string Username, string FirstName, string LastName, string? Phone, string Status, bool IsAdmin, bool IsBanned, DateTime CreatedAt, DateTime LastSeenAt, int ChatCount, int MessageCount);

    public sealed record AdminChatDto(int Id, string Type, string Title, int? OwnerId, string? OwnerName, int MemberCount, int MessageCount, DateTime CreatedAt);

    public sealed record BanUserRequest(bool Banned);

    public sealed record EmptyResponse();

    public sealed record ErrorResponse(string Error);
}
