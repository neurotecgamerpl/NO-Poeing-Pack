using UnityEngine;

namespace PoeingPack;

public sealed class YalControlColumn : MonoBehaviour
{
    public Transform input;

    public Transform wheel;

    private void LateUpdate()
    {
        if (!input || !wheel)
            return;
        Vector3 localEulerAngles = input.localEulerAngles;
        base.transform.localRotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0f, localEulerAngles.x) * (10f / 19f), Vector3.right);
        wheel.localRotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0f, localEulerAngles.z) * (58f / 19f), Vector3.forward);
    }
}
