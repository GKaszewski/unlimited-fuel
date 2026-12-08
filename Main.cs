global using static UnlimitedFuel.Logger;
using System;
using HarmonyLib;
using ModLoader.Framework;
using ModLoader.Framework.Attributes;

namespace UnlimitedFuel;

[ItemId("gabrielkaszewski.UnlimitedFuel")] // Harmony ID for your mod, make sure this is unique
public class Main : VtolMod {
    private Harmony harmony;

    private void Awake() {
        harmony = new Harmony("gabrielkaszewski.UnlimitedFuel");
        harmony.PatchAll(typeof(Main).Assembly);
        Log("Loaded");
    }

    public override void UnLoad() {
        harmony?.UnpatchSelf();
    }
}

// Every fuel consumer (engines, APU, RCS, fuel dump) draws through FuelTank.RequestFuel.
// For the player's aircraft, report full delivery and drain nothing, so the fuel load
// (and weight) stays exactly as spawned. External tanks attached to the aircraft are children
// of the player actor too, so they are covered as well.
[HarmonyPatch(typeof(FuelTank), nameof(FuelTank.RequestFuel), typeof(double))]
internal static class UnlimitedFuelPatch {
    private static bool Prefix(FuelTank __instance, double deltaFuel, ref float __result) {
        var scene = FlightSceneManager.instance;
        var player = scene ? scene.playerActor : null;
        if (!player || !__instance.transform.IsChildOf(player.transform))
            return true;

        __instance._fuelDrainBuffer += Math.Abs(deltaFuel); // keeps the fuel-flow gauge reading real consumption
        __result = 1f;
        return false;
    }
}
