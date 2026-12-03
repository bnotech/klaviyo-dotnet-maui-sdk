using Foundation;
using ObjCRuntime;

namespace Klaviyo.Maui.Binding.iOS;

[BaseType(typeof(NSObject), Name = "KlaviyoMauiNativeBridge")]
[Internal]
[DisableDefaultCtor]
interface NativeKlaviyoBridge
{
    [Static]
    [Export("initializeWithSiteId:")]
    void Initialize(string siteId);

    [Static]
    [Export("identifyEmail:")]
    void IdentifyEmail(string email);

    [Static]
    [Export("trackEvent:")]
    void TrackEvent(string name);
}
