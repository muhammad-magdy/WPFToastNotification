using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Xaml.Behaviors;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;
using WPFNotification.Model;
using Xunit;
using static WPFNotification.Tests.WpfFixture;

namespace WPFNotification.Tests
{
    public class NotifyBoxTests : IClassFixture<WpfFixture>
    {
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(200);

        private readonly WpfFixture _wpf;

        public NotifyBoxTests(WpfFixture wpf)
        {
            _wpf = wpf;
        }

        private static void ShowMainWindow()
        {
            var main = new Window { Title = "main", Width = 100, Height = 100, ShowActivated = false, ShowInTaskbar = false };
            Application.Current.MainWindow = main;
            main.Show();
        }

        private static Window[] Toasts()
        {
            return VisibleWindows().Where(w => w.Title != "main").ToArray();
        }

        private static Notification Toast(string title)
        {
            return new Notification { Title = title, Message = "message" };
        }

        private static NotificationConfiguration Config(TimeSpan duration,
            NotificationFlowDirection direction = NotificationFlowDirection.RightBottom, int height = 150)
        {
            return new NotificationConfiguration(duration, 300, height, null, direction);
        }

        private static string TitleOf(Window toast)
        {
            return ((Notification)toast.Content).Title;
        }

        [Fact]
        public Task Show_without_a_main_window_does_not_throw() => _wpf.Run(() =>
        {
            NotifyBox.Show(Toast("a"), Config(Long));

            Assert.Single(Toasts());
            return Task.CompletedTask;
        });

        [Fact]
        public Task Show_before_the_main_window_is_shown_does_not_throw() => _wpf.Run(() =>
        {
            Application.Current.MainWindow = new Window { Title = "main" };

            NotifyBox.Show(Toast("a"), Config(Long));

            Assert.Single(Toasts());
            return Task.CompletedTask;
        });

        [Fact]
        public Task Clear_closes_the_visible_toast() => _wpf.Run(() =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("a"), Config(Long));

            NotifyBox.ClearNotifications();

            Assert.Empty(Toasts());
            return Task.CompletedTask;
        });

        [Fact]
        public Task Clear_leaves_no_window_behind_for_queued_toasts() => _wpf.Run(() =>
        {
            ShowMainWindow();
            for (var i = 0; i < 5; i++)
                NotifyBox.Show(Toast("t" + i), Config(Long));

            NotifyBox.ClearNotifications();

            Assert.Equal("main", Assert.Single(OpenWindows()).Title);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Clear_closes_queued_windows_supplied_by_the_caller() => _wpf.Run(() =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("a"), Config(Long));
            NotifyBox.Show(new Window { Width = 100, Height = 100 }, Long, NotificationFlowDirection.RightBottom);

            NotifyBox.ClearNotifications();

            Assert.Equal("main", Assert.Single(OpenWindows()).Title);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Toast_shown_after_clear_is_the_only_one_visible() => _wpf.Run(async () =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("old"), Config(Long));
            NotifyBox.ClearNotifications();

            NotifyBox.Show(Toast("new"), Config(Long));
            await Task.Delay(100);

            Assert.Equal("new", TitleOf(Assert.Single(Toasts())));
        });

        [Fact]
        public Task Toasts_are_shown_one_at_a_time_in_order_by_default() => _wpf.Run(async () =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("first"), Config(Short));
            NotifyBox.Show(Toast("second"), Config(Short));

            Assert.Equal("first", TitleOf(Assert.Single(Toasts())));
            await WaitUntil(() => Toasts().Any(t => TitleOf(t) == "second"), "the second toast is shown");
            Assert.Single(Toasts());
            await WaitUntil(() => Toasts().Length == 0, "both toasts are gone");
        });

        [Fact]
        public Task Closing_a_toast_shows_the_next_one() => _wpf.Run(async () =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("first"), Config(Long));
            NotifyBox.Show(Toast("second"), Config(Long));

            Toasts().Single().Close();

            await WaitUntil(() => Toasts().Any(t => TitleOf(t) == "second"), "the second toast is shown");
        });

        [Fact]
        public Task Default_template_works_without_editing_app_xaml() => _wpf.Run(() =>
        {
            ShowMainWindow();
            NotifyBox.Show(Toast("a"), Config(Long));

            Assert.NotNull(Toasts().Single().ContentTemplate);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Template_from_the_application_wins_over_the_built_in_one() => _wpf.Run(() =>
        {
            ShowMainWindow();
            var custom = new DataTemplate();
            Application.Current.Resources["notificationTemplate"] = custom;

            NotifyBox.Show(Toast("a"), Config(Long));

            Assert.Same(custom, Toasts().Single().ContentTemplate);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Several_toasts_are_stacked_without_overlapping() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 3;
            for (var i = 0; i < 4; i++)
                NotifyBox.Show(Toast("t" + i), Config(Long, height: 100));

            var tops = Toasts().OrderBy(TitleOf).Select(t => t.Top).ToArray();
            Assert.Equal(3, tops.Length);
            Assert.Equal(SystemParameters.WorkArea.Bottom - 100, tops[0], 1);
            Assert.Equal(tops[0] - 100, tops[1], 1);
            Assert.Equal(tops[1] - 100, tops[2], 1);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Toasts_at_the_top_are_stacked_downwards() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 2;
            NotifyBox.Show(Toast("a"), Config(Long, NotificationFlowDirection.LeftUp, 100));
            NotifyBox.Show(Toast("b"), Config(Long, NotificationFlowDirection.LeftUp, 100));

            var tops = Toasts().OrderBy(TitleOf).Select(t => t.Top).ToArray();
            Assert.Equal(SystemParameters.WorkArea.Top, tops[0], 1);
            Assert.Equal(tops[0] + 100, tops[1], 1);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Remaining_toasts_move_into_the_free_place() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 2;
            NotifyBox.Show(Toast("a"), Config(Long));
            NotifyBox.Show(Toast("b"), Config(Long));
            var first = Toasts().Single(t => TitleOf(t) == "a");
            var corner = first.Top;

            first.Close();

            Assert.Equal(corner, Toasts().Single().Top, 1);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Toasts_that_do_not_fit_on_the_screen_wait() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 10;
            var height = (int)(SystemParameters.WorkArea.Height * 0.4);
            for (var i = 0; i < 3; i++)
                NotifyBox.Show(Toast("t" + i), Config(Long, height: height));

            Assert.Equal(2, Toasts().Length);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Raising_the_limit_shows_queued_toasts() => _wpf.Run(() =>
        {
            NotifyBox.Show(Toast("a"), Config(Long));
            NotifyBox.Show(Toast("b"), Config(Long));

            NotifyBox.MaxNotifications = 2;

            Assert.Equal(2, Toasts().Length);
            return Task.CompletedTask;
        });

        [Fact]
        public Task Limit_below_one_is_rejected() => _wpf.Run(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NotifyBox.MaxNotifications = 0);
            return Task.CompletedTask;
        });

        private static Window SmallWindow(string title)
        {
            return new Window { Title = title, Width = 100, Height = 100, ShowActivated = false, ShowInTaskbar = false };
        }

        private sealed class BrokenControl : Control
        {
            public BrokenControl()
            {
                throw new InvalidOperationException("This control cannot be created.");
            }
        }

        private static NotificationConfiguration BrokenConfig()
        {
            Application.Current.Resources["broken"] =
                new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(BrokenControl)) };
            return new NotificationConfiguration(Long, 300, 150, "broken", null);
        }

        [Fact]
        public Task Toast_that_cannot_be_shown_does_not_block_the_next_one() => _wpf.Run(() =>
        {
            Assert.ThrowsAny<Exception>(() => NotifyBox.Show(Toast("bad"), BrokenConfig()));
            Assert.Empty(OpenWindows());

            NotifyBox.Show(Toast("good"), Config(Long));

            Assert.Equal("good", TitleOf(Assert.Single(Toasts())));
            return Task.CompletedTask;
        });

        [Fact]
        public Task Queued_toast_that_cannot_be_shown_does_not_block_the_next_one() => _wpf.Run(async () =>
        {
            var errors = 0;
            DispatcherUnhandledExceptionEventHandler onError = (s, e) => { errors++; e.Handled = true; };
            Application.Current.DispatcherUnhandledException += onError;
            try
            {
                NotifyBox.Show(Toast("first"), Config(Long));
                NotifyBox.Show(Toast("bad"), BrokenConfig());
                NotifyBox.Show(Toast("last"), Config(Long));

                Toasts().Single().Close();

                await WaitUntil(() => Toasts().Length == 1, "the last toast is shown");
                Assert.Equal("last", TitleOf(Toasts().Single()));
                Assert.Equal(1, errors);
            }
            finally
            {
                Application.Current.DispatcherUnhandledException -= onError;
            }
        });

        [Fact]
        public Task Invalid_arguments_are_rejected_even_when_the_toast_would_be_queued() => _wpf.Run(() =>
        {
            NotifyBox.Show(Toast("a"), Config(Long));

            Assert.Throws<ArgumentOutOfRangeException>(() => NotifyBox.Show(Toast("b"), Config(Long, height: -1)));
            Assert.Throws<ArgumentNullException>(() => NotifyBox.Show(Toast("b"), null));
            Assert.Throws<ArgumentNullException>(() => NotifyBox.Show(null, Long, NotificationFlowDirection.LeftUp));
            return Task.CompletedTask;
        });

        [Fact]
        public Task Show_from_another_thread_fails_in_the_call_itself() => _wpf.Run(async () =>
        {
            NotifyBox.Show(Toast("a"), Config(Long));

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => Task.Run(() => NotifyBox.Show(Toast("b"), Config(Long))));

            NotifyBox.MaxNotifications = 2;
            Assert.Single(Toasts());
        });

        [Fact]
        public Task Window_that_cancels_its_closing_does_not_block_the_next_one() => _wpf.Run(async () =>
        {
            var cancel = true;
            var reusable = SmallWindow("reusable");
            reusable.Closing += (s, e) =>
            {
                e.Cancel = cancel;
                if (cancel)
                    reusable.Dispatcher.BeginInvoke(new Action(reusable.Hide));
            };
            try
            {
                NotifyBox.Show(reusable, Short, NotificationFlowDirection.RightBottom);
                NotifyBox.Show(Toast("next"), Config(Long));

                await WaitUntil(() => Toasts().Any(t => t != reusable), "the next toast is shown");
            }
            finally
            {
                cancel = false;
            }
        });

        [Theory]
        [InlineData(NotificationFlowDirection.LeftUp)]
        [InlineData(NotificationFlowDirection.RightBottom)]
        public Task Windows_sized_to_their_content_are_stacked(NotificationFlowDirection direction) => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 3;
            for (var i = 0; i < 3; i++)
            {
                NotifyBox.Show(new Window
                {
                    SizeToContent = SizeToContent.WidthAndHeight,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Content = new Border { Width = 200, Height = 80 }
                }, Long, direction);
            }
            await Task.Delay(100);

            var toasts = Toasts().OrderBy(t => t.Top).ToArray();
            Assert.Equal(3, toasts.Length);
            for (var i = 0; i < 3; i++)
                Assert.Equal(80, toasts[i].ActualHeight, 0);
            Assert.Equal(80, toasts[1].Top - toasts[0].Top, 0);
            Assert.Equal(80, toasts[2].Top - toasts[1].Top, 0);
            if (direction == NotificationFlowDirection.RightBottom)
                Assert.Equal(SystemParameters.WorkArea.Bottom - 80, toasts[2].Top, 0);
        });

        [Fact]
        public Task Clear_can_be_called_while_a_toast_is_closing() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 2;
            var window = SmallWindow("window");
            window.Closing += (s, e) => NotifyBox.ClearNotifications();
            NotifyBox.Show(window, Long, NotificationFlowDirection.RightBottom);
            NotifyBox.Show(Toast("visible"), Config(Long));
            NotifyBox.Show(SmallWindow("queued"), Long, NotificationFlowDirection.RightBottom);

            window.Close();

            Assert.Empty(OpenWindows());
            return Task.CompletedTask;
        });

        [Fact]
        public Task Window_closed_while_it_is_queued_is_skipped() => _wpf.Run(async () =>
        {
            NotifyBox.Show(Toast("first"), Config(Long));
            var queued = SmallWindow("queued");
            NotifyBox.Show(queued, Long, NotificationFlowDirection.RightBottom);
            NotifyBox.Show(Toast("last"), Config(Long));

            queued.Close();
            Toasts().Single().Close();

            await WaitUntil(() => Toasts().Length == 1, "the last toast is shown");
            Assert.Equal("last", TitleOf(Toasts().Single()));
        });

        [Fact]
        public Task Full_corner_does_not_hold_back_the_other_corners() => _wpf.Run(() =>
        {
            NotifyBox.MaxNotifications = 10;
            var height = (int)(SystemParameters.WorkArea.Height * 0.6);
            NotifyBox.Show(Toast("a"), Config(Long, height: height));
            NotifyBox.Show(Toast("b"), Config(Long, height: height));
            NotifyBox.Show(Toast("small"), Config(Long, height: 50)); // must not overtake "b"
            NotifyBox.Show(Toast("other"), Config(Long, NotificationFlowDirection.LeftUp, 100));

            Assert.Equal(new[] { "a", "other" }, Toasts().Select(TitleOf).OrderBy(t => t).ToArray());
            return Task.CompletedTask;
        });

        [Fact]
        public Task Windows_sized_to_their_content_wait_when_they_do_not_fit() => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 3;
            for (var i = 0; i < 2; i++)
            {
                NotifyBox.Show(new Window
                {
                    SizeToContent = SizeToContent.WidthAndHeight,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                    Content = new Border { Width = 200, Height = SystemParameters.WorkArea.Height * 0.6 }
                }, Long, NotificationFlowDirection.RightBottom);
            }
            await Task.Delay(100);

            Assert.True(Assert.Single(Toasts()).Top >= SystemParameters.WorkArea.Top);
        });

        [Fact]
        public Task Window_used_again_does_not_collect_behaviors() => _wpf.Run(async () =>
        {
            var cancel = true;
            var reusable = SmallWindow("reusable");
            reusable.Closing += (s, e) =>
            {
                e.Cancel = cancel;
                if (cancel)
                    reusable.Dispatcher.BeginInvoke(new Action(reusable.Hide));
            };
            try
            {
                for (var i = 0; i < 3; i++)
                {
                    NotifyBox.Show(reusable, Short, NotificationFlowDirection.RightBottom);
                    Assert.True(reusable.IsVisible);
                    Assert.Equal(2, Interaction.GetBehaviors(reusable).Count);

                    await WaitUntil(() => !reusable.IsVisible, "the window is hidden");
                    await Task.Delay(400); // lets the slide animation finish after the behaviors are removed
                    Assert.Empty(Interaction.GetBehaviors(reusable));
                }
            }
            finally
            {
                cancel = false;
            }
        });
    }
}
