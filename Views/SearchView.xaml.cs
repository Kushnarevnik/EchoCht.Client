using EchoChat.Client.Api;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EchoChat.Client.Views
{
    public partial class SearchView : UserControl
    {
        private readonly ApiClient api;
        public event EventHandler? BackRequested;
        public event EventHandler<int>? ChatSelected;
        public SearchView(ApiClient api) { InitializeComponent(); this.api = api; }
        private void BackButton_Click(object sender, RoutedEventArgs e) => BackRequested?.Invoke(this, EventArgs.Empty);
        private async void FindButton_Click(object sender, RoutedEventArgs e)
        {
            var query = QueryBox.Text.Trim(); ResultsPanel.Children.Clear(); UserResult.Text = string.Empty;
            if (query.Length < 2) { UserResult.Text = "Введите минимум два символа."; return; }
            var user = await api.FindUserAsync(query);
            if (user.Ok && user.Data!.Found)
                UserResult.Text = $"Пользователь: {user.Data.FirstName} {user.Data.LastName} (@{user.Data.Username})";
            else UserResult.Text = user.Ok ? "Пользователь не найден." : user.Error;
            foreach (var type in new[] { "group", "personal" })
            {
                var chats = await api.GetChatsAsync(type);
                if (!chats.Ok) continue;
                foreach (var chat in chats.Data!.Where(c => c.Title.Contains(query, StringComparison.OrdinalIgnoreCase)))
                {
                    var resultButton = new Button
                    {
                        Content = (type == "group" ? "Группа: " : "Чат: ") + chat.Title,
                        Style = (Style)FindResource("GhostButton"),
                        HorizontalContentAlignment = HorizontalAlignment.Left,
                        Padding = new Thickness(12),
                        Margin = new Thickness(0, 3, 0, 3)
                    };
                    resultButton.Click += (_, _) => ChatSelected?.Invoke(this, chat.Id);
                    ResultsPanel.Children.Add(resultButton);
                }
            }
            if (ResultsPanel.Children.Count == 0) ResultsPanel.Children.Add(new TextBlock { Text = "Чаты и группы не найдены.", Foreground = (Brush)FindResource("MutedTextBrush"), Margin = new Thickness(4) });
        }
    }
}
