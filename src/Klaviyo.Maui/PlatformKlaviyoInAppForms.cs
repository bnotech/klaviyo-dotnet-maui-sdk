using System.Diagnostics;

namespace Klaviyo.Maui;

internal sealed partial class PlatformKlaviyoInAppForms : IPlatformKlaviyoInAppForms
{
    public void EnsureMainThread()
    {
        if (!Microsoft.Maui.ApplicationModel.MainThread.IsMainThread)
            throw new InvalidOperationException("Configure Klaviyo In-App Forms on the UI thread.");
    }

    private static void ForwardLifecycleEvent(Action<KlaviyoFormLifecycleEvent> handler,
        int kind, string id, string name, string? buttonLabel, string? url)
    {
        KlaviyoFormLifecycleEvent? formEvent = kind switch
        {
            0 => new KlaviyoFormShown(id, name),
            1 => new KlaviyoFormDismissed(id, name),
            2 when buttonLabel is not null && url is not null => new KlaviyoFormCtaClicked(id, name, buttonLabel, url),
            _ => null
        };
        if (formEvent is null)
            Trace.TraceError("The Klaviyo native bridge returned an invalid form lifecycle event.");
        else
            handler(formEvent);
    }
}
