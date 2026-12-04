using Klaviyo.Maui;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.LifecycleEvents;

namespace Klaviyo.Maui.Sample;

internal static class MauiProgram
{
    private static IKlaviyoDeepLinks links = null!;
    private static readonly Queue<Uri> pendingRoutes = new();
    private static Action<Uri>? showRoute;

    internal static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseKlaviyo();
#if IOS
        builder.ConfigureLifecycleEvents(events => events.AddiOS(ios => ios
            .SceneWillConnect((_, _, options) =>
            {
                if (options?.UrlContexts is { } contexts)
                    foreach (var context in contexts) TryHandleUrl(context.Url.AbsoluteString);
                if (options?.UserActivities is { } activities)
                    foreach (var activity in activities) TryHandleActivity(activity);
            })
            .SceneOpenUrl((_, contexts) =>
            {
                var handled = false;
                foreach (var context in contexts) handled |= TryHandleUrl(context.Url.AbsoluteString);
                return handled;
            })
            .SceneContinueUserActivity((_, activity) => TryHandleActivity(activity))));
#endif
        var app = builder.Build();
        links = app.Services.GetRequiredService<IKlaviyoDeepLinks>();
        links.SetHandler(Route);
        return app;
    }

#if IOS
    private static bool TryHandleActivity(Foundation.NSUserActivity activity) =>
        activity.ActivityType == "NSUserActivityTypeBrowsingWeb" && TryHandleUrl(activity.WebPageUrl?.AbsoluteString);
#endif

    internal static bool TryHandleUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var url)) return false;
        if (url.Scheme == "klaviyomauisample" && url.Host == "product")
        {
            Route(url);
            return true;
        }
        return url.Scheme == "https" && url.Host == "tracking.example.com" && links.TryHandleTrackingLink(url);
    }

    internal static void Route(Uri route)
    {
        if (showRoute is { } handler) handler(route);
        else
        {
            if (pendingRoutes.Count == 32) pendingRoutes.Dequeue();
            pendingRoutes.Enqueue(route);
        }
    }

    internal static void SetNavigation(Action<Uri>? handler)
    {
        showRoute = handler;
        if (handler is not null)
            while (pendingRoutes.TryDequeue(out var route)) handler(route);
    }
}

internal sealed class App(IKlaviyoClient client, IKlaviyoInAppForms forms) : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var siteId = new Entry { Placeholder = "Public Site ID for a test account" };
        var email = new Entry { Placeholder = "Test email", Keyboard = Keyboard.Email };
        var listId = new Entry { Placeholder = "Disposable test list ID" };
        var status = new Label { Text = "No calls have been submitted." };
        var identify = new Button { Text = "Identify test profile", IsEnabled = false };
        var update = new Button { Text = "Update test profile", IsEnabled = false };
        var track = new Button { Text = "Submit test event", IsEnabled = false };
        var reset = new Button { Text = "Reset profile identity", IsEnabled = false };
        var subscribe = new Button { Text = "Request test email marketing consent", IsEnabled = false };
        var initialize = new Button { Text = "Initialize" };
        var permission = new Button { Text = "Request notification permission", IsEnabled = false };
        var enableForms = new Button { Text = "Enable In-App Forms", IsEnabled = false };
        var disableForms = new Button { Text = "Disable In-App Forms", IsEnabled = false };
        var formsStatus = new Label { Text = "Forms are off." };
        permission.Clicked += async (_, _) =>
        {
#if IOS
            var (granted, error) = await UserNotifications.UNUserNotificationCenter.Current.RequestAuthorizationAsync(
                UserNotifications.UNAuthorizationOptions.Alert | UserNotifications.UNAuthorizationOptions.Badge |
                UserNotifications.UNAuthorizationOptions.Sound);
            if (granted) UIKit.UIApplication.SharedApplication.RegisterForRemoteNotifications();
            status.Text = error is not null ? "Notification permission request failed."
                : granted ? "APNs registration requested." : "Notification permission not granted.";
#elif ANDROID
            var result = await Microsoft.Maui.ApplicationModel.Permissions
                .RequestAsync<Microsoft.Maui.ApplicationModel.Permissions.PostNotifications>();
            status.Text = $"Notification permission: {result}.";
            if (Firebase.FirebaseApp.GetApps(global::Android.App.Application.Context).Count != 0)
            {
                var task = Firebase.Messaging.FirebaseMessaging.Instance.GetToken();
                task.AddOnSuccessListener(new FirebaseTokenListener());
            }
#endif
        };

        initialize.Clicked += (_, _) => Run(() =>
        {
            client.Initialize(siteId.Text ?? "");
            siteId.IsEnabled = false;
            initialize.IsEnabled = false;
            permission.IsEnabled = true;
            enableForms.IsEnabled = true;
            identify.IsEnabled = update.IsEnabled = track.IsEnabled = reset.IsEnabled = subscribe.IsEnabled = true;
        }, "Native initialization call returned.");
        identify.Clicked += (_, _) => Submit(() => client.IdentifyProfile(new() { Email = email.Text ?? "" }));
        update.Clicked += (_, _) => Submit(() => client.UpdateProfile(new() { FirstName = "Sample" }));
        track.Clicked += (_, _) => Submit(() => client.TrackEvent(new KlaviyoEvent("MAUI Interop Smoke Test")
        {
            UniqueId = Guid.NewGuid().ToString(),
            Properties = new Dictionary<string, object?> { ["from_sample"] = true, ["quantity"] = 1 }
        }));
        reset.Clicked += (_, _) => Submit(client.ResetProfile);
        enableForms.Clicked += (_, _) => Run(() =>
        {
            forms.RegisterLifecycleHandler(formEvent => formsStatus.Text = formEvent switch
            {
                KlaviyoFormShown => "Form shown.",
                KlaviyoFormDismissed => "Form dismissed.",
                KlaviyoFormCtaClicked => "Form CTA clicked.",
                _ => "Form lifecycle event received."
            });
            forms.Register();
            enableForms.IsEnabled = false;
            disableForms.IsEnabled = true;
            formsStatus.Text = "Forms registration submitted; waiting for a targeted form.";
        }, "Native forms registration call returned.");
        disableForms.Clicked += (_, _) => Run(() =>
        {
            forms.UnregisterLifecycleHandler();
            forms.Unregister();
            enableForms.IsEnabled = true;
            disableForms.IsEnabled = false;
            formsStatus.Text = "Forms unregistration submitted.";
        }, "Native forms unregistration call returned.");
        subscribe.Clicked += (_, _) => Submit(() => client.Subscribe(new KlaviyoSubscription(
            listId.Text ?? "", new(Email: KlaviyoEmailConsent.Marketing), "MAUI sample")));

        var window = new Window(new ContentPage
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 24,
                    Spacing = 12,
                    Children = { new Label { Text = "Use disposable test data only." }, siteId, initialize, permission, email,
                        identify, update, track, reset, listId, subscribe, status, enableForms, disableForms, formsStatus }
                }
            }
        });
        window.Created += (_, _) => MauiProgram.SetNavigation(route =>
        {
            status.Text = route.Scheme == "klaviyomauisample" && route.Host == "product"
                ? "Product route delivered to app navigation."
                : "Klaviyo destination received; not an app route.";
        });
        window.Destroying += (_, _) => MauiProgram.SetNavigation(null);
        return window;

        void Submit(Action operation) => Run(operation, "Native call returned; queue acceptance and delivery are not confirmed.");

        void Run(Action operation, string success)
        {
            try
            {
                operation();
                status.Text = success;
            }
            catch (Exception error)
            {
                // Native exception messages may contain test account or profile data.
                status.Text = $"Call failed ({error.GetType().Name}).";
            }
        }
    }

#if ANDROID
    private sealed class FirebaseTokenListener : Java.Lang.Object, Android.Gms.Tasks.IOnSuccessListener
    {
        public void OnSuccess(Java.Lang.Object? result)
        {
            if (result?.ToString() is { Length: > 0 } token)
                KlaviyoAndroidPush.ForwardToken(global::Android.App.Application.Context, token);
        }
    }
#endif
}
