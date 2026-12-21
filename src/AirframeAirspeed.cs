using System.Collections.Generic;
using UnityEngine;

namespace PoeingPack;

[DefaultExecutionOrder(9000)]
public sealed class AirframeAirspeed : MonoBehaviour
{
    internal const float BlackoutLimit = 280.55557f;

    internal const float MakoLimit = 252.07777f;

    internal const float YalLimit = 270f;

    public float maxMach;

    public Aircraft aircraft;

    private readonly HashSet<Rigidbody> corrected = new HashSet<Rigidbody>();

    internal float LimitAt(float altitude)
    {
        float maxSpeed = aircraft.definition.aircraftParameters.maxSpeed;
        if (!(maxMach > 0f))
        {
            return maxSpeed;
        }
        return Mathf.Min(maxSpeed, maxMach * LevelInfo.GetSpeedOfSound(altitude));
    }

    private void FixedUpdate()
    {
        if (!aircraft || !aircraft.LocalSim || aircraft.disabled || !aircraft.rb || aircraft.rb.isKinematic)
        {
            return;
        }
        Vector3 vector = aircraft.rb.linearVelocity - aircraft.GetWindVelocity();
        float magnitude = vector.magnitude;
        float num = LimitAt(aircraft.GlobalPosition().y);
        float num2 = num - 8f;
        if (magnitude <= num2)
        {
            return;
        }
        float num3 = 0.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num2, num, magnitude));
        float num4 = Mathf.Max(magnitude - num, Mathf.Min(magnitude - num2, num3 * Time.fixedDeltaTime));
        Vector3 vector2 = vector * (num4 / magnitude);
        corrected.Clear();
        aircraft.rb.linearVelocity -= vector2;
        corrected.Add(aircraft.rb);
        foreach (UnitPart item in aircraft.partLookup)
        {
            if ((bool)item && !item.IsDetached() && (bool)item.rb && !item.rb.isKinematic && corrected.Add(item.rb))
            {
                item.rb.linearVelocity -= vector2;
            }
        }
    }
}
