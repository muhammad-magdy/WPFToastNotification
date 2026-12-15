namespace WPFNotification.Model
{
    /// <summary>
    /// The kind of a notification, which decides its icon and color.
    /// </summary>
    public enum NotificationType
    {
        /// <summary>
        /// General information. This is the default.
        /// </summary>
        Info,
        /// <summary>
        /// Something was completed.
        /// </summary>
        Success,
        /// <summary>
        /// Something needs attention.
        /// </summary>
        Warning,
        /// <summary>
        /// Something went wrong.
        /// </summary>
        Error
    }
}
