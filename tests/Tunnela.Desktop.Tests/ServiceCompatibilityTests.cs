using System.Text.Json;
using Tunnela.Contracts;

namespace Tunnela.Desktop.Tests;

// Pure command policy: no window, service, pipe, or profile store is accessed.
public sealed class ServiceCompatibilityTests
{
    [Fact]
    public void MatchingEngineCanReceiveProfiles() =>
        Assert.True(ServiceCompatibility.CanSend("connect", "1.3.0"));

    [Theory]
    [InlineData("1.1.7")]
    [InlineData("1.3.0-rc.4")]
    [InlineData("1.3.1")]
    [InlineData("")]
    [InlineData(null)]
    public void IncompatibleOrUnconfirmedEngineCannotReceiveProfiles(string? engineVersion) =>
        Assert.False(ServiceCompatibility.CanSend("connect", engineVersion));

    [Fact]
    public void MissingVersionInStatusResponseCannotAssertEngineCompatibility()
    {
        var response = JsonSerializer.Deserialize<ServiceResponse>("""
            {"Success":true,"Snapshot":{"State":0,"EngineAvailable":true}}
            """)!;

        Assert.Equal("", response.Snapshot.EngineVersion);
        Assert.False(ServiceCompatibility.CanSend("connect", response.Snapshot.EngineVersion));
        Assert.True(ServiceCompatibility.CanSend("disconnect", response.Snapshot.EngineVersion));
    }

    [Theory]
    [InlineData("status", "1.1.7")]
    [InlineData("logs", "1.1.7")]
    [InlineData("disconnect", "1.1.7")]
    [InlineData("disconnect", "")]
    [InlineData("disconnect", null)]
    public void ExistingTunnelCanStillBeInspectedAndStopped(string command, string? engineVersion) =>
        Assert.True(ServiceCompatibility.CanSend(command, engineVersion));
}
