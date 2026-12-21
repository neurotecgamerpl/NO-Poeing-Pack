using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

[DefaultExecutionOrder(90)]
public sealed class NoseGimbal : MonoBehaviour
{
    public Transform direction;

    public Transform frame;

    public Transform carrier;

    public Transform ball;

    public Laser laser;

    public Renderer beam;

    internal const float OpenSide = 90f;

    internal const float LipSide = 5f;

    internal const float GlassOffset = 0.414f;

    private static readonly FieldInfo Target = AccessTools.Field(typeof(Laser), "currentTargetTransform");

    private static readonly FieldInfo Hit = AccessTools.Field(typeof(Laser), "hitTransform");

    private static readonly FieldInfo HitPoint = AccessTools.Field(typeof(Laser), "hitOffset");

    private float lastStep = float.NegativeInfinity;

    internal void Pose(Vector3 worldDirection, float dt)
    {
        Vector3 vector = frame.InverseTransformDirection(worldDirection.normalized);
        float magnitude = new Vector2(vector.x, vector.y).magnitude;
        float num = Mathf.Atan2(magnitude, vector.z) * 57.29578f;
        float num2 = carrier.localEulerAngles.z;
        if (magnitude > 0.0001f)
        {
            float num3 = Mathf.Atan2(0f - vector.x, vector.y) * 57.29578f;
            float target = num3;
            if (num <= 5f && Mathf.Abs(Mathf.DeltaAngle(num2, num3 + 180f)) < Mathf.Abs(Mathf.DeltaAngle(num2, num3)))
            {
                target = num3 + 180f;
            }
            num2 = Mathf.MoveTowardsAngle(num2, target, 360f * dt);
        }
        carrier.localRotation = Quaternion.AngleAxis(num2, Vector3.forward);
        Vector3 vector2 = carrier.InverseTransformDirection(worldDirection);
        float value = Mathf.Atan2(0f - vector2.y, Mathf.Max(0f, vector2.z)) * 57.29578f;
        value = Mathf.Clamp(value, -90f, 5f);
        float current = Mathf.DeltaAngle(0f, ball.localEulerAngles.x);
        ball.localRotation = Quaternion.AngleAxis(Mathf.MoveTowards(current, value, 240f * dt), Vector3.right);
    }

    private void Step(Vector3 look)
    {
        if (lastStep != Time.fixedTime)
        {
            lastStep = Time.fixedTime;
            Pose(look, Time.fixedDeltaTime);
        }
    }

    internal static bool CanShowBeam(bool requested, Laser emitter)
    {
        if (!emitter.TryGetComponent<NoseGimbal>(out var component))
        {
            return requested;
        }
        component.Step(component.direction.forward);
        if (requested && Vector3.Dot(component.IdlePoint() - component.frame.position, component.frame.forward) >= -0.01f)
        {
            return Vector3.Dot(component.ball.forward, component.direction.forward) > 0.99999f;
        }
        return false;
    }

    private Vector3 IdlePoint()
    {
        Transform transform = (Transform)Target.GetValue(laser);
        Unit target = laser.GetTarget();
        if (!transform || !target || !laser.attachedUnit)
        {
            return frame.position + frame.forward * 20000f;
        }
        FactionHQ networkHQ = laser.attachedUnit.NetworkHQ;
        if ((bool)networkHQ && !networkHQ.IsTargetBeingTracked(target) && networkHQ.TryGetKnownPosition(target, out var knownPosition))
        {
            return knownPosition.ToLocalPosition();
        }
        return transform.position;
    }

    private void FixedUpdate()
    {
        if (!laser.enabled)
        {
            Step(IdlePoint() - frame.position);
        }
    }

    private void LateUpdate()
    {
        if (beam.enabled)
        {
            Vector3 vector = ball.TransformPoint(Vector3.forward * 0.414f);
            Transform transform = (Transform)Hit.GetValue(laser);
            Vector3 vector2 = (transform ? transform.TransformPoint((Vector3)HitPoint.GetValue(laser)) : IdlePoint());
            Vector3 localScale = beam.transform.localScale;
            localScale.z = Mathf.Max(0f, Vector3.Dot(vector2 - vector, ball.forward));
            beam.transform.SetPositionAndRotation(vector, ball.rotation);
            beam.transform.localScale = localScale;
        }
    }
}
