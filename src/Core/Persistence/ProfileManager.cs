using System.Text.Json;
using RealmBuilders.Core.Progression;

namespace RealmBuilders.Core.Persistence;

public static class ProfileManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string SerializeProfiles(List<PlayerProfile> profiles)
    {
        return JsonSerializer.Serialize(profiles, JsonOptions);
    }

    public static List<PlayerProfile> DeserializeProfiles(string json)
    {
        return JsonSerializer.Deserialize<List<PlayerProfile>>(json, JsonOptions)
            ?? new List<PlayerProfile>();
    }

    public static string SerializeProfile(PlayerProfile profile)
    {
        return JsonSerializer.Serialize(profile, JsonOptions);
    }

    public static PlayerProfile? DeserializeProfile(string json)
    {
        return JsonSerializer.Deserialize<PlayerProfile>(json, JsonOptions);
    }
}
