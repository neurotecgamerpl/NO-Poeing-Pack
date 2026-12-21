using UnityEngine;

namespace PoeingPack;

public sealed class EngineFuelReading : MonoBehaviour
{
    public float measuredFlow;

    public float sampledAt = float.NegativeInfinity;

    public float Flow
    {
        get
        {
            if (!(Time.timeSinceLevelLoad - sampledAt < 1.6f))
            {
                return 0f;
            }
            return measuredFlow;
        }
    }

    internal static void Record(Turbofan __instance, float fuelConsumption)
    {
        if (__instance.TryGetComponent<EngineFuelReading>(out var component))
        {
            float timeSinceLevelLoad = Time.timeSinceLevelLoad;
            float num = (float.IsNegativeInfinity(component.sampledAt) ? 1f : Mathf.Max(timeSinceLevelLoad - component.sampledAt, 1f));
            component.measuredFlow = (Plugin.Get<bool>(__instance, "hasFuel") ? (fuelConsumption / num) : 0f);
            component.sampledAt = timeSinceLevelLoad;
        }
    }
}
