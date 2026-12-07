using System.Collections.Concurrent;
using Klaviyo.Maui.NotificationService.iOS;
using Xunit;

namespace Klaviyo.Maui.Tests;

public class NotificationServiceDeliveryTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnprocessableContentPassesThroughUnchanged(bool isKlaviyo)
    {
        var fixture = new Fixture();
        fixture.Start(isKlaviyo, () => null);
        fixture.Delivery.Expire();

        Assert.Same(fixture.Original, Assert.Single(fixture.Results));
        Assert.Null(fixture.Media);
        Assert.Equal(0, fixture.ExpiryCalls);
    }

    [Fact]
    public void SynchronousCompletionWinsOverExpiry()
    {
        var fixture = new Fixture();
        fixture.Start(duringReceive: (rich, complete) => complete(rich));
        fixture.Delivery.Expire();

        Assert.Same(fixture.Rich, Assert.Single(fixture.Results));
        Assert.Equal(0, fixture.ExpiryCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExpiryDeliversIndependentFallbackWithBadge(bool duringReceive)
    {
        var fixture = new Fixture();
        fixture.Start(duringReceive: (_, _) =>
        {
            if (duringReceive)
                fixture.Delivery.Expire();
        });
        if (!duringReceive)
            fixture.Delivery.Expire();
        fixture.Media!(fixture.Rich!);
        fixture.Delivery.Expire();

        var result = Assert.Single(fixture.Results);
        Assert.NotSame(fixture.Rich, result);
        Assert.NotSame(fixture.Original, result);
        Assert.Equal(19, result.Badge);
        Assert.Equal(1, fixture.ExpiryCalls);
    }

    [Fact]
    public async Task ConcurrentExpiryAndMediaDeliverOnce()
    {
        var fixture = new Fixture();
        fixture.Start();
        using var race = new Barrier(2);
        await Task.WhenAll(
            Task.Run(() => { race.SignalAndWait(); fixture.Delivery.Expire(); }),
            Task.Run(() => { race.SignalAndWait(); fixture.Media!(fixture.Rich!); }));

        Assert.Equal(19, Assert.Single(fixture.Results).Badge);
        Assert.InRange(fixture.ExpiryCalls, 0, 1);
    }

    private sealed class Content
    {
        public int Badge { get; set; }
    }

    private sealed class Fixture
    {
        public NotificationServiceDelivery<Content> Delivery { get; } = new();
        public Content Original { get; } = new();
        public ConcurrentQueue<Content> Results { get; } = new();
        public Content? Rich { get; private set; }
        public Action<Content>? Media { get; private set; }
        public int ExpiryCalls { get; private set; }

        public void Start(bool isKlaviyo = true, Func<Content?>? copy = null,
            Action<Content, Action<Content>>? duringReceive = null) =>
            Delivery.Receive(Original, isKlaviyo, copy ?? (() => new Content()),
                (rich, complete) =>
                {
                    Rich = rich;
                    Media = complete;
                    duringReceive?.Invoke(rich, complete);
                    rich.Badge = 19;
                },
                (fallback, complete) => { ExpiryCalls++; complete(fallback); },
                (rich, fallback) => fallback.Badge = rich.Badge,
                Results.Enqueue);
    }
}
