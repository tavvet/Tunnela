using Tunnela.Contracts;

namespace Tunnela.Desktop;

internal static class ServiceCompatibility
{
    // Older services accept IPC v1 but silently ignore newer profile properties.
    // Keep status and disconnect usable while requiring a matching engine for new connections.
    public static bool CanSend(string command, string? engineVersion) =>
        command != "connect" || string.Equals(engineVersion, ServiceProtocol.SupportedEngineVersion, StringComparison.Ordinal);
}
