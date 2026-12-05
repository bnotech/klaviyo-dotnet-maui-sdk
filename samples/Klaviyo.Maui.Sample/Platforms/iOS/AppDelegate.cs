using Foundation;
using Klaviyo.Maui;
using UIKit;
using UserNotifications;

namespace Klaviyo.Maui.Sample;

[Register("AppDelegate")]
public sealed class AppDelegate : MauiUIApplicationDelegate
{
    private readonly Notifications notifications = new();

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override bool FinishedLaunching(UIApplication application, NSDictionary? launchOptions)
    {
        UNUserNotificationCenter.Current.Delegate = notifications;
        var launched = base.FinishedLaunching(application, launchOptions);
        if (launched)
            MauiProgram.RestoreGeofencingAtLaunch();
        return launched;
    }

    [Export("application:didRegisterForRemoteNotificationsWithDeviceToken:")]
    public void RegisteredForRemoteNotifications(UIApplication application, NSData token) =>
        KlaviyoIosPush.ForwardDeviceToken(token);

    [Export("application:didReceiveRemoteNotification:fetchCompletionHandler:")]
    public void ReceiveBackgroundNotification(UIApplication application, NSDictionary userInfo,
        Action<UIBackgroundFetchResult> complete)
    {
        _ = KlaviyoIosPush.GetCustomData(userInfo);
        complete(UIBackgroundFetchResult.NoData);
    }

    private sealed class Notifications : UNUserNotificationCenterDelegate
    {
        public override void WillPresentNotification(UNUserNotificationCenter center, UNNotification notification,
            Action<UNNotificationPresentationOptions> complete)
        {
            _ = KlaviyoIosPush.GetCustomData(notification.Request.Content.UserInfo);
            complete(UNNotificationPresentationOptions.Banner | UNNotificationPresentationOptions.Sound |
                UNNotificationPresentationOptions.Badge);
        }

        public override void DidReceiveNotificationResponse(UNUserNotificationCenter center,
            UNNotificationResponse response, Action complete)
        {
            if (!KlaviyoIosPush.TryHandleResponse(response, complete)) complete();
        }
    }
}

[Register("SceneDelegate")]
public sealed class SceneDelegate : MauiUISceneDelegate;

internal static class Program
{
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}
