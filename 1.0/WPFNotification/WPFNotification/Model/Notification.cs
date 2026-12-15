namespace WPFNotification.Model
{
    /// <summary>
    /// The content of a notification that uses the default template.
    /// </summary>
    public class Notification
    {
        /// <summary>
        /// Gets or sets the title.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Gets or sets the text below the title. It takes no space when it is empty.
        /// </summary>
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
