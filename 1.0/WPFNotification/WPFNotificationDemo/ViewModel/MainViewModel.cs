using System;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;
using WPFNotification.Model;
using WPFNotification.Services;
using WPFNotificationDemo.Core;
using WPFNotificationDemo.Model;

namespace WPFNotificationDemo.ViewModel
{
    /// <summary>
    /// The view model of the main window.
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private readonly INotificationDialogService _dialogService;

        public MainViewModel(INotificationDialogService dialogService)
        {
            _dialogService = dialogService;
        }

        public NotificationType[] Types { get; } = Enum.GetValues<NotificationType>();

        public NotificationType SelectedType { get; set; }

        public string[] Themes { get; } = { "Dark", "Light", "System", "Custom" };

        private string _selectedTheme = "Dark";

        /// <summary>
        /// Gets or sets the colors of the next notifications.
        /// </summary>
        public string SelectedTheme
        {
            get { return _selectedTheme; }
            set
            {
                if (SetProperty(ref _selectedTheme, value))
                    NotifyBox.Theme = CreateTheme(value);
            }
        }

        private static NotificationTheme CreateTheme(string name)
        {
            switch (name)
            {
                case "Light":
                    return NotificationTheme.Light;
                case "System":
                    return NotificationTheme.System;
                case "Custom":
                    // Starts with the dark colors and changes some of them.
                    return new NotificationTheme
                    {
                        Background = new SolidColorBrush(Color.FromRgb(0x3B, 0x1F, 0x5B)),
                        Border = new SolidColorBrush(Color.FromRgb(0x6A, 0x45, 0x94)),
                        Message = new SolidColorBrush(Color.FromRgb(0xE3, 0xD5, 0xF2))
                    };
                default:
                    return NotificationTheme.Dark;
            }
        }

        /// <summary>
        /// Gets or sets whether several notifications can be on the screen at the same time.
        /// </summary>
        public bool ShowSeveral
        {
            get { return NotifyBox.MaxNotifications > 1; }
            set
            {
                NotifyBox.MaxNotifications = value ? 3 : 1;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Shows a notification with a custom template.
        /// </summary>
        [RelayCommand]
        private void MailNotification()
        {
            var newNotification = new MailNotification()
            {
                Title = "Vacation Request",
                Sender = "Mohamed Magdy",
                Content = "I would like to request a vacation from 20 to 30 December."
            };
            var configuration = new NotificationConfiguration(TimeSpan.Zero, null, null, Constants.MailNotificationTemplateName, null);
            _dialogService.ShowNotificationWindow(newNotification, configuration);
        }

        /// <summary>
        /// Shows a notification with the default template in the given corner.
        /// </summary>
        [RelayCommand]
        private void AddNotification(NotificationFlowDirection notificationFlowDirection)
        {
            var configuration = NotificationConfiguration.DefaultConfiguration;
            configuration.NotificationFlowDirection = notificationFlowDirection;
            var newNotification = new Notification()
            {
                Title = SelectedType.ToString(),
                Message = "This is how a notification of this type looks.",
                Type = SelectedType
            };
            _dialogService.ShowNotificationWindow(newNotification, configuration);
        }

        /// <summary>
        /// Closes the visible notifications and removes the queued ones.
        /// </summary>
        [RelayCommand]
        private void ClearNotifications()
        {
            _dialogService.ClearNotifications();
        }
    }
}
