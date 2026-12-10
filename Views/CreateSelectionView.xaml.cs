using System.Windows;
using System.Windows.Controls;

namespace EchoChat.Client.Views
{
    public enum CreateTarget
    {
        Contact,
        Group,
        PersonalChat
    }

    public partial class CreateSelectionView : UserControl
    {
        public event EventHandler? BackRequested;
        public event EventHandler<CreateTarget>? TargetSelected;

        public CreateSelectionView()
        {
            InitializeComponent();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ContactButton_Click(object sender, RoutedEventArgs e)
        {
            TargetSelected?.Invoke(this, CreateTarget.Contact);
        }

        private void GroupButton_Click(object sender, RoutedEventArgs e)
        {
            TargetSelected?.Invoke(this, CreateTarget.Group);
        }

        private void PersonalChatButton_Click(object sender, RoutedEventArgs e)
        {
            TargetSelected?.Invoke(this, CreateTarget.PersonalChat);
        }
    }
}
