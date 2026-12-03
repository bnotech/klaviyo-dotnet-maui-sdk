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
        var status = new Label { Text = "No calls have been submitted." };
        var identify = new Button { Text = "Identify test profile", IsEnabled = false };
        var track = new Button { Text = "Submit test event", IsEnabled = false };
        var initialize = new Button { Text = "Initialize" };

        initialize.Clicked += (_, _) => Run(() =>
        {
            client.Initialize(siteId.Text ?? "");
            siteId.IsEnabled = false;
            initialize.IsEnabled = false;
            identify.IsEnabled = track.IsEnabled = true;
        }, "Native initialization call returned.");
        identify.Clicked += (_, _) => Run(() => client.IdentifyEmail(email.Text ?? ""), "Native identify call returned.");
        track.Clicked += (_, _) => Run(() => client.TrackEvent("MAUI Interop Smoke Test"), "Native event call returned; delivery is not confirmed.");

        return new Window(new ContentPage
        {
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 24,
                    Spacing = 12,
                    Children = { new Label { Text = "Use disposable test data only." }, siteId, initialize, email, identify, track, status }
                }
            }
        });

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
