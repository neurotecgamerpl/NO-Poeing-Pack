using UnityEngine;

namespace PoeingPack;

public sealed class TransportRudder : MonoBehaviour
{
    public Aircraft aircraft;

    public Quaternion rest;

    private static readonly Vector3 Axis = new Vector3(0f, 1f, -0.55f).normalized;

    private float angle;

    private void LateUpdate()
    {
        if ((bool)aircraft && aircraft.GetInputs() != null)
        {
            angle = Mathf.MoveTowards(angle, -22f * aircraft.GetInputs().yaw, Time.deltaTime * 65f);
            base.transform.localRotation = rest * Quaternion.AngleAxis(angle, Axis);
        }
    }
}
