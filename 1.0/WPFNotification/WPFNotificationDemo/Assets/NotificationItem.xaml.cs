using System.Windows;
using System.Windows.Controls;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;

namespace WPFNotificationDemo.Assets
{
    /// <summary>
    /// A custom notification for a new mail, which uses the colors of the current theme.
    /// </summary>
    public partial class NotificationItem : UserControl
    {
        public NotificationItem()
        {
            Theme = NotifyBox.Theme.GetCurrent();
            InitializeComponent();
        }

        /// <summary>
        /// Gets the colors of this notification.
        /// </summary>
        public NotificationTheme Theme { get; }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Window.GetWindow(this).Close();
        }
    }
}
