using Foundation;
using Klaviyo.Maui.NotificationService.iOS;
using ObjCRuntime;

namespace Klaviyo.Maui.Sample;

[Register("NotificationService")]
public sealed class NotificationService : KlaviyoNotificationServiceExtension
{
    public NotificationService(NativeHandle handle) : base(handle)
    {
    }
}
