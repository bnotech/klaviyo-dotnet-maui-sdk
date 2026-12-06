using Xunit;

namespace Klaviyo.Maui.Core.Tests;

public sealed class DeepLinkTests
{
    [Fact]
    public void ColdRoutesWaitForTheHostAndWarmRoutesAreDeliveredInOrder()
    {
        var inbox = new DeepLinkInbox();
        var routes = new List<string>();
        inbox.Publish("sample://product/cold");
        Assert.Empty(routes);
        inbox.SetHandler(route => routes.Add(route.OriginalString));
        inbox.Publish("sample://product/warm");
        Assert.Equal(["sample://product/cold", "sample://product/warm"], routes);
    }

    [Fact]
    public void ReplacingHostHandlerDoesNotReplayColdRoute()
    {
        var inbox = new DeepLinkInbox();
        inbox.Publish("sample://product/cold");
        inbox.SetHandler(_ => { });
        inbox.SetHandler(_ => throw new InvalidOperationException("Replayed cold route"));
    }

    [Fact]
    public void InvalidNativeDestinationDoesNotReachTheHost()
    {
        var inbox = new DeepLinkInbox();
        inbox.SetHandler(_ => throw new InvalidOperationException("Invalid route"));
        inbox.Publish("/relative");
    }

    [Fact]
    public void ThrowingHostHandlerDoesNotStopLaterRoutes()
    {
        var inbox = new DeepLinkInbox();
        var routes = new List<string>();
        inbox.SetHandler(route =>
        {
            if (route.OriginalString.EndsWith("/bad")) throw new InvalidOperationException("Host route failed.");
            routes.Add(route.OriginalString);
        });
        inbox.Publish("sample://product/bad");
        inbox.Publish("sample://product/good");
        Assert.Equal(["sample://product/good"], routes);
    }
}
