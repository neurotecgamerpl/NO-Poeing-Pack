using UnityEngine;

namespace PoeingPack;

public sealed class MovingSurface : MonoBehaviour
{
    public Transform driver;

    public Quaternion neutral;

    public float handedness;

    public void LateUpdate()
    {
        if ((bool)driver)
        {
            float angle = Mathf.DeltaAngle(0f, (Quaternion.Inverse(neutral) * driver.localRotation).eulerAngles.x) * handedness;
            base.transform.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
        }
    }
}
