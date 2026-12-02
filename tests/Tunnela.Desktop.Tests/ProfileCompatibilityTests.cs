using System.Text.Json;
using Tunnela.Contracts;

namespace Tunnela.Desktop.Tests;

// Synthetic in-memory storage/editor checks; no DPAPI file, window, or service is used.
public sealed class ProfileCompatibilityTests
{
    [Theory]
    [InlineData("chrome")]
    [InlineData("firefox")]
    [InlineData("default")]
    public void EditingAndSavingPreserveImportedTlsSettings(string tlsProfile)
    {
        var imported = new ServerProfile
        {
            Name = "Original",
            TlsProfile = tlsProfile,
            ClientRandomAuthKey = "abcdef0123456789",
            ClientRandom = "00112233445566778899aabbccddeeff",
            DeviceName = "Imported adapter",
            LogLevel = "debug"
        };
        var editor = new ProfileEditor(imported) { Name = "Edited" };
        var saved = editor.ToProfile();
        var json = JsonSerializer.Serialize(new ProfileCollection { Profiles = [saved] });
        var restored = JsonSerializer.Deserialize<ProfileCollection>(json)!.Profiles.Single();
        editor.MarkSaved(restored);

        Assert.Equal("Edited", restored.Name);
        Assert.Equal(imported.TlsProfile, restored.TlsProfile);
        Assert.Equal(imported.ClientRandomAuthKey, restored.ClientRandomAuthKey);
        Assert.Equal(imported.ClientRandom, restored.ClientRandom);
        Assert.Equal(imported.DeviceName, restored.DeviceName);
        Assert.Equal(imported.LogLevel, restored.LogLevel);
        Assert.Equal(JsonSerializer.Serialize(restored), JsonSerializer.Serialize(editor.ToProfile()));
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void ExistingStoredProfilesUseCompatibleTlsDefaultsWithoutMigration()
    {
        const string previousStorage = """
            {"SchemaVersion":1,"Profiles":[{"Name":"Existing","Hostname":"vpn.example.invalid","Password":"synthetic-password"}]}
            """;

        var collection = JsonSerializer.Deserialize<ProfileCollection>(previousStorage)!;
        var profile = collection.Profiles.Single();

        Assert.Equal(1, collection.SchemaVersion);
        Assert.Equal("chrome", profile.TlsProfile);
        Assert.Equal("", profile.ClientRandomAuthKey);
        Assert.Equal("synthetic-password", profile.Password);
    }
}
