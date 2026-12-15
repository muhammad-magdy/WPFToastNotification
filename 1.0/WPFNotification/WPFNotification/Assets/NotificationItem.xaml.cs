using System.Windows;
using System.Windows.Controls;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;

namespace WPFNotification.Assets
{
    /// <summary>
    /// Interaction logic for NotificationItem.xaml
    /// </summary>
    public partial class NotificationItem : UserControl
    {
        /// <summary>
        /// The transparent space around the card, which contains its shadow. The XAML uses the same value.
        /// </summary>
        internal const double ShadowMargin = 16;

        /// <summary>
        /// Creates the notification with the current colors of <see cref="NotifyBox.Theme"/>.
        /// </summary>
        public NotificationItem()
        {
            Theme = NotifyBox.Theme.GetCurrent();
            InitializeComponent();
        }

        /// <summary>
        /// Gets the colors of this notification.
        /// </summary>
        public NotificationTheme Theme { get; private set; }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Window.GetWindow(this).Close();
        }
    }
}
