using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPFNotification.Core.Configuration
{
    /// <summary>
    /// Enum that represent the notification window Directions
    /// </summary>
    public enum NotificationFlowDirection
    {
        /// <summary>
        /// The bottom right corner of the screen, where new notifications are added above the others. This is the default.
        /// </summary>
        RightBottom,
        /// <summary>
        /// The bottom left corner of the screen, where new notifications are added above the others.
        /// </summary>
        LeftBottom,
        /// <summary>
        /// The top left corner of the screen, where new notifications are added below the others.
        /// </summary>
        LeftUp,
        /// <summary>
        /// The top right corner of the screen, where new notifications are added below the others.
        /// </summary>
        RightUp,
    }
}
