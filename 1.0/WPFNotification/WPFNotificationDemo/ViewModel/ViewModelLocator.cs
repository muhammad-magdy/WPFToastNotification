using WPFNotification.Services;

namespace WPFNotificationDemo.ViewModel
{
    /// <summary>
    /// Provides the view models used by the bindings.
    /// </summary>
    public class ViewModelLocator
    {
        private static readonly INotificationDialogService notificationService = new NotificationDialogService();

        public MainViewModel Main { get; } = new MainViewModel(notificationService);

        public static void Cleanup()
        {
            notificationService.ClearNotifications();
        }
    }
}
