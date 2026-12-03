using Klaviyo.Maui;

namespace Klaviyo.Maui.Sample;

internal static class MauiProgram
{
    internal static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder().UseMauiApp<App>().UseKlaviyo().Build();
}

internal sealed class App(IKlaviyoClient client) : Application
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

        initialize.Clicked += (_, _) => Run(() =>
        {
            client.Initialize(siteId.Text ?? "");
            siteId.IsEnabled = false;
            initialize.IsEnabled = false;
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
        subscribe.Clicked += (_, _) => Submit(() => client.Subscribe(new KlaviyoSubscription(
            listId.Text ?? "", new(Email: KlaviyoEmailConsent.Marketing), "MAUI sample")));

        return new Window(new ContentPage
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 24,
                    Spacing = 12,
                    Children = { new Label { Text = "Use disposable test data only." }, siteId, initialize, email,
                        identify, update, track, reset, listId, subscribe, status }
                }
            }
        });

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
}
