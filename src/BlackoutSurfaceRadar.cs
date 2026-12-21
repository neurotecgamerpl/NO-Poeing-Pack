using HarmonyLib;
using NuclearOption.Jobs;
using NuclearOption.Networking;
using UnityEngine;

namespace PoeingPack;

public sealed class BlackoutSurfaceRadar : MonoBehaviour
{
    internal static float RangeFor(Unit candidate)
    {
        if (candidate is Ship)
        {
            return 200000f;
        }
        if (candidate is GroundVehicle || candidate is Building)
        {
            return 50000f;
        }
        return 0f;
    }

    private static bool StockReturn(TargetDetector detector, Unit target)
    {
        BlackoutSurfaceRadar component;
        if (RangeFor(target) != 0f)
        {
            return !detector.TryGetComponent<BlackoutSurfaceRadar>(out component);
        }
        return true;
    }

    private static void Scan(Radar __instance, float ___powerRatio)
    {
        if (!__instance.TryGetComponent<BlackoutSurfaceRadar>(out var _) || !__instance.activated || !__instance.IsOperational() || __instance.IsJammed() || ___powerRatio <= 0.01f)
        {
            return;
        }
        Unit attachedUnit = __instance.GetAttachedUnit();
        if (!attachedUnit || !attachedUnit.NetworkHQ || !NetworkManagerNuclearOption.i.Server.Active)
        {
            return;
        }
        Vector3 position = __instance.GetScanPoint().position;
        foreach (FactionHQ allHQ in FactionRegistry.GetAllHQs())
        {
            if (!allHQ || allHQ == attachedUnit.NetworkHQ)
            {
                continue;
            }
            foreach (PersistentID factionUnit in allHQ.factionUnits)
            {
                if (UnitRegistry.TryGetUnit(factionUnit, out var unit) && !unit.disabled)
                {
                    float num = RangeFor(unit);
                    if (num != 0f && !__instance.detectedTargets.Contains(unit) && Visible(position, unit, num))
                    {
                        __instance.DetectTarget(unit);
                    }
                }
            }
        }
    }

    internal static bool Visible(Vector3 scan, Unit target, float range)
    {
        Vector3 position = target.transform.position;
        if ((position - scan).sqrMagnitude > range * range)
        {
            return false;
        }
        float value = (target.definition ? (target.definition.height * 0.45f) : 1f);
        Vector3 end = position + Vector3.up * Mathf.Clamp(value, 1f, 18f);
        if (Physics.Linecast(scan, end, out var hitInfo, PhysicsLayers.StaticsMask, QueryTriggerInteraction.Ignore))
        {
            return hitInfo.transform.IsChildOf(target.transform);
        }
        return true;
    }

    internal static void Install(Harmony patch)
    {
        patch.Patch(AccessTools.Method(typeof(DetectorManager), "RequestRadarCheck"), new HarmonyMethod(typeof(BlackoutSurfaceRadar), "StockReturn"));
        patch.Patch(AccessTools.Method(typeof(Radar), "RadarCheck"), null, new HarmonyMethod(typeof(BlackoutSurfaceRadar), "Scan"));
    }
}
