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

    [Static]
    [Export("identifyProfile:")]
    void IdentifyProfile(string json);

    [Static]
    [Export("updateProfile:")]
    void UpdateProfile(string json);

    [Static]
    [Export("resetProfile")]
    void ResetProfile();

    [Static]
    [Export("getEmail")]
    [return: NullAllowed]
    string GetEmail();

    [Static]
    [Export("getPhoneNumber")]
    [return: NullAllowed]
    string GetPhoneNumber();

    [Static]
    [Export("getExternalId")]
    [return: NullAllowed]
    string GetExternalId();

    [Static]
    [Export("trackEventPayload:")]
    void TrackEventPayload(string json);

    [Static]
    [Export("subscribe:")]
    void Subscribe(string json);
}
