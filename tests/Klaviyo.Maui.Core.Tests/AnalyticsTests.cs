using System.Text.Json;
using Xunit;

namespace Klaviyo.Maui.Tests;

public class AnalyticsTests
{
    [Fact]
    public void ProfilePatchPreservesOmissionAndExplicitNullProperty()
    {
        var (client, bridge) = CreateClient();
        client.UpdateProfile(new KlaviyoProfile
        {
            FirstName = "Ada",
            Properties = new Dictionary<string, object?> { ["remove_me"] = null }
        });

        using var payload = JsonDocument.Parse(bridge.Last!.Value.Json);
        Assert.Equal("update", bridge.Last.Value.Operation);
        Assert.False(payload.RootElement.TryGetProperty("email", out _));
        Assert.Equal("Ada", payload.RootElement.GetProperty("firstName").GetString());
        Assert.Equal(JsonValueKind.Null, payload.RootElement.GetProperty("properties").GetProperty("remove_me").ValueKind);
    }

    [Fact]
    public void ProfileReplacementUsesASeparateNativeOperation()
    {
        var (client, bridge) = CreateClient();
        client.IdentifyProfile(new KlaviyoProfile { ExternalId = "customer-42" });
        Assert.Equal("identify", bridge.Last!.Value.Operation);
        using var payload = JsonDocument.Parse(bridge.Last.Value.Json);
        Assert.Equal("customer-42", payload.RootElement.GetProperty("externalId").GetString());
        Assert.False(payload.RootElement.TryGetProperty("email", out _));
    }

    [Fact]
    public void ResetDoesNotSubmitAnotherProfileOrEvent()
    {
        var (client, bridge) = CreateClient();
        client.ResetProfile();
        Assert.Equal(["initialize", "reset"], bridge.Operations);
    }

    [Fact]
    public void EventKeepsTypedPropertiesAndDeduplicationFields()
    {
        var (client, bridge) = CreateClient();
        client.TrackEvent(new KlaviyoEvent("Purchase")
        {
            Value = 12.5, Currency = "EUR", UniqueId = "order-17",
            Properties = new Dictionary<string, object?> { ["items"] = new object[] { 2, true, "SKU" } }
        });
        using var payload = JsonDocument.Parse(bridge.Last!.Value.Json);
        var root = payload.RootElement;
        Assert.Equal("event", bridge.Last.Value.Operation);
        Assert.Equal("Purchase", root.GetProperty("name").GetString());
        Assert.Equal(12.5, root.GetProperty("value").GetDouble());
        Assert.Equal("EUR", root.GetProperty("currency").GetString());
        Assert.Equal("order-17", root.GetProperty("uniqueId").GetString());
        var items = root.GetProperty("properties").GetProperty("items");
        Assert.Equal(2, items[0].GetInt32());
        Assert.True(items[1].GetBoolean());
        Assert.Equal("SKU", items[2].GetString());
        Assert.Equal(["initialize", "event"], bridge.Operations);
    }

    [Fact]
    public void StandardMetricIsNotSentAsACustomName()
    {
        var (client, bridge) = CreateClient();
        client.TrackEvent(new KlaviyoEvent(KlaviyoMetric.ViewedProduct));
        using var payload = JsonDocument.Parse(bridge.Last!.Value.Json);
        Assert.False(payload.RootElement.TryGetProperty("name", out _));
        Assert.Equal(2, payload.RootElement.GetProperty("metric").GetInt32());
    }

    [Fact]
    public void CurrentIdentifiersComeFromNativeState()
    {
        var (client, bridge) = CreateClient();
        Assert.Equal(new KlaviyoProfileIdentifiers("test@example.invalid", null, "customer-42"),
            client.GetProfileIdentifiers());
        Assert.Equal(["initialize", "read"], bridge.Operations);
    }

    [Fact]
    public void SubscriptionKeepsChannelsSeparateFromBroadMarketingConsent()
    {
        var (client, bridge) = CreateClient();
        client.Subscribe(new KlaviyoSubscription("test-list", new KlaviyoSubscriptionChannels(
            Email: KlaviyoEmailConsent.OpenTracking, Sms: KlaviyoMessagingConsent.Transactional), "sample"));
        using var explicitPayload = JsonDocument.Parse(bridge.Last!.Value.Json);
        Assert.Equal("subscribe", bridge.Last.Value.Operation);
        Assert.Equal("test-list", explicitPayload.RootElement.GetProperty("listId").GetString());
        Assert.Equal("sample", explicitPayload.RootElement.GetProperty("customSource").GetString());
        var channels = explicitPayload.RootElement.GetProperty("channels");
        Assert.Equal(2, channels.GetProperty("email").GetInt32());
        Assert.Equal(2, channels.GetProperty("sms").GetInt32());
        Assert.False(channels.TryGetProperty("whatsapp", out _));
        client.Subscribe(KlaviyoSubscription.AllAvailableMarketing("test-list"));
        using var broadPayload = JsonDocument.Parse(bridge.Last!.Value.Json);
        Assert.False(broadPayload.RootElement.TryGetProperty("channels", out _));
    }

    [Fact]
    public void AnalyticsCannotDispatchBeforeInitialization()
    {
        var bridge = new RecordingBridge();
        IKlaviyoClient client = new KlaviyoClient(bridge);
        Assert.Throws<InvalidOperationException>(() => client.IdentifyProfile(new() { Email = "test@example.invalid" }));
        Assert.Throws<InvalidOperationException>(() => client.UpdateProfile(new() { FirstName = "Ada" }));
        Assert.Throws<InvalidOperationException>(() => client.TrackEvent(new KlaviyoEvent("Open")));
        Assert.Throws<InvalidOperationException>(() => client.Subscribe(KlaviyoSubscription.AllAvailableMarketing("list")));
        Assert.Throws<InvalidOperationException>(client.ResetProfile);
        Assert.Empty(bridge.Operations);
    }

    [Fact]
    public void UnsupportedProfileClearingDoesNotPartiallyUpdate()
    {
        var (client, bridge) = CreateClient();
        bridge.SupportsNullProperties = false;
        var properties = new Dictionary<string, object?> { ["remove_me"] = null };
        Assert.Throws<PlatformNotSupportedException>(() => client.UpdateProfile(new() { FirstName = "Ada", Properties = properties }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Fact]
    public void UnsupportedTimezonePatchDoesNotPartiallyUpdate()
    {
        var (client, bridge) = CreateClient();
        bridge.SupportsIncrementalTimezone = false;
        Assert.Throws<PlatformNotSupportedException>(() => client.UpdateProfile(new()
        {
            FirstName = "Ada", Location = new() { Timezone = "Europe/Berlin" }
        }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Theory]
    [InlineData("email")]
    [InlineData("phone_number")]
    [InlineData("external_id")]
    [InlineData("anonymous_id")]
    [InlineData("push_token")]
    [InlineData("first_name")]
    public void CustomPropertiesCannotOverrideNativeProfileFields(string key)
    {
        var (client, bridge) = CreateClient();
        var profile = new KlaviyoProfile
        {
            Email = "safe@example.invalid",
            Properties = new Dictionary<string, object?> { [key] = "unexpected" }
        };
        Assert.Throws<ArgumentException>(() => client.IdentifyProfile(profile));
        Assert.Throws<ArgumentException>(() => client.UpdateProfile(profile with { Email = null }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Fact]
    public void UnsupportedEventNullIsRejectedInsteadOfDropped()
    {
        var (client, bridge) = CreateClient();
        bridge.SupportsNullProperties = false;
        Assert.Throws<PlatformNotSupportedException>(() => client.TrackEvent(new KlaviyoEvent("Open")
        {
            Properties = new Dictionary<string, object?> { ["note"] = null }
        }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Fact]
    public void NumbersOutsideTheSharedNativeRangeAreRejected()
    {
        var (client, bridge) = CreateClient();
        foreach (var value in new object[] { ulong.MaxValue, 0.1234567890123456789012345678m })
            Assert.Throws<ArgumentException>(() => client.TrackEvent(new KlaviyoEvent("Open")
            {
                Properties = new Dictionary<string, object?> { ["value"] = value }
            }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NonFiniteEventValuesAreRejectedBeforeDispatch(double value)
    {
        var (client, bridge) = CreateClient();
        Assert.Throws<ArgumentException>(() => client.TrackEvent(new KlaviyoEvent("Open") { Value = value }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NonFiniteDoublePropertiesAreRejectedBeforeDispatch(double value)
    {
        var (client, bridge) = CreateClient();
        Assert.Throws<ArgumentException>(() => client.TrackEvent(new KlaviyoEvent("Open")
        {
            Properties = new Dictionary<string, object?> { ["score"] = value }
        }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void NonFiniteFloatPropertiesAreRejectedBeforeDispatch(float value)
    {
        var (client, bridge) = CreateClient();
        Assert.Throws<ArgumentException>(() => client.TrackEvent(new KlaviyoEvent("Open")
        {
            Properties = new Dictionary<string, object?> { ["score"] = value }
        }));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    [Theory]
    [InlineData(double.NaN, 13.4)]
    [InlineData(13.4, double.NaN)]
    [InlineData(double.PositiveInfinity, double.NegativeInfinity)]
    public void NonFiniteProfileCoordinatesAreRejectedBeforeDispatch(double latitude, double longitude)
    {
        var (client, bridge) = CreateClient();
        var profile = new KlaviyoProfile
        {
            Email = "safe@example.invalid",
            Location = new() { Latitude = latitude, Longitude = longitude }
        };
        Assert.Throws<ArgumentException>(() => client.IdentifyProfile(profile));
        Assert.Throws<ArgumentException>(() => client.UpdateProfile(profile));
        Assert.Equal(["initialize"], bridge.Operations);
    }

    private static (IKlaviyoClient, RecordingBridge) CreateClient()
    {
        var bridge = new RecordingBridge();
        IKlaviyoClient client = new KlaviyoClient(bridge);
        client.Initialize("ABC123");
        return (client, bridge);
    }

    private sealed class RecordingBridge : IPlatformKlaviyoBridge
    {
        public List<string> Operations { get; } = [];
        public (string Operation, string Json)? Last { get; private set; }
        public bool SupportsNullProperties { get; set; } = true;
        public bool SupportsIncrementalTimezone { get; set; } = true;
        public void Initialize(string siteId) => Operations.Add("initialize");
        public void IdentifyEmail(string email) => throw new NotSupportedException();
        public void TrackEvent(string name) => throw new NotSupportedException();
        public void ResetProfile() => Operations.Add("reset");
        public void IdentifyProfile(string json) => Record("identify", json);
        public void UpdateProfile(string json) => Record("update", json);
        public void TrackEventPayload(string json) => Record("event", json);
        public void Subscribe(string json) => Record("subscribe", json);
        public KlaviyoProfileIdentifiers GetProfileIdentifiers()
        {
            Operations.Add("read");
            return new("test@example.invalid", null, "customer-42");
        }

        private void Record(string operation, string json)
        {
            Operations.Add(operation);
            Last = (operation, json);
        }
    }
}
