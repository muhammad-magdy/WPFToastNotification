using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;

namespace WPFNotification.Tests
{
    /// <summary>
    /// Hosts the single WPF Application allowed per process on its own STA thread.
    /// </summary>
    public sealed class WpfFixture : IDisposable
    {
        private readonly Thread _thread;
        private Application _app;

        public WpfFixture()
        {
            var ready = new ManualResetEventSlim();
            _thread = new Thread(() =>
            {
                _app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                _app.Startup += (s, e) => ready.Set();
                _app.Run();
            });
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.IsBackground = true;
            _thread.Start();
            ready.Wait();
        }

        /// <summary>
        /// Runs a test on the WPF thread, then removes every window it left behind.
        /// </summary>
        public Task Run(Func<Task> test)
        {
            return _app.Dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    await test();
                }
                finally
                {
                    NotifyBox.ClearNotifications();
                    NotifyBox.MaxNotifications = 1;
                    NotifyBox.Theme = NotificationTheme.Dark;
                    foreach (var window in OpenWindows())
                        window.Close();
                    _app.MainWindow = null;
                    _app.Resources.Clear();
                }
            }).Task.Unwrap();
        }

        public static Window[] OpenWindows()
        {
            return Application.Current.Windows.Cast<Window>().ToArray();
        }

        public static Window[] VisibleWindows()
        {
            return OpenWindows().Where(w => w.IsVisible).ToArray();
        }

        public static async Task WaitUntil(Func<bool> condition, string because)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (!condition())
            {
                Assert(DateTime.UtcNow < deadline, "Timed out waiting until " + because);
                await Task.Delay(20);
            }
        }

        private static void Assert(bool condition, string message)
        {
            Xunit.Assert.True(condition, message);
        }

        public void Dispose()
        {
            _app.Dispatcher.Invoke(() => _app.Shutdown());
            _thread.Join(TimeSpan.FromSeconds(5));
        }
    }
}
