using LunaticPanel.Core.Abstraction.Extensions;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace GameHost.Games.Lib.Steam;


public static class SteamInfo
{
    public const string USERNAME = "lgsm";
    public static string SteamBase { get; } = Pathf.Combine(Pathf.DirectorySeparatorChar, "home", USERNAME, "Steam");
    public static string SteamConfig { get; } = Pathf.Combine(SteamBase, "config");
    public static string SteamApp { get; } = Pathf.Combine(SteamBase, "steamapps");
    public static string SteamAppCommon { get; } = Pathf.Combine(SteamApp, "common");
    public static string SteamAppWorkshopContent { get; } = Pathf.Combine(SteamApp, "workshop", "content");
}
