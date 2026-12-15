using System;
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
                Content = "I would like to request for vacation from 20/12/2015 to 30/12/2015 ............."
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
                Title = "Test Fail",
                Message = "Test one Fail Please check your Machine Code and Try Again"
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
