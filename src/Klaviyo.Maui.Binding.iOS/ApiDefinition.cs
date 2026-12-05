using System;
using Foundation;
using ObjCRuntime;
using UserNotifications;

namespace Klaviyo.Maui.Binding.iOS;

[BaseType(typeof(NSObject), Name = "KlaviyoMauiGeofenceRegion"), Internal, DisableDefaultCtor]
interface NativeKlaviyoGeofenceRegion
{
    [Export("identifier")]
    string Identifier { get; }

    [Export("latitude")]
    double Latitude { get; }

    [Export("longitude")]
    double Longitude { get; }

    [Export("radiusMeters")]
    double RadiusMeters { get; }
}

[BaseType(typeof(NSObject), Name = "KlaviyoMauiNativeGeofencingBridge"), Internal, DisableDefaultCtor]
interface NativeKlaviyoGeofencingBridge
{
    [Static, Export("register")]
    void Register();

    [Static, Export("unregister")]
    void Unregister();

    [Static, Export("getCurrentGeofencesWithCompletion:")]
    void GetCurrentGeofences(Action<NativeKlaviyoGeofenceRegion[]> completion);
}

delegate void FormsLifecycleCallback(int kind, string id, string name, [NullAllowed] string buttonLabel, [NullAllowed] string url);

[BaseType(typeof(NSObject), Name = "KlaviyoMauiFormsTokenRequest"), Internal, DisableDefaultCtor]
interface NativeFormsTokenRequest
{
    [Export("setCancellationHandler:")]
    void SetCancellationHandler(Action handler);

    [Export("complete:failure:")]
    void Complete([NullAllowed] string token, int failure);
}

[BaseType(typeof(NSObject), Name = "KlaviyoMauiNativeFormsBridge"), Internal, DisableDefaultCtor]
interface NativeKlaviyoFormsBridge
{
    [Static, Export("registerWithDefault:seconds:")]
    void Register(bool useDefault, int seconds);

    [Static, Export("unregister")]
    void Unregister();

    [Static, Export("setTokenProvider:")]
    void SetTokenProvider([NullAllowed] Action<NativeFormsTokenRequest> provider);

    [Static, Export("setLifecycleHandler:")]
    void SetLifecycleHandler([NullAllowed] FormsLifecycleCallback handler);
}

[BaseType(typeof(NSObject), Name = "KlaviyoMauiNativeBridge")]
[Internal]
[DisableDefaultCtor]
interface NativeKlaviyoBridge
{
    [Static, Export("registerDeepLinkHandler:")]
    void RegisterDeepLinkHandler(Action<string> handler);

    [Static, Export("handleTrackingLink:")]
    bool HandleTrackingLink(NSUrl url);

    [Static, Export("getPushToken")]
    [return: NullAllowed]
    string GetPushToken();

    [Static, Export("setDeviceToken:")]
    void SetDeviceToken(NSData token);

    [Static, Export("setPushToken:")]
    void SetPushToken(string token);

    [Static, Export("setBadgeCount:")]
    void SetBadgeCount(nint count);

    [Static, Export("isKlaviyoNotification:")]
    bool IsKlaviyoNotification(UNNotification notification);

    [Static, Export("handleNotificationResponse:completion:")]
    bool HandleNotificationResponse(UNNotificationResponse response, Action completion);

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
