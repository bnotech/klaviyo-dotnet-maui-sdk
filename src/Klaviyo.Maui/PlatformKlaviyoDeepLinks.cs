#if IOS
using Foundation;
using Klaviyo.Maui.Binding.iOS;
#else
using Com.Bnotech.Klaviyo.Interop;
#endif
using Microsoft.Maui.ApplicationModel;

namespace Klaviyo.Maui;

internal sealed class PlatformKlaviyoDeepLinks : IKlaviyoDeepLinks
{
    private readonly DeepLinkInbox inbox = new();

    public PlatformKlaviyoDeepLinks()
    {
#if IOS
        NativeKlaviyoBridge.RegisterDeepLinkHandler(Publish);
#else
        callback = new LinkCallback(Publish);
        KlaviyoBridge.RegisterDeepLinkHandler(callback);
#endif
    }

    public void SetHandler(Action<Uri>? handler) => inbox.SetHandler(handler);

    public bool TryHandleTrackingLink(Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);
        if (!url.IsAbsoluteUri || url.Scheme is not ("http" or "https")) return false;
#if IOS
        using var nativeUrl = NSUrl.FromString(url.OriginalString);
        return nativeUrl is not null && NativeKlaviyoBridge.HandleTrackingLink(nativeUrl);
#else
        return KlaviyoBridge.HandleTrackingLink(url.OriginalString);
#endif
    }

    private void Publish(string url) => MainThread.BeginInvokeOnMainThread(() => inbox.Publish(url));

#if ANDROID
    private readonly LinkCallback callback;
    private sealed class LinkCallback(Action<string> publish) : Java.Lang.Object, KlaviyoBridge.ILinkCallback
    {
        public void OnLink(string url) => publish(url);
    }
#endif
}
