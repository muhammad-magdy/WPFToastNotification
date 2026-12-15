using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Xaml.Behaviors;
using WPFNotification.Assets;
using WPFNotification.Core.Configuration;
using WPFNotification.Core.Interactivity;

namespace WPFNotification.Core
{
    /// <summary>
    /// Shows toast notifications. All members must be used from the UI thread.
    /// </summary>
    public static class NotifyBox
    {
        /// <summary>
        /// The margin between the windows and custom templates of the application and the right side of the screen.
        /// </summary>
        private const double Margin = 5;

        private const double SlideDistance = 40;

        /// <summary>
        /// The space between the cards of the default template, and between a card and the side of the screen.
        /// </summary>
        private const double CardSpacing = 12;

        /// <summary>
        /// The space above or below the first card, which keeps the title bar and the status bar
        /// of a maximized window visible.
        /// </summary>
        private const double CardEdgeSpacing = 40;

        /// <summary>
        /// The width of the card of the default template, like the notifications of Windows.
        /// </summary>
        private const double CardWidth = 360;

        /// <summary>
        /// How far the window of a card, which also contains its shadow, goes over the edge of the screen.
        /// </summary>
        private const double CardOverhang = NotificationItem.ShadowMargin - CardSpacing;

        /// <summary>
        /// Notifications that are on the screen, oldest first.
        /// </summary>
        private static readonly List<Toast> visibleToasts = new List<Toast>();

        /// <summary>
        /// Notifications that are waiting for a free place, oldest first.
        /// </summary>
        private static readonly List<Toast> queuedToasts = new List<Toast>();

        private static int maxNotifications = 1;

        private static NotificationTheme theme = NotificationTheme.Dark;

        /// <summary>
        /// The highest that a notification can become to fit its text.
        /// </summary>
        private const double MaxAutomaticHeight = 300;

        /// <summary>
        /// Gets or sets how many notifications can be on the screen at the same time. The default is 1.
        /// Other notifications wait in a queue until there is a free place.
        /// </summary>
        public static int MaxNotifications
        {
            get { return maxNotifications; }
            set
            {
                if (value < 1)
                    throw new ArgumentOutOfRangeException("value", value, "At least one notification must be allowed.");
                VerifyAccess();

                maxNotifications = value;
                ShowQueuedToasts();
            }
        }

        /// <summary>
        /// Gets or sets the colors of the default template. The default is <see cref="NotificationTheme.Dark"/>.
        /// Notifications that are already on the screen keep their colors.
        /// </summary>
        public static NotificationTheme Theme
        {
            get { return theme; }
            set
            {
                if (value == null)
                    throw new ArgumentNullException("value");

                theme = value;
            }
        }

        /// <summary>
        /// Shows the specified notification.
        /// </summary>
        /// <param name="content">The notification content.</param>
        /// <param name="configuration">The notification configuration object.</param>
        public static void Show(object content, NotificationConfiguration configuration)
        {
            if (configuration == null)
                throw new ArgumentNullException("configuration");
            if (configuration.Width < 0 || configuration.Height < 0)
                throw new ArgumentOutOfRangeException("configuration", "The width and the height cannot be negative.");
            VerifyAccess();

            // The window is only created when there is a place for it: WPF tracks every created window,
            // so one that is never shown would keep the application running.
            Enqueue(new Toast(
                toast => CreateWindow(toast, content, configuration),
                configuration.DisplayDuration,
                configuration.NotificationFlowDirection));
        }

        /// <summary>
        /// Shows the specified notification.
        /// </summary>
        /// <param name="content">The notification content.</param>
        public static void Show(object content)
        {
            Show(content, NotificationConfiguration.DefaultConfiguration);
        }

        /// <summary>
        /// Shows the specified window as a notification.
        /// </summary>
        /// <param name="window">The window.</param>
        /// <param name="displayDuration">The display duration.</param>
        /// <param name="notificationFlowDirection">The corner of the screen in which the window appears.</param>
        public static void Show(Window window, TimeSpan displayDuration, NotificationFlowDirection notificationFlowDirection)
        {
            if (window == null)
                throw new ArgumentNullException("window");
            VerifyAccess();

            Enqueue(new Toast(null, displayDuration, notificationFlowDirection) { Window = window });
        }

        /// <summary>
        /// Closes the visible notifications and removes the queued ones.
        /// </summary>
        public static void ClearNotifications()
        {
            VerifyAccess();

            var toasts = visibleToasts.Concat(queuedToasts).ToList();
            visibleToasts.Clear();
            queuedToasts.Clear();

            foreach (var toast in toasts)
            {
                Detach(toast);
                Close(toast.Window);
            }
        }

        private static void Enqueue(Toast toast)
        {
            if (toast.Window != null)
                toast.Window.Closed += toast.OnClosed;

            queuedToasts.Add(toast);
            ShowQueuedToasts();
        }

        /// <summary>
        /// Fails in the call that uses the wrong thread. A queued notification would otherwise only fail later,
        /// on the UI thread.
        /// </summary>
        private static void VerifyAccess()
        {
            var dispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : visibleToasts.Concat(queuedToasts).Select(t => t.Timer.Dispatcher).FirstOrDefault();

            if (dispatcher != null)
                dispatcher.VerifyAccess();
        }

        private static void ShowQueuedToasts()
        {
            while (visibleToasts.Count < maxNotifications)
            {
                // Only the oldest notification of each corner is considered, so that the order of a corner is kept
                // while a full corner does not hold back the others.
                var toast = queuedToasts.GroupBy(t => t.Direction).Select(g => g.First()).ToList().FirstOrDefault(CanOpen);
                if (toast == null)
                    return;

                // Creating the window can run code of the application, which may have cleared the queue.
                if (!queuedToasts.Remove(toast))
                    continue;

                visibleToasts.Add(toast);
                DiscardOnFailure(toast, () => Open(toast));
            }
        }

        private static bool CanOpen(Toast toast)
        {
            DiscardOnFailure(toast, () => Prepare(toast));
            return HasRoomFor(toast);
        }

        /// <summary>
        /// Makes sure that a notification that cannot be shown does not block the other ones.
        /// </summary>
        private static void DiscardOnFailure(Toast toast, Action action)
        {
            var succeeded = false;
            try
            {
                action();
                succeeded = true;
            }
            finally
            {
                if (!succeeded)
                {
                    Release(toast);
                    if (toast.IsWindowOwned)
                        Close(toast.Window);
                }
            }
        }

        /// <summary>
        /// Creates the window and makes sure that its size is known.
        /// </summary>
        private static void Prepare(Toast toast)
        {
            if (toast.Window == null)
            {
                toast.Window = toast.CreateWindow(toast);
                toast.Window.Closed += toast.OnClosed;
            }

            // A window that chooses its own size only does so once it has a handle.
            if (double.IsNaN(HeightOf(toast.Window)) || double.IsNaN(WidthOf(toast.Window)))
                new WindowInteropHelper(toast.Window).EnsureHandle();
        }

        private static void Open(Toast toast)
        {
            var behaviors = Interaction.GetBehaviors(toast.Window);
            behaviors.Add(toast.Fade);
            toast.Slide.Offset = IsLeft(toast.Direction) ? -SlideDistance : SlideDistance;
            behaviors.Add(toast.Slide);

            toast.Window.SizeChanged += toast.OnSizeChanged;
            toast.Fade.FadeOutCompleted += (sender, e) =>
            {
                // The place is free even when the window cancels its closing, for example to be used again.
                Release(toast);
                Close(toast.Window);
            };
            toast.Timer.Tick += (sender, e) => OnTimerElapsed(toast);

            Arrange(toast.Direction);
            toast.Timer.Start();
            toast.Window.Show();
        }

        private static void OnTimerElapsed(Toast toast)
        {
            // Keep the notification while the user is reading it; the timer checks again later.
            if (toast.Window.IsMouseOver)
                return;

            toast.Timer.Stop();
            toast.Fade.FadeOut();
            toast.Slide.SlideOut();
        }

        /// <summary>
        /// Forgets a notification and gives its place to the next one.
        /// </summary>
        private static void Release(Toast toast)
        {
            Detach(toast);
            queuedToasts.Remove(toast);
            if (visibleToasts.Remove(toast))
                Arrange(toast.Direction);

            // Background priority lets a pending application shutdown run first,
            // because no window can be created after it has started.
            if (queuedToasts.Count > 0)
                toast.Timer.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ShowQueuedToasts));
        }

        /// <summary>
        /// Removes everything that was added to the window, because the application can use it again.
        /// </summary>
        private static void Detach(Toast toast)
        {
            toast.Timer.Stop();
            if (toast.Window == null)
                return;

            toast.Window.Closed -= toast.OnClosed;
            toast.Window.SizeChanged -= toast.OnSizeChanged;

            var behaviors = Interaction.GetBehaviors(toast.Window);
            behaviors.Remove(toast.Fade);
            behaviors.Remove(toast.Slide);
        }

        private static void Close(Window window)
        {
            if (window == null)
                return;

            try
            {
                window.Close();
            }
            catch (InvalidOperationException)
            {
                // The window is already closing.
            }
        }

        private static bool HasRoomFor(Toast toast)
        {
            var stack = visibleToasts.Where(t => t.Direction == toast.Direction).ToList();
            return stack.Count == 0
                || EdgeSpaceOf(stack[0]) + stack.Sum(t => SpaceOf(t)) + SpaceOf(toast) <= SystemParameters.WorkArea.Height;
        }

        /// <summary>
        /// Gets the extra space between the edge of the screen and the first notification of a corner.
        /// </summary>
        private static double EdgeSpaceOf(Toast first)
        {
            return first.IsCard ? CardEdgeSpacing - CardSpacing : 0;
        }

        /// <summary>
        /// Gets the height that a notification takes in its corner. The shadows of cards may overlap.
        /// </summary>
        private static double SpaceOf(Toast toast)
        {
            var height = HeightOf(toast.Window) + toast.Window.Margin.Top;
            return toast.IsCard ? height - CardOverhang - NotificationItem.ShadowMargin : height;
        }

        /// <summary>
        /// Gets the height of a window, or NaN when the window chooses it and has no handle yet.
        /// </summary>
        private static double HeightOf(Window window)
        {
            var isAutomatic = double.IsNaN(window.Height)
                || window.SizeToContent == SizeToContent.Height
                || window.SizeToContent == SizeToContent.WidthAndHeight;
            return isAutomatic ? ActualSize(window).Height : window.Height;
        }

        private static double WidthOf(Window window)
        {
            var isAutomatic = double.IsNaN(window.Width)
                || window.SizeToContent == SizeToContent.Width
                || window.SizeToContent == SizeToContent.WidthAndHeight;
            return isAutomatic ? ActualSize(window).Width : window.Width;
        }

        private static Size ActualSize(Window window)
        {
            if (new WindowInteropHelper(window).Handle == IntPtr.Zero)
                return new Size(double.NaN, double.NaN);
            if (window.IsLoaded)
                return window.RenderSize;

            // WPF does not lay out a window before it is shown, so measure what is inside it.
            window.ApplyTemplate();
            if (VisualTreeHelper.GetChildrenCount(window) == 0)
                return window.RenderSize;

            var root = (UIElement)VisualTreeHelper.GetChild(window, 0);
            var hasWidth = !double.IsNaN(window.Width)
                && window.SizeToContent != SizeToContent.Width
                && window.SizeToContent != SizeToContent.WidthAndHeight;
            root.Measure(new Size(hasWidth ? window.Width : window.MaxWidth, window.MaxHeight));
            return root.DesiredSize;
        }

        /// <summary>
        /// Stacks the notifications of one corner, the oldest being the closest to the corner.
        /// </summary>
        private static void Arrange(NotificationFlowDirection direction)
        {
            // Already in WPF units, and available even when the application has no main window.
            var workArea = SystemParameters.WorkArea;
            var isLeft = IsLeft(direction);
            var isTop = direction == NotificationFlowDirection.LeftUp || direction == NotificationFlowDirection.RightUp;

            var stack = visibleToasts.Where(t => t.Direction == direction).ToList();
            var offset = stack.Count == 0 ? 0 : EdgeSpaceOf(stack[0]);
            foreach (var toast in stack)
            {
                var window = toast.Window;
                var height = HeightOf(window) + window.Margin.Top;
                var overhang = toast.IsCard ? CardOverhang : 0;
                var rightMargin = toast.IsCard ? -CardOverhang : Margin;

                window.Left = isLeft
                    ? workArea.Left - overhang
                    : workArea.Right - WidthOf(window) - window.Margin.Right - rightMargin;
                window.Top = isTop
                    ? workArea.Top + offset - overhang
                    : workArea.Bottom - offset - height + overhang;
                offset += SpaceOf(toast);
            }
        }

        private static bool IsLeft(NotificationFlowDirection direction)
        {
            return direction == NotificationFlowDirection.LeftBottom || direction == NotificationFlowDirection.LeftUp;
        }

        private static Window CreateWindow(Toast toast, object content, NotificationConfiguration configuration)
        {
            // Before the window is created, because a template that fails would leave the window behind.
            var template = FindTemplate(configuration.TemplateName);
            var root = template == null ? null : template.LoadContent();
            toast.IsCard = root != null && NotificationCard.GetUseCardLayout(root);

            var window = new Window
            {
                Title = "",
                Width = configuration.Width.Value,
                Height = configuration.Height.Value,
                Content = content,
                ShowActivated = false,
                AllowsTransparency = true,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                Topmost = true,
                Background = Brushes.Transparent,
                UseLayoutRounding = true,
                ContentTemplate = template
            };

            // Other templates of the application may rely on the default size.
            if (toast.IsCard && configuration.HasDefaultWidth)
                window.Width = CardWidth + 2 * NotificationItem.ShadowMargin;
            if (toast.IsCard && configuration.HasDefaultHeight)
            {
                window.SizeToContent = SizeToContent.Height;
                window.MaxHeight = MaxAutomaticHeight;
            }
            return window;
        }

        private static DataTemplate FindTemplate(string name)
        {
            var template = Application.Current == null ? null : Application.Current.Resources[name] as DataTemplate;
            if (template != null || name != NotificationConfiguration.DefaultTemplateName)
                return template;

            // The application did not merge NotificationUI.xaml in its resources.
            var builtIn = new ResourceDictionary
            {
                Source = new Uri("/WPFNotification;component/Assets/NotificationUI.xaml", UriKind.Relative)
            };
            return (DataTemplate)builtIn[name];
        }

        private sealed class Toast
        {
            public Toast(Func<Toast, Window> createWindow, TimeSpan displayDuration, NotificationFlowDirection direction)
            {
                CreateWindow = createWindow;
                Direction = direction;
                Timer = new DispatcherTimer { Interval = displayDuration };
                Fade = new FadeBehavior();
                Slide = new SlideBehavior();
                OnClosed = (sender, e) => Release(this);
                OnSizeChanged = (sender, e) => Arrange(Direction);
            }

            /// <summary>
            /// Gets the function that creates the window, or null when the caller supplied the window.
            /// </summary>
            public Func<Toast, Window> CreateWindow { get; private set; }

            public bool IsWindowOwned
            {
                get { return CreateWindow != null; }
            }

            /// <summary>
            /// Gets or sets whether the notification has the layout of the default template.
            /// </summary>
            public bool IsCard { get; set; }

            public NotificationFlowDirection Direction { get; private set; }

            public DispatcherTimer Timer { get; private set; }

            public FadeBehavior Fade { get; private set; }

            public SlideBehavior Slide { get; private set; }

            public EventHandler OnClosed { get; private set; }

            public SizeChangedEventHandler OnSizeChanged { get; private set; }

            public Window Window { get; set; }
        }
    }
}
