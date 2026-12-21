using UnityEngine;

namespace PoeingPack;

public sealed class FanRotor : MonoBehaviour
{
    public Turbofan engine;

    private void Update()
    {
        if ((bool)engine)
        {
            Advance(Time.deltaTime);
        }
    }

    private void Advance(float seconds)
    {
        float rPM = engine.GetRPM();
        if (rPM > 0f)
        {
            base.transform.Rotate(Vector3.forward, rPM * 6f * seconds, Space.Self);
        }
    }
}
