namespace Klaviyo.Maui;

/// <summary>Push identity operations shared by APNs and FCM. Permissions and callback registration belong to the host.</summary>
public interface IKlaviyoPush
{
    /// <summary>The token currently known to Klaviyo, or null. This does not fetch a token from the OS.</summary>
    string? Token { get; }
}

public enum KlaviyoPushOwnership
{
    Disabled,
    Manual,
    Automatic
}

internal static class PushForwarding
{
    internal static bool TryManual(KlaviyoPushOwnership ownership, Func<bool> forward) =>
        ownership == KlaviyoPushOwnership.Manual && forward();

    // Pinned Android 4.6.0 attaches the body URL even to an explicit Open App action.
    internal static Uri? NotificationDestination(string? action, Func<string?> getNativeLink) =>
        action != "Open App" && Uri.TryCreate(getNativeLink(), UriKind.Absolute, out var url) && !url.IsFile
            ? url : null;
}
