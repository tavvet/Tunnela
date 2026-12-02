using Tunnela.Contracts.Localization;

namespace Tunnela.Core;

internal static class EndpointIdentity
{
    internal static (string Hostname, string CustomSni) Parse(string hostname, string customSni)
    {
        if (!hostname.Contains('|')) return (hostname, customSni);
        var parts = hostname.Split('|');
        if (parts.Length != 2 || parts[0].Length == 0 || customSni.Length > 0)
            throw new ProfileImportException(Messages.Get("Import.SniAmbiguous"));

        // Upstream's legacy form is SNI|certificate-name; custom_sni separates those roles.
        return (parts[1].Length > 0 ? parts[1] : parts[0], parts[0]);
    }
}
