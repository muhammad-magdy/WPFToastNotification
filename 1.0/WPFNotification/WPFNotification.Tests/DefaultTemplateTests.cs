using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Xaml.Behaviors;
using WPFNotification.Core;
using WPFNotification.Core.Configuration;
using WPFNotification.Core.Interactivity;
using WPFNotification.Model;
using Xunit;
using static WPFNotification.Tests.WpfFixture;

namespace WPFNotification.Tests
{
    [Collection("WPF")]
    public class DefaultTemplateTests
    {
        private const string ImageUrl = "pack://application:,,,/WPFNotification;component/Resources/Images/toast_Icon64x64.png";

        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

        private readonly WpfFixture _wpf;

        public DefaultTemplateTests(WpfFixture wpf)
        {
            _wpf = wpf;
        }

        /// <summary>
        /// Shows a notification and returns its window once it is laid out.
        /// </summary>
        private static async Task<Window> Show(object content, int? height = null, string template = null,
            NotificationFlowDirection direction = NotificationFlowDirection.RightBottom)
        {
            var before = VisibleWindows();
            NotifyBox.Show(content, new NotificationConfiguration(Long, null, height, template, direction));
            await Task.Delay(50);
            return VisibleWindows().Except(before).Single();
        }

        private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                yield return child;
                foreach (var descendant in Descendants(child))
                    yield return descendant;
            }
        }

        private static T Find<T>(Window toast, string name) where T : FrameworkElement
        {
            return Descendants(toast).OfType<T>().Single(e => e.Name == name);
        }

        private static Rect BoundsOf(FrameworkElement element, Window toast)
        {
            return element.TransformToAncestor(toast).TransformBounds(new Rect(element.RenderSize));
        }

        /// <summary>
        /// Gets the position of the visible card on the screen, without the transparent space around it.
        /// </summary>
        private static Rect CardOf(Window toast)
        {
            var card = BoundsOf(Descendants(toast).OfType<Border>().Single(b => b.Name == "Card"), toast);
            card.Offset(toast.Left, toast.Top);
            return card;
        }

        [Theory]
        [InlineData(NotificationFlowDirection.LeftUp)]
        [InlineData(NotificationFlowDirection.LeftBottom)]
        [InlineData(NotificationFlowDirection.RightUp)]
        [InlineData(NotificationFlowDirection.RightBottom)]
        public Task Cards_are_clear_of_title_and_status_bars_and_evenly_spaced(NotificationFlowDirection direction) => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 3;
            var cards = new List<Rect>();
            for (var i = 0; i < 3; i++)
                cards.Add(CardOf(await Show(new Notification { Title = "t", Message = "m" }, direction: direction)));

            var area = SystemParameters.WorkArea;
            var isLeft = direction == NotificationFlowDirection.LeftUp || direction == NotificationFlowDirection.LeftBottom;
            var isTop = direction == NotificationFlowDirection.LeftUp || direction == NotificationFlowDirection.RightUp;
            Assert.Equal(12, isLeft ? cards[0].Left - area.Left : area.Right - cards[0].Right, 0);
            Assert.Equal(40, isTop ? cards[0].Top - area.Top : area.Bottom - cards[0].Bottom, 0);
            for (var i = 1; i < 3; i++)
                Assert.Equal(12, isTop ? cards[i].Top - cards[i - 1].Bottom : cards[i - 1].Top - cards[i].Bottom, 0);
        });

        [Fact]
        public Task Card_is_as_wide_as_a_windows_notification() => _wpf.Run(async () =>
        {
            Assert.Equal(360, CardOf(await Show(new Notification { Title = "t" })).Width, 0);
        });

        [Fact]
        public Task Width_set_by_the_application_is_kept() => _wpf.Run(async () =>
        {
            NotifyBox.Show(new Notification { Title = "t" }, new NotificationConfiguration(Long, 300, null, null, null));
            await Task.Delay(50);

            Assert.Equal(300, VisibleWindows().Single().ActualWidth, 0);
        });

        [Fact]
        public Task Custom_templates_keep_their_size_and_position() => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 2;
            Application.Current.Resources["custom"] = new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(Border)) };

            var first = await Show(new Notification(), template: "custom");
            var second = await Show(new Notification(), template: "custom");

            Assert.Equal(300, first.ActualWidth, 0);
            Assert.Equal(SystemParameters.WorkArea.Right - 305, first.Left, 0);
            Assert.Equal(SystemParameters.WorkArea.Bottom - 150, first.Top, 0);
            Assert.Equal(first.Top - 150, second.Top, 0);
        });

        /// <summary>
        /// Adds a template with a card that is 100 high, with the margin for the shadow around it.
        /// </summary>
        private static void AddCardTemplate()
        {
            Application.Current.Resources["custom"] = System.Windows.Markup.XamlReader.Parse(
                @"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                                xmlns:core='clr-namespace:WPFNotification.Core;assembly=WPFNotification'>
                      <Grid core:NotificationCard.UseCardLayout='True'>
                          <Border Name='Card' Height='100' Margin='16' />
                      </Grid>
                  </DataTemplate>");
        }

        [Fact]
        public Task Custom_template_can_use_the_layout_of_the_default_one() => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 3;
            AddCardTemplate();

            var cards = new List<Rect>
            {
                CardOf(await Show(new Notification(), template: "custom")),
                CardOf(await Show(new Notification { Title = "t", Message = "m" })),
                CardOf(await Show(new Notification(), template: "custom"))
            };

            var area = SystemParameters.WorkArea;
            Assert.Equal(40, area.Bottom - cards[0].Bottom, 0);
            Assert.Equal(12, cards[0].Top - cards[1].Bottom, 0);
            Assert.Equal(12, cards[1].Top - cards[2].Bottom, 0);
            Assert.All(cards, card => Assert.Equal(12, area.Right - card.Right, 0));
            Assert.All(cards, card => Assert.Equal(360, card.Width, 0));
            Assert.Equal(100, cards[0].Height, 0);
        });

        [Fact]
        public Task Custom_template_with_card_layout_keeps_the_size_of_the_application() => _wpf.Run(async () =>
        {
            AddCardTemplate();

            NotifyBox.Show(new Notification(), new NotificationConfiguration(Long, 310, 210, "custom", null));
            await Task.Delay(50);

            var toast = VisibleWindows().Single();
            Assert.Equal(310, toast.ActualWidth, 0);
            Assert.Equal(210, toast.ActualHeight, 0);
        });

        [Fact]
        public Task System_theme_follows_windows() => _wpf.Run(async () =>
        {
            var isLight = Equals(1, Microsoft.Win32.Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0));
            NotifyBox.Theme = NotificationTheme.System;

            var toast = await Show(new Notification { Title = "t" });

            var expected = isLight ? NotificationTheme.Light : NotificationTheme.Dark;
            Assert.Equal(expected.Title.ToString(), Find<TextBlock>(toast, "TitleText").Foreground.ToString());
        });

        [Fact]
        public Task Height_follows_the_text() => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 2;
            var small = await Show(new Notification { Title = "Saved", Message = "Done." });
            var large = await Show(new Notification { Title = "Saved", Message = string.Join(" ", Enumerable.Repeat("word", 60)) });

            Assert.True(small.ActualHeight < 110, "A short notification is " + small.ActualHeight + " high.");
            Assert.True(large.ActualHeight > small.ActualHeight + 30);
        });

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public Task Missing_message_takes_no_space(string message) => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 2;
            var full = await Show(new Notification { Title = "Saved", Message = "Done." });
            var titleOnly = await Show(new Notification { Title = "Saved", Message = message });

            Assert.True(titleOnly.ActualHeight < full.ActualHeight - 10);
        });

        [Fact]
        public Task Default_configuration_follows_the_text() => _wpf.Run(async () =>
        {
            NotifyBox.Show(new Notification { Title = "Saved", Message = "Done." });
            await Task.Delay(50);

            Assert.True(VisibleWindows().Single().ActualHeight < 110);
        });

        [Fact]
        public Task Very_long_text_is_trimmed() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "Error", Message = string.Join(" ", Enumerable.Repeat("word", 2000)) });

            Assert.InRange(toast.ActualHeight, 150, 300);
            Assert.True(CardOf(toast).Top >= SystemParameters.WorkArea.Top);
        });

        [Fact]
        public Task Height_set_by_the_application_is_kept() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "Saved", Message = "Done." }, height: 150);

            Assert.Equal(150, toast.ActualHeight, 0);
        });

        [Fact]
        public Task Custom_templates_keep_the_default_height() => _wpf.Run(async () =>
        {
            Application.Current.Resources["custom"] = new DataTemplate { VisualTree = new FrameworkElementFactory(typeof(Border)) };

            var toast = await Show(new Notification(), template: "custom");

            Assert.Equal(150, toast.ActualHeight, 0);
        });

        [Fact]
        public Task Long_title_stays_clear_of_the_close_button() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "A very long title that needs more than one line to be shown", Message = "Text" });

            var title = BoundsOf(Find<TextBlock>(toast, "TitleText"), toast);
            var button = BoundsOf(Find<Button>(toast, "CloseButton"), toast);
            Assert.True(title.Right <= button.Left);
            Assert.True(title.Height > 25, "The title does not wrap.");
        });

        [Fact]
        public Task Close_button_has_a_name_for_screen_readers() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "Saved" });

            Assert.Equal("Close", AutomationProperties.GetName(Find<Button>(toast, "CloseButton")));
        });

        [Fact]
        public Task Every_type_has_its_own_icon_and_color() => _wpf.Run(async () =>
        {
            NotifyBox.MaxNotifications = 4;
            var looks = new HashSet<string>();
            foreach (NotificationType type in Enum.GetValues(typeof(NotificationType)))
            {
                var icon = Find<System.Windows.Shapes.Path>(await Show(new Notification { Title = "t", Type = type }), "TypeIcon");

                Assert.True(icon.IsVisible);
                looks.Add(icon.Stroke.ToString());
                looks.Add(icon.Data.ToString());
            }
            Assert.Equal(8, looks.Count);
        });

        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData(ImageUrl, true)]
        public Task Image_replaces_the_icon(string url, bool isImage) => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "t", ImgURL = url });

            Assert.Equal(!isImage, Find<System.Windows.Shapes.Path>(toast, "TypeIcon").IsVisible);
            Assert.Equal(isImage, Find<Image>(toast, "CustomImage").IsVisible);
        });

        [Fact]
        public void Default_duration_leaves_time_to_read()
        {
            Assert.Equal(5, NotificationConfiguration.DefaultConfiguration.DisplayDuration.TotalSeconds);
        }

        [Theory]
        [InlineData(NotificationFlowDirection.LeftUp, true)]
        [InlineData(NotificationFlowDirection.LeftBottom, true)]
        [InlineData(NotificationFlowDirection.RightUp, false)]
        [InlineData(NotificationFlowDirection.RightBottom, false)]
        public Task Toasts_slide_from_the_nearest_side(NotificationFlowDirection direction, bool fromLeft) => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "t" }, direction: direction);

            var slide = Interaction.GetBehaviors(toast).OfType<SlideBehavior>().Single();
            Assert.Equal(fromLeft, slide.Offset < 0);
        });

        [Fact]
        public Task Toasts_leave_sideways() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "t" });
            await Task.Delay(500);

            Interaction.GetBehaviors(toast).OfType<SlideBehavior>().Single().SlideOut();
            await Task.Delay(500);

            var move = (TranslateTransform)toast.RenderTransform;
            Assert.Equal(40, move.X, 0);
            Assert.Equal(0, move.Y, 0);
        });

        [Fact]
        public Task Dark_is_the_default_theme() => _wpf.Run(async () =>
        {
            var toast = await Show(new Notification { Title = "t" });

            Assert.Equal(NotificationTheme.Dark.Title.ToString(), Find<TextBlock>(toast, "TitleText").Foreground.ToString());
        });

        [Fact]
        public Task Light_theme_is_applied() => _wpf.Run(async () =>
        {
            NotifyBox.Theme = NotificationTheme.Light;

            var toast = await Show(new Notification { Title = "t", Type = NotificationType.Error });

            var light = NotificationTheme.Light;
            Assert.Contains(Descendants(toast).OfType<Border>(), b => b.Background != null && b.Background.ToString() == light.Background.ToString());
            Assert.Equal(light.Title.ToString(), Find<TextBlock>(toast, "TitleText").Foreground.ToString());
            Assert.Equal(light.Message.ToString(), Find<TextBlock>(toast, "MessageText").Foreground.ToString());
            Assert.Equal(light.Error.ToString(), Find<System.Windows.Shapes.Path>(toast, "TypeIcon").Stroke.ToString());
        });

        [Fact]
        public Task Custom_theme_changes_only_what_is_set() => _wpf.Run(async () =>
        {
            NotifyBox.Theme = new NotificationTheme { Success = Brushes.Magenta };

            var toast = await Show(new Notification { Title = "t", Type = NotificationType.Success });

            Assert.Same(Brushes.Magenta, Find<System.Windows.Shapes.Path>(toast, "TypeIcon").Stroke);
            Assert.Equal(NotificationTheme.Dark.Title.ToString(), Find<TextBlock>(toast, "TitleText").Foreground.ToString());
        });

        [Fact]
        public void Changing_a_preset_does_not_change_the_next_one()
        {
            NotificationTheme.Dark.Title = Brushes.Magenta;

            Assert.NotSame(Brushes.Magenta, NotificationTheme.Dark.Title);
        }

        [Fact]
        public void Theme_cannot_be_null()
        {
            Assert.Throws<ArgumentNullException>(() => NotifyBox.Theme = null);
        }
    }
}
