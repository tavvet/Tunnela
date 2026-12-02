using System.Text.Json;
using Tunnela.Contracts;

namespace Tunnela.Service.Tests;

public sealed class InstallConfigurationTests
{
    [Fact]
    public void MissingManifestVersionDoesNotAssumeTheSupportedEngine()
    {
        // Deserialization only: no installed files, identity, ACL, or service is accessed.
        var manifest = JsonSerializer.Deserialize<InstallConfiguration>("""
            {"ControllerSid":"S-1-5-21-101-202-303-1001","EngineSha256":"synthetic","WintunSha256":"synthetic"}
            """)!;

        Assert.NotEqual(ServiceProtocol.SupportedEngineVersion, manifest.EngineVersion);
        Assert.Equal("", manifest.EngineVersion);
    }
}
