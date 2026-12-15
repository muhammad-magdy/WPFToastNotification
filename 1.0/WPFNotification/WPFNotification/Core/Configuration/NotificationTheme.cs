using System.Windows.Media;
using Microsoft.Win32;

namespace WPFNotification.Core.Configuration
{
    /// <summary>
    /// The colors of the default notification template.
    /// A new theme has the colors of <see cref="Dark"/>, so only the ones that differ have to be set.
    /// </summary>
    public class NotificationTheme
    {
        /// <summary>
        /// Creates a theme with the colors of <see cref="Dark"/>.
        /// </summary>
        public NotificationTheme()
        {
            Background = Color(0x2C, 0x2C, 0x2C);
            Border = Color(0x45, 0x45, 0x45);
            Title = Brushes.White;
            Message = Color(0xD0, 0xD0, 0xD0);
            CloseButton = Color(0xB4, 0xB4, 0xB4);
            Info = Color(0x7D, 0xB8, 0xFF);
            Success = Color(0x6F, 0xD3, 0x9B);
            Warning = Color(0xFF, 0xC6, 0x5C);
            Error = Color(0xFF, 0x8F, 0x8A);
        }

        /// <summary>
        /// Gets a new copy of the dark theme, which is the default one.
        /// </summary>
        public static NotificationTheme Dark
        {
            get { return new NotificationTheme(); }
        }

        /// <summary>
        /// Gets a new copy of the light theme.
        /// </summary>
        public static NotificationTheme Light
        {
            get
            {
                return new NotificationTheme
                {
                    Background = Color(0xFB, 0xFB, 0xFB),
                    Border = Color(0xDA, 0xDA, 0xDA),
                    Title = Color(0x1B, 0x1B, 0x1B),
                    Message = Color(0x5A, 0x5A, 0x5A),
                    CloseButton = Color(0x66, 0x66, 0x66),
                    Info = Color(0x19, 0x67, 0xC5),
                    Success = Color(0x1B, 0x7F, 0x4B),
                    Warning = Color(0xA1, 0x5C, 0x00),
                    Error = Color(0xC4, 0x31, 0x2B)
                };
            }
        }

        /// <summary>
        /// Gets a theme that is <see cref="Dark"/> or <see cref="Light"/>, like the taskbar and the notifications
        /// of Windows. It is checked for every notification. Changes to the colors of this theme are ignored.
        /// </summary>
        public static NotificationTheme System
        {
            get { return new SystemTheme(); }
        }

        /// <summary>
        /// Gets or sets the background color of the notification.
        /// </summary>
        public Brush Background { get; set; }

        /// <summary>
        /// Gets or sets the color of the border, and of the close button background when the mouse is over it.
        /// </summary>
        public Brush Border { get; set; }

        /// <summary>
        /// Gets or sets the text color of the title.
        /// </summary>
        public Brush Title { get; set; }

        /// <summary>
        /// Gets or sets the text color of the message.
        /// </summary>
        public Brush Message { get; set; }

        /// <summary>
        /// Gets or sets the color of the cross of the close button.
        /// </summary>
        public Brush CloseButton { get; set; }

        /// <summary>
        /// Gets or sets the color of the information icon.
        /// </summary>
        public Brush Info { get; set; }

        /// <summary>
        /// Gets or sets the color of the success icon.
        /// </summary>
        public Brush Success { get; set; }

        /// <summary>
        /// Gets or sets the color of the warning icon.
        /// </summary>
        public Brush Warning { get; set; }

        /// <summary>
        /// Gets or sets the color of the error icon.
        /// </summary>
        public Brush Error { get; set; }

        /// <summary>
        /// Gets the colors for a notification that is shown now. Use it in your own templates, because
        /// <see cref="System"/> can be dark or light.
        /// </summary>
        public virtual NotificationTheme GetCurrent()
        {
            return this;
        }

        private static Brush Color(byte red, byte green, byte blue)
        {
            var brush = new SolidColorBrush(global::System.Windows.Media.Color.FromRgb(red, green, blue));
            brush.Freeze();
            return brush;
        }

        private sealed class SystemTheme : NotificationTheme
        {
            private const string Key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

            public override NotificationTheme GetCurrent()
            {
                // The setting does not exist in old versions of Windows, which have a dark taskbar.
                return Equals(Registry.GetValue(Key, "SystemUsesLightTheme", 0), 1) ? Light : Dark;
            }
        }
    }
}
