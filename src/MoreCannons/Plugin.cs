using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace MoreCannons;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "dev.thales3006.shipoffools.morecannons";
    public const string Name = "More Cannons";
    public const string Version = "1.0.0";

    internal static ManualLogSource Logger { get; private set; } = null!;
    internal static ConfigEntry<int> ExtraCannons { get; private set; } = null!;
    internal static ConfigEntry<bool> SoloOwnsAll { get; private set; } = null!;

    public override void Load()
    {
        Logger = Log;
        ExtraCannons = Config.Bind("Cannons", "ExtraCannons", 2,
            new ConfigDescription(
                "How many cannons to add on the boat's empty pedestals (0 = vanilla). " +
                "Every player in a co-op session must use the same value.",
                new AcceptableValueRange<int>(0, 2)));

        SoloOwnsAll = Config.Bind("Cannons", "SoloPlayerOwnsAllCannons", true,
            "In a solo run the game makes the second cannon an automatic Sentry. When true, the " +
            "'player 2' cannons (and their extra copy) become normal manned cannons that follow " +
            "player 1's chosen type, so the lone player owns all four.");

        new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
        Logger.LogInfo($"{Name} {Version} loaded (ExtraCannons={ExtraCannons.Value})");
    }
}
