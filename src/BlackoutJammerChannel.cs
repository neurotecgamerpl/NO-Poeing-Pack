using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class BlackoutJammerChannel : MonoBehaviour
{
    private Unit last;

    private float next;

    private static void FastTick(JammingPod __instance, ref float ___lastJammingTick)
    {
        if (__instance.GetTarget() is Missile missile && __instance.TryGetComponent<BlackoutJammerChannel>(out var component))
        {
            float timeSinceLevelLoad = Time.timeSinceLevelLoad;
            if (!(missile == component.last) || !(timeSinceLevelLoad < component.next))
            {
                component.last = missile;
                component.next = timeSinceLevelLoad + 0.06f;
                ___lastJammingTick = timeSinceLevelLoad - 0.21f;
            }
        }
    }

    private static void Pulse(Unit __instance, Unit.JamEventArgs args)
    {
        if (__instance is Missile { LocalSim: not false, disabled: false } missile && !(args.jamAmount <= 0f) && args.jammingUnit is Aircraft aircraft && !(aircraft.definition != Eagle.Plane))
        {
            if (!missile.TryGetComponent<BlackoutInterference>(out var component))
            {
                component = missile.gameObject.AddComponent<BlackoutInterference>();
            }
            component.Refresh(missile);
        }
    }

    internal static void Install(Harmony patch)
    {
        patch.Patch(AccessTools.Method(typeof(JammingPod), "FixedUpdate"), new HarmonyMethod(typeof(BlackoutJammerChannel), "FastTick"));
        HarmonyMethod harmonyMethod = new HarmonyMethod(typeof(BlackoutJammerChannel), "Pulse");
        patch.Patch(AccessTools.Method(typeof(Unit), "Jam"), harmonyMethod);
        patch.Patch(AccessTools.Method(typeof(Unit), "UserCode_RpcJam_569024588"), null, harmonyMethod);
        patch.Patch(AccessTools.Method(typeof(Missile), "Steering"), null, new HarmonyMethod(typeof(BlackoutInterference), "Distort"));
    }
}
