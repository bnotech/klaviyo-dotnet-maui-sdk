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
        var first = new List<string>();
        var second = new List<string>();
        inbox.Publish("sample://product/cold");
        inbox.SetHandler(route => first.Add(route.OriginalString));
        inbox.SetHandler(route => second.Add(route.OriginalString));
        Assert.Equal(["sample://product/cold"], first);
        Assert.Empty(second);
    }

    [Fact]
    public void InvalidNativeDestinationDoesNotReachTheHost()
    {
        var inbox = new DeepLinkInbox();
        var routes = new List<string>();
        inbox.SetHandler(route => routes.Add(route.OriginalString));
        inbox.Publish("/relative");
        Assert.Empty(routes);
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
