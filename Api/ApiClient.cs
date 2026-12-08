using EchoChat.Contracts;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace EchoChat.Client.Api
{
    public sealed class ApiResult<T>
    {
        public T? Data { get; }
        public string? Error { get; }
        public bool Ok => Error is null;

        private ApiResult(T? data, string? error)
        {
            Data = data;
            Error = error;
        }

        public static ApiResult<T> Success(T data) => new(data, null);

        public static ApiResult<T> Fail(string error) => new(default, error);
    }

    public sealed class ApiClient : IDisposable
    {
        private readonly HttpClient http;

        public ApiClient(string baseUrl)
        {
            http = new HttpClient
            {
                BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
                Timeout = TimeSpan.FromSeconds(20)
            };
        }

        public static bool IsValidUrl(string? url)
        {
            return Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        public async Task<ApiResult<AuthResponse>> LoginAsync(string username, string password)
        {
            var result = await SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/login", new LoginRequest(username, password)).ConfigureAwait(false);
            if (result.Ok)
            {
                Session.Start(result.Data!);
            }

            return result;
        }

        public async Task<ApiResult<AuthResponse>> RegisterAsync(string firstName, string lastName, string username, string password)
        {
            var request = new RegisterRequest(firstName, lastName, username, password);
            var result = await SendAsync<AuthResponse>(HttpMethod.Post, "api/auth/register", request).ConfigureAwait(false);
            if (result.Ok)
            {
                Session.Start(result.Data!);
            }

            return result;
        }

        public Task<ApiResult<UserProfile>> GetMeAsync()
        {
            return SendAsync<UserProfile>(HttpMethod.Get, "api/me");
        }

        public async Task<ApiResult<UserProfile>> LoadProfileAsync()
        {
            var result = await GetMeAsync().ConfigureAwait(false);
            if (result.Ok)
            {
                Session.SetProfile(result.Data!);
            }

            return result;
        }

        public async Task<ApiResult<EmptyResponse>> LogoutAsync()
        {
            var result = await SendAsync<EmptyResponse>(HttpMethod.Post, "api/auth/logout").ConfigureAwait(false);
            Session.Clear();
            return result;
        }

        public Task<ApiResult<UserProfile>> UpdateProfileAsync(UpdateProfileRequest request)
        {
            return SendAsync<UserProfile>(HttpMethod.Put, "api/me", request);
        }

        public Task<ApiResult<UserProfile>> UpdateStatusAsync(string status)
        {
            return SendAsync<UserProfile>(HttpMethod.Post, "api/me/status", new UpdateStatusRequest(status));
        }

        public Task<ApiResult<EmptyResponse>> ChangePasswordAsync(string currentPassword, string newPassword)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, "api/me/password", new ChangePasswordRequest(currentPassword, newPassword));
        }

        public Task<ApiResult<UserSettingsDto>> GetSettingsAsync()
        {
            return SendAsync<UserSettingsDto>(HttpMethod.Get, "api/me/settings");
        }

        public Task<ApiResult<UserSettingsDto>> SaveSettingsAsync(SaveSettingsRequest request)
        {
            return SendAsync<UserSettingsDto>(HttpMethod.Put, "api/me/settings", request);
        }

        public Task<ApiResult<UserLookup>> FindUserAsync(string value)
        {
            return SendAsync<UserLookup>(HttpMethod.Get, $"api/users/find?value={Uri.EscapeDataString(value)}");
        }

        public Task<ApiResult<List<ContactDto>>> GetContactsAsync(bool blacklist = false)
        {
            return SendAsync<List<ContactDto>>(HttpMethod.Get, blacklist ? "api/contacts?blacklist=true" : "api/contacts");
        }

        public Task<ApiResult<ContactDto>> CreateContactAsync(SaveContactRequest request)
        {
            return SendAsync<ContactDto>(HttpMethod.Post, "api/contacts", request);
        }

        public Task<ApiResult<ContactDto>> UpdateContactAsync(int id, SaveContactRequest request)
        {
            return SendAsync<ContactDto>(HttpMethod.Put, $"api/contacts/{id}", request);
        }

        public Task<ApiResult<EmptyResponse>> DeleteContactAsync(int id)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Delete, $"api/contacts/{id}");
        }

        public Task<ApiResult<ContactDto>> BlockContactAsync(int id, bool blocked)
        {
            return SendAsync<ContactDto>(HttpMethod.Post, $"api/contacts/{id}/block", new BlockContactRequest(blocked));
        }

        public Task<ApiResult<List<ChatSummary>>> GetChatsAsync(string type)
        {
            return SendAsync<List<ChatSummary>>(HttpMethod.Get, $"api/chats?type={type}");
        }

        public Task<ApiResult<ChatDetails>> GetChatAsync(int id)
        {
            return SendAsync<ChatDetails>(HttpMethod.Get, $"api/chats/{id}");
        }

        public Task<ApiResult<ChatDetails>> CreatePersonalChatAsync(int contactId)
        {
            return SendAsync<ChatDetails>(HttpMethod.Post, "api/chats/personal", new CreatePersonalChatRequest(contactId));
        }

        public Task<ApiResult<ChatDetails>> CreateGroupChatAsync(CreateGroupChatRequest request)
        {
            return SendAsync<ChatDetails>(HttpMethod.Post, "api/chats/group", request);
        }

        public Task<ApiResult<ChatDetails>> UpdateGroupChatAsync(int id, UpdateGroupChatRequest request)
        {
            return SendAsync<ChatDetails>(HttpMethod.Put, $"api/chats/{id}", request);
        }

        public Task<ApiResult<List<MessageDto>>> GetMessagesAsync(int chatId, int? afterId = null)
        {
            var url = afterId is > 0
                ? $"api/chats/{chatId}/messages?afterId={afterId}"
                : $"api/chats/{chatId}/messages";

            return SendAsync<List<MessageDto>>(HttpMethod.Get, url);
        }

        public Task<ApiResult<MessageDto>> SendMessageAsync(int chatId, string text)
        {
            return SendAsync<MessageDto>(HttpMethod.Post, $"api/chats/{chatId}/messages", new SendMessageRequest(text));
        }

        public Task<ApiResult<MessageDto>> EditMessageAsync(int chatId, int messageId, string text)
        {
            return SendAsync<MessageDto>(HttpMethod.Put, $"api/chats/{chatId}/messages/{messageId}", new EditMessageRequest(text));
        }

        public Task<ApiResult<EmptyResponse>> DeleteMessageAsync(int chatId, int messageId)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Delete, $"api/chats/{chatId}/messages/{messageId}");
        }

        public Task<ApiResult<EmptyResponse>> PinMessageAsync(int chatId, int messageId)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, $"api/chats/{chatId}/messages/{messageId}/pin");
        }

        public Task<ApiResult<List<MessageDto>>> GetPinnedAsync(int chatId)
        {
            return SendAsync<List<MessageDto>>(HttpMethod.Get, $"api/chats/{chatId}/pinned");
        }

        public Task<ApiResult<EmptyResponse>> MarkReadAsync(int chatId)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, $"api/chats/{chatId}/read");
        }

        public Task<ApiResult<EmptyResponse>> MuteChatAsync(int chatId, bool muted)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, $"api/chats/{chatId}/mute", new MuteChatRequest(muted));
        }

        public Task<ApiResult<EmptyResponse>> LeaveChatAsync(int chatId)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, $"api/chats/{chatId}/leave");
        }

        public Task<ApiResult<List<MusicTrackDto>>> GetMusicAsync()
        {
            return SendAsync<List<MusicTrackDto>>(HttpMethod.Get, "api/music");
        }

        public Task<ApiResult<MusicTrackDto>> AddMusicAsync(SaveMusicTrackRequest request)
        {
            return SendAsync<MusicTrackDto>(HttpMethod.Post, "api/music", request);
        }

        public Task<ApiResult<EmptyResponse>> DeleteMusicAsync(int id)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Delete, $"api/music/{id}");
        }

        public Task<ApiResult<MusicTrackDto>> SetProfileMusicAsync(int id)
        {
            return SendAsync<MusicTrackDto>(HttpMethod.Post, $"api/music/{id}/profile");
        }

        public Task<ApiResult<AdminOverviewDto>> GetAdminOverviewAsync()
        {
            return SendAsync<AdminOverviewDto>(HttpMethod.Get, "api/admin/overview");
        }

        public Task<ApiResult<List<AdminUserDto>>> GetAdminUsersAsync()
        {
            return SendAsync<List<AdminUserDto>>(HttpMethod.Get, "api/admin/users");
        }

        public Task<ApiResult<EmptyResponse>> SetUserBannedAsync(int userId, bool banned)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Post, $"api/admin/users/{userId}/ban", new BanUserRequest(banned));
        }

        public Task<ApiResult<List<AdminChatDto>>> GetAdminChatsAsync()
        {
            return SendAsync<List<AdminChatDto>>(HttpMethod.Get, "api/admin/chats");
        }

        public Task<ApiResult<EmptyResponse>> DeleteAdminChatAsync(int chatId)
        {
            return SendAsync<EmptyResponse>(HttpMethod.Delete, $"api/admin/chats/{chatId}");
        }

        private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null)
        {
            try
            {
                using var request = new HttpRequestMessage(method, url);
                if (body is not null)
                {
                    request.Content = JsonContent.Create(body, body.GetType());
                }

                if (Session.Token is { } token)
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                using var response = await http.SendAsync(request).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<T>().ConfigureAwait(false);
                    return data is null
                        ? ApiResult<T>.Fail("Пустой ответ сервера.")
                        : ApiResult<T>.Success(data);
                }

                string? message = null;
                try
                {
                    message = (await response.Content.ReadFromJsonAsync<ErrorResponse>().ConfigureAwait(false))?.Error;
                }
                catch (JsonException)
                {
                    message = null;
                }

                return ApiResult<T>.Fail(message ?? $"Ошибка сервера ({(int)response.StatusCode}).");
            }
            catch (TaskCanceledException)
            {
                return ApiResult<T>.Fail("Сервер не отвечает (таймаут).");
            }
            catch (HttpRequestException)
            {
                return ApiResult<T>.Fail("Не удалось связаться с сервером. Проверьте адрес и что сервер запущен.");
            }
        }

        public void Dispose()
        {
            http.Dispose();
        }
    }
}
