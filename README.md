# Toast Notification
Fancy toast notification for WPF applications easy to use and support MVVM pattern. A small notification window with image, title and content displayed at the bottom of the screen. You can use the default implementation or build your own custom notification.

[![NuGet](https://img.shields.io/nuget/dt/WPFNotification.svg)](https://www.nuget.org/packages/WPFNotification)
[![Donate](https://img.shields.io/badge/Donate-PayPal-green.svg)](https://www.paypal.com/paypalme/MuhammadMAhmed)

## Getting started
Requires **.NET 8 or later**, or **.NET Framework 4.8**. Older versions of .NET Framework can use version 1.1.0.

```
dotnet add package WPFNotification
```

```csharp
using WPFNotification.Model;
using WPFNotification.Services;

INotificationDialogService notifications = new NotificationDialogService();
notifications.ShowNotificationWindow(new Notification
{
    Title = "Saved",
    Message = "Your changes have been saved.",
    Type = NotificationType.Success // Info (default), Success, Warning or Error
});
```

To show several notifications at the same time, set the limit once when the application starts:

```csharp
NotifyBox.MaxNotifications = 3; // in WPFNotification.Core
```

Call the library from the UI thread.

### Themes
![Notification types in the dark, light and custom themes](https://raw.githubusercontent.com/muhammad-magdy/WPFToastNotification/master/images/themes.png)

The default template is dark. Choose the light theme or your own colors with `NotifyBox.Theme`:

```csharp
using WPFNotification.Core;
using WPFNotification.Core.Configuration;

NotifyBox.Theme = NotificationTheme.Light;

// Or dark or light, like the taskbar of the user
NotifyBox.Theme = NotificationTheme.System;

// Or start from a theme and change only what you want
var theme = NotificationTheme.Dark;
theme.Background = Brushes.Navy;
NotifyBox.Theme = theme;
```

For a completely different layout, [use your own template](https://github.com/muhammad-magdy/WPFToastNotification/wiki). The [mail notification](https://github.com/muhammad-magdy/WPFToastNotification/blob/master/1.0/WPFNotification/WPFNotificationDemo/Assets/NotificationItem.xaml) of the demo app is an example.
* `NotifyBox.Theme.GetCurrent()` gives your template the colors of the theme.
* `NotificationCard.UseCardLayout="True"` on its root element gives it the same place, width and automatic height as the default template. Leave a margin of 16 around your card for the shadow:

```xml
<DataTemplate x:Key="MyTemplate" xmlns:core="clr-namespace:WPFNotification.Core;assembly=WPFNotification">
    <Grid core:NotificationCard.UseCardLayout="True">
        <Border Margin="16" Background="White" CornerRadius="8">
            <TextBlock Margin="12" Text="{Binding Title}" />
        </Border>
    </Grid>
</DataTemplate>
```

### Upgrading from 1.x
* The `NotificationUI.xaml` entry in `App.xaml` is now optional. You can keep it.
* `System.Windows.Interactivity` is replaced by `Microsoft.Xaml.Behaviors.Wpf`.
* The default template has a new look, is wider and is as high as its text. Set a width and a height in `NotificationConfiguration` to keep them fixed.
* Notifications stay for 5 seconds by default instead of 2.
* `ClearNotifications()` now also closes the notification that is on the screen.
* The assembly is now strong named, so projects that use it have to be rebuilt.

## Demo
Check out the **toast notification demo app**. The app demonstrates How to use the toast notification to display it with the default implementation or with your own custom implementation. The [full source](https://github.com/muhammad-magdy/WPFToastNotification/tree/master/1.0/WPFNotification/WPFNotificationDemo) of the demo app is included in the source code of this project.

## Documentation
See some [screenshots](https://github.com/muhammad-magdy/WPFToastNotification/wiki/Screenshots) to get an idea of how the toast notification will be displayed on the screen. And visit the [wiki](https://github.com/muhammad-magdy/WPFToastNotification/wiki) to learn how to use it into your application.

![A mail notification with a custom template in the dark and light themes](https://raw.githubusercontent.com/muhammad-magdy/WPFToastNotification/master/images/mail.png)

## Features
* Simple, lightweight and fancy toast notification with title, content and an icon or your own image displayed at the bottom of the screen
* Support MVVM pattern
* Configurable, you can use the default notification configuration or reconfigure it with the following attributes 
  * Display duration
  * Width
  * Height
  * Notification template 
  * Notification Flow Direction,That set direction in which new notifications will appear. Available options are:
    * RightBottom (default)
    * LeftBottom
    * LeftUp
    * RightUp
* Customizable
  * You can impelement your own notification
* Show one notification per time, or several with `NotifyBox.MaxNotifications`. Other notifications will be placed in a queue and will be shown when the place is available
* Prevent the notification from fading out when hovering on it
* Allow to clear all notification from the notification list and the buffer list

## Acknowledgements
* Adapted the NotifyBox from [Elysium](https://elysiumextra.codeplex.com)

## Donation
If this project help you reduce time to develop, you can Buy me a cup of coffee that we can chat over sometime &#128521;

[![paypal](https://www.paypalobjects.com/en_US/i/btn/btn_donateCC_LG.gif)](https://www.paypal.com/paypalme/MuhammadMAhmed)


