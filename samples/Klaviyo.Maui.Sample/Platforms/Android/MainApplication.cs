using Android.App;
using Android.Content;
using Android.Runtime;
using Android.OS;
using Firebase.Messaging;
using Klaviyo.Maui;

namespace Klaviyo.Maui.Sample;

[Application]
public sealed class MainApplication(nint handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override void OnCreate()
    {
        base.OnCreate();
        MauiProgram.RestoreGeofencingAtLaunch();
    }
}

[Service(Name = "com.bnotech.klaviyo.sample.HostMessagingService", Exported = false)]
[IntentFilter(["com.google.firebase.MESSAGING_EVENT"])]
public sealed class HostMessagingService : FirebaseMessagingService
{
    public override void OnNewToken(string token) => KlaviyoAndroidPush.ForwardToken(this, token);

    public override void OnMessageReceived(RemoteMessage message)
    {
        if (!KlaviyoAndroidPush.IsKlaviyoMessage(message))
        {
            base.OnMessageReceived(message);
            return;
        }

        _ = KlaviyoAndroidPush.GetCustomData(message);
        KlaviyoAndroidPush.TryDisplayNotification(this, message);
    }
}

[Activity(MainLauncher = true, Exported = true, LaunchMode = global::Android.Content.PM.LaunchMode.SingleTop,
    Theme = "@style/Maui.MainTheme")]
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
    DataScheme = "klaviyomauisample", DataHost = "product")]
[IntentFilter([Intent.ActionView], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable],
    DataScheme = "https", DataHost = "tracking.example.com", DataPathPrefix = "/u/", AutoVerify = true)]
public sealed class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (savedInstanceState is null) HandleIncomingIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        HandleIncomingIntent(intent);
    }

    private void HandleIncomingIntent(Intent? intent)
    {
        if (intent is null) return;
        if (KlaviyoAndroidPush.IsNotificationIntent(intent))
        {
            var handledManually = KlaviyoAndroidPush.TryHandleOpen(this, intent);
            // Manual native handling dispatches Intent.Data to the registered callback.
            if ((!handledManually || intent.Data is null) && KlaviyoAndroidPush.GetNotificationLink(intent) is { } route)
                MauiProgram.Route(route);
        }
        else if (intent.Action == Intent.ActionView)
        {
            MauiProgram.TryHandleUrl(intent.DataString);
        }
    }
}
