using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace MoreCannons.Patches;

/// <summary>
/// The boat has four cannon pedestals but CannonManager only fills two of them:
/// SelectCannon(type, playerNumber) puts the cannon on Boat.playerPedestals[playerNumber]
/// (an array of length 2) and mirrors it into the networked cannonReferences list.
///
/// Every cannon choice the game makes (match start, a player picking another type at
/// the showcase) goes through SelectCannon for player 0 or 1. We mirror each one onto
/// "slot" N+2, so player 1 owns cannons 0 and 2 and player 2 owns cannons 1 and 3,
/// and a type change on either one changes both. Spawning, attaching and network
/// sync of the extra cannons all use the game's own code.
///
/// Deliberately does NOT hook any function patched by the native 3 Player Mod.
/// </summary>
[HarmonyPatch(typeof(CannonManager))]
internal static class ExtraCannonPatches
{
    private const int VanillaCannons = 2;

    // Last type the game chose for player 0, so solo runs can reuse it for player 1's slots.
    private static CannonType? _playerOneType;

    /// <summary>
    /// Solo: the game creates the "player 2" cannon as an automatic Sentry. Make it follow
    /// player 1's type instead, so the lone player owns (and chooses the type of) all cannons.
    /// </summary>
    [HarmonyPrefix, HarmonyPatch(nameof(CannonManager.SelectCannon))]
    private static void BeforeSelectCannon(CannonManager __instance, ref CannonType cannonType, PlayerNumber playerNumber)
    {
        try
        {
            if (playerNumber == PlayerNumber.P1) { _playerOneType = cannonType; return; }
            if (playerNumber != PlayerNumber.P2 || !Plugin.SoloOwnsAll.Value) return;
            if (!__instance.IsServer) return;
            if (__instance.playerState == null || !__instance.playerState.IsSinglePlayer) return;

            var wanted = _playerOneType ?? __instance.GetCurrentCannon(PlayerNumber.P1);
            if (cannonType == wanted) return;
            Plugin.Logger.LogInfo($"Solo: cannon 1 {cannonType} -> {wanted} (follows player 1)");
            cannonType = wanted;
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Solo cannon override failed: {e}");
        }
    }

    [HarmonyPostfix, HarmonyPatch(nameof(CannonManager.SelectCannon))]
    private static void AfterSelectCannon(CannonManager __instance, CannonType cannonType, PlayerNumber playerNumber)
    {
        try
        {
            int owner = (int)playerNumber;
            // Only mirror the game's own selections for player 0/1; our slots (2, 3) are ignored,
            // which also prevents recursion.
            if (owner < 0 || owner >= VanillaCannons) return;
            if (owner >= Plugin.ExtraCannons.Value) return;

            // SelectCannon writes to a server-owned NetworkList: only the host may call it.
            if (!__instance.IsServer) return;

            if (!EnsurePedestals(__instance, Plugin.ExtraCannons.Value)) return;

            int slot = VanillaCannons + owner;
            __instance.SelectCannon(cannonType, (PlayerNumber)slot, null, false); // false: keep saved preference
            Plugin.Logger.LogInfo($"Mirrored {cannonType} of player {owner} onto extra slot {slot}");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"Mirroring cannon selection failed: {e}");
        }
    }

    /// <summary>Make Boat.playerPedestals long enough: vanilla two, then the free pedestals.</summary>
    private static bool EnsurePedestals(CannonManager manager, int extraWanted)
    {
        var boat = manager.boatManager?.Boat;
        var all = manager.boatManager?.CannonPedestals;
        var current = boat?.playerPedestals;
        if (boat == null || all == null || current == null || current.Length < VanillaCannons)
        {
            Plugin.Logger.LogWarning("Boat or pedestals not ready; skipping extra cannons.");
            return false;
        }
        if (current.Length >= VanillaCannons + extraWanted) return true;

        var vanilla = new List<Pedestal>();
        for (int i = 0; i < VanillaCannons; i++) vanilla.Add(current[i]);

        var free = new List<Pedestal>();
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i];
            bool isVanilla = false;
            foreach (var v in vanilla)
                if (v.Pointer == p.Pointer) { isVanilla = true; break; }
            if (!isVanilla) free.Add(p);
        }

        int extra = Math.Min(extraWanted, free.Count);
        if (extra < extraWanted)
            Plugin.Logger.LogWarning($"Only {free.Count} free pedestal(s) on this boat.");
        if (extra == 0) return false;

        var extended = new Il2CppReferenceArray<Pedestal>(VanillaCannons + extra);
        for (int i = 0; i < VanillaCannons; i++) extended[i] = vanilla[i];
        for (int i = 0; i < extra; i++) extended[VanillaCannons + i] = free[i];
        boat.playerPedestals = extended;
        Plugin.Logger.LogInfo($"Boat {boat.name}: playerPedestals extended to {extended.Length} " +
                              $"(extra: {string.Join(", ", free.GetRange(0, extra).ConvertAll(p => p.name))})");
        return true;
    }
}
