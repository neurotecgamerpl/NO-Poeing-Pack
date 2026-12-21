using UnityEngine;

namespace PoeingPack;

public sealed class BlackoutInterference : MonoBehaviour
{
    private float until;

    private float start;

    private float phase;

    internal void Refresh(Missile missile)
    {
        float timeSinceLevelLoad = Time.timeSinceLevelLoad;
        if (until <= timeSinceLevelLoad)
        {
            start = timeSinceLevelLoad;
            phase = (float)(missile.persistentID.Id % 17) * 0.37f;
        }
        until = timeSinceLevelLoad + 0.34f;
    }

    internal static void Distort(Missile __instance, ref Vector3 ___inputs)
    {
        if (__instance.LocalSim && __instance.TryGetComponent<BlackoutInterference>(out var component))
        {
            float timeSinceLevelLoad = Time.timeSinceLevelLoad;
            if (!(timeSinceLevelLoad >= component.until))
            {
                float num = timeSinceLevelLoad - component.start;
                float num2 = component.phase + num * 11f;
                float t = Mathf.Clamp01((component.until - timeSinceLevelLoad) / 0.09f);
                Vector3 b = ((num % 0.9f < 0.25f) ? Vector3.zero : new Vector3(0.84f * Mathf.Sin(num2), 0.91f * Mathf.Sin(num2 * 0.73f + 0.6f), 0.52f * Mathf.Cos(num2)));
                ___inputs = Vector3.Lerp(___inputs, b, t);
            }
        }
    }
}
