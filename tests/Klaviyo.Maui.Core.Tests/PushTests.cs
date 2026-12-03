using Xunit;

namespace Klaviyo.Maui.Core.Tests;

public sealed class PushTests
{
    [Theory]
    [InlineData(KlaviyoPushOwnership.Disabled)]
    [InlineData(KlaviyoPushOwnership.Automatic)]
    public void HostForwardingDoesNotRunWhenTheHostDoesNotOwnTheCallback(KlaviyoPushOwnership ownership)
    {
        Assert.False(PushForwarding.TryManual(ownership, () => throw new InvalidOperationException()));
    }

    [Fact]
    public void ForeignPayloadRemainsUnhandled()
    {
        Assert.False(PushForwarding.TryManual(KlaviyoPushOwnership.Manual, () => false));
    }

    [Fact]
    public void ManualCallbackForwardsExactlyOnce()
    {
        var forwards = 0;
        Assert.True(PushForwarding.TryManual(KlaviyoPushOwnership.Manual, () => ++forwards == 1));
        Assert.Equal(1, forwards);
    }

    [Theory]
    [InlineData("Open App", null)]
    [InlineData("Deep Link", "sample://product/button")]
    [InlineData(null, "sample://product/button")]
    public void OpenAppActionDoesNotFallBackToABodyLink(string? action, string? expected)
    {
        var link = PushForwarding.NotificationDestination(action, () => "sample://product/button");
        Assert.Equal(expected, link?.OriginalString);
    }
}
