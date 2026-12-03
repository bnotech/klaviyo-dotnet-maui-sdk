using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klaviyo.Maui.Tests;

public class ClientTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void InvalidInputNeverCallsBridge(string? value)
    {
        var bridge = new RecordingBridge();
        using var provider = new ServiceCollection().AddKlaviyoCore(() => bridge).BuildServiceProvider();
        var client = provider.GetRequiredService<IKlaviyoClient>();
        Assert.ThrowsAny<ArgumentException>(() => client.Initialize(value!));
        Assert.Empty(bridge.Calls);
        client.Initialize("ABC123");
        Assert.ThrowsAny<ArgumentException>(() => client.IdentifyEmail(value!));
        Assert.ThrowsAny<ArgumentException>(() => client.TrackEvent(value!));
        Assert.Equal(["initialize:ABC123"], bridge.Calls);
    }

    [Fact]
    public void RegistrationIsSingletonAndInitializationIsIdempotent()
    {
        var bridge = new RecordingBridge();
        var services = new ServiceCollection();
        services.AddKlaviyoCore(() => bridge).AddKlaviyoCore(
            () => throw new InvalidOperationException("Duplicate registration"));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IKlaviyoClient));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var client = provider.GetRequiredService<IKlaviyoClient>();
        Assert.Same(client, scope.ServiceProvider.GetRequiredService<IKlaviyoClient>());
        Assert.Throws<InvalidOperationException>(() => client.IdentifyEmail("test@example.invalid"));
        Assert.Throws<InvalidOperationException>(() => client.TrackEvent("Test event"));
        Assert.Empty(bridge.Calls);
        Parallel.For(0, 20, _ => client.Initialize("ABC123"));
        Assert.Throws<InvalidOperationException>(() => client.Initialize("DEF456"));
        client.IdentifyEmail("test@example.invalid");
        client.TrackEvent("Test event");
        Assert.Equal(["initialize:ABC123", "identify:test@example.invalid", "track:Test event"], bridge.Calls);
    }

    [Fact]
    public void FailedInitializationAllowsRetryWithoutDispatchingOtherOperations()
    {
        var bridge = new RecordingBridge { FailInitialization = true };
        using var provider = new ServiceCollection().AddKlaviyoCore(() => bridge).BuildServiceProvider();
        var client = provider.GetRequiredService<IKlaviyoClient>();
        Assert.Throws<IOException>(() => client.Initialize("ABC123"));
        Assert.Throws<InvalidOperationException>(() => client.TrackEvent("Test event"));
        Assert.Throws<InvalidOperationException>(() => client.IdentifyEmail("test@example.invalid"));
        bridge.FailInitialization = false;
        client.Initialize("DEF456");
        client.TrackEvent("Test event");
        Assert.Equal(["initialize:ABC123", "initialize:DEF456", "track:Test event"], bridge.Calls);
    }

    private sealed class RecordingBridge : IPlatformKlaviyoBridge
    {
        public bool SupportsNullProperties => true;
        public bool SupportsIncrementalTimezone => true;
        public List<string> Calls { get; } = [];
        public bool FailInitialization { get; set; }

        public void Initialize(string siteId)
        {
            Calls.Add($"initialize:{siteId}");
            if (FailInitialization)
                throw new IOException("Native initialization failed.");
        }

        public void IdentifyEmail(string email) => Calls.Add($"identify:{email}");
        public void TrackEvent(string name) => Calls.Add($"track:{name}");
        public void IdentifyProfile(string json) => throw new NotSupportedException();
        public void UpdateProfile(string json) => throw new NotSupportedException();
        public void ResetProfile() => throw new NotSupportedException();
        public KlaviyoProfileIdentifiers GetProfileIdentifiers() => throw new NotSupportedException();
        public void TrackEventPayload(string json) => throw new NotSupportedException();
        public void Subscribe(string json) => throw new NotSupportedException();
    }
}
