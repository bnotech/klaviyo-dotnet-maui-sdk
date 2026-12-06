using System.Diagnostics;

namespace Klaviyo.Maui;

/// <summary>Receives native Klaviyo link destinations on the UI thread.</summary>
public interface IKlaviyoDeepLinks
{
    /// <summary>Sets the app's route handler and delivers any pending cold-start links. Call on the UI thread.</summary>
    void SetHandler(Action<Uri>? handler);

    /// <summary>Asks Klaviyo to resolve a tracking link. Pass only URLs from the app's configured tracking domain.</summary>
    bool TryHandleTrackingLink(Uri url);
}

internal sealed class DeepLinkInbox
{
    private readonly Queue<Uri> pending = new();
    private Action<Uri>? handler;
    private bool draining;

    internal void SetHandler(Action<Uri>? value)
    {
        handler = value;
        Drain();
    }

    internal void Publish(string? target)
    {
        if (!Uri.TryCreate(target, UriKind.Absolute, out var url) || url.IsFile) return;
        if (pending.Count == 32) pending.Dequeue();
        pending.Enqueue(url);
        Drain();
    }

    private void Drain()
    {
        if (draining) return;
        draining = true;
        try
        {
            while (handler is { } current && pending.TryDequeue(out var route))
            {
                try
                {
                    current(route);
                }
                catch (Exception)
                {
                    Trace.TraceError("The Klaviyo deep link handler failed.");
                }
            }
        }
        finally { draining = false; }
    }
}
