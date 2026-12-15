namespace WPFNotification.Model
{
    /// <summary>
    /// The content of a notification that uses the default template.
    /// </summary>
    public class Notification
    {
        public string Title { get; set; }

        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the image to show instead of the icon of the <see cref="Type"/>.
        /// </summary>
        public string ImgURL { get; set; }

        /// <summary>
        /// Gets or sets the kind of the notification. The default is <see cref="NotificationType.Info"/>.
        /// </summary>
        public NotificationType Type { get; set; }
    }
}
