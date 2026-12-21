using System;
using System.Reflection;
using HarmonyLib;

namespace PoeingPack;

internal static class HudCleanup
{
    private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public |
                                          BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static FieldInfo chargeEvent;
    private static MethodInfo hudCallback;
    private static bool reportedFailure;

    internal static void Install(Harmony harmony)
    {
        try
        {
            var disabled = typeof(Aircraft).GetMethod(nameof(Aircraft.UnitDisabled), Declared,
                null, new[] { typeof(bool), typeof(bool) }, null);
            chargeEvent = typeof(PowerSupply).GetField(nameof(PowerSupply.onChargeChanged), Declared);
            hudCallback = typeof(WeaponCMStatus).GetMethod("OnChargeChanged", Declared,
                null, new[] { typeof(object) }, null);
            if (disabled?.ReturnType != typeof(void) || chargeEvent?.FieldType != typeof(Action<PowerSupply>) ||
                hudCallback?.ReturnType != typeof(void))
            {
                Plugin.Log.LogWarning("HUD cleanup skipped. The game uses an unsupported HUD or aircraft API.");
                return;
            }

            harmony.Patch(disabled, prefix: new HarmonyMethod(typeof(HudCleanup), nameof(BeforeDisable)));
            Plugin.Log.LogInfo("HUD cleanup active for P-5, E-9 and YAL-1.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not install HUD cleanup. " + ex);
        }
    }

    // The second argument is newState. A void prefix always leaves teardown to the game.
    private static void BeforeDisable(Aircraft __instance, bool __1)
    {
        if (!__1 || !__instance) return;
        try
        {
            var definition = __instance.definition;
            if (!definition) return;
            string key = definition.jsonKey;
            if (key != Neptune.Key && key != Eagle.Key && key != Plugin.PlaneKey) return;

            var source = __instance.GetPowerSupply();
            if (!source) return;
            int removed = DetachHud(source);
            if (removed > 0) Plugin.Log.LogDebug($"HUD cleanup {key} detached={removed}");
        }
        catch (Exception ex)
        {
            if (reportedFailure) return;
            reportedFailure = true;
            Plugin.Log.LogError("HUD cleanup failed. " + ex);
        }
    }

    private static int DetachHud(PowerSupply source)
    {
        var callbacks = (Action<PowerSupply>)chargeEvent.GetValue(source);
        if (callbacks == null) return 0;
        int removed = 0;
        // A destroyed Unity panel can still be a delegate target. Match its CLR type and
        // method, then unsubscribe every copy without replacing other listeners.
        foreach (Delegate callback in callbacks.GetInvocationList())
        {
            if (callback.Target is not WeaponCMStatus || callback.Method != hudCallback) continue;
            source.onChargeChanged -= (Action<PowerSupply>)callback;
            removed++;
        }
        return removed;
    }
}
