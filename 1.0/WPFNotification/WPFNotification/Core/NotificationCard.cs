using System;
using System.Windows;

namespace WPFNotification.Core
{
    /// <summary>
    /// Lets your own templates have the same place and size on the screen as the default template.
    /// </summary>
    public static class NotificationCard
    {
        /// <summary>
        /// Identifies the UseCardLayout attached property.
        /// </summary>
        public static readonly DependencyProperty UseCardLayoutProperty = DependencyProperty.RegisterAttached(
            "UseCardLayout", typeof(bool), typeof(NotificationCard), new PropertyMetadata(false));

        /// <summary>
        /// Gets whether a notification is placed and sized like the default template.
        /// </summary>
        /// <param name="element">The root element of the template.</param>
        public static bool GetUseCardLayout(DependencyObject element)
        {
            if (element == null)
                throw new ArgumentNullException("element");
            return (bool)element.GetValue(UseCardLayoutProperty);
        }

        /// <summary>
        /// Sets whether a notification is placed and sized like the default template: the card is 360 wide and as high
        /// as its content, unless the configuration has a width or a height. Set it on the root element of the template,
        /// and leave a transparent margin of 16 around the card for its shadow.
        /// </summary>
        /// <param name="element">The root element of the template.</param>
        /// <param name="value">Whether to use the layout of the default template.</param>
        public static void SetUseCardLayout(DependencyObject element, bool value)
        {
            if (element == null)
                throw new ArgumentNullException("element");
            element.SetValue(UseCardLayoutProperty, value);
        }
    }
}
