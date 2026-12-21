using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class TransportGear : MonoBehaviour
{
    public LandingGear gear;

    public Transform leg;

    public Transform bogie;

    public Transform leftDoor;

    public Transform rightDoor;

    public Renderer upperRenderer;

    public Renderer legRenderer;

    public Vector3 axis;

    public Vector3 translation;

    public Vector3 home;

    public bool nose;

    private static readonly FieldInfo Fold = AccessTools.Field(typeof(LandingGear), "foldAmount");

    public Aircraft aircraft;

    public Transform contactOrigin;

    public float travel;

    private static readonly FieldInfo Compression = AccessTools.Field(typeof(LandingGear), "compressionDistance");

    private static readonly FieldInfo Steering = AccessTools.Field(typeof(LandingGear), "steeringAngle");

    private float last = -2f;

    private float previousDoor = -1f;

    private float phaseStart;

    private LandingGear.GearState phase = LandingGear.GearState.LockedExtended;

    private void Awake()
    {
        if ((bool)aircraft)
        {
            aircraft.onSetGear += OnGear;
        }
        if ((bool)gear)
        {
            gear.onGearBreak += Break;
        }
    }

    private void Break(LandingGear lost)
    {
        if ((bool)leg)
        {
            leg.SetParent(Plugin.Get<Transform>(lost, "gearHinge"), worldPositionStays: true);
            leg = null;
            base.enabled = false;
            if ((bool)aircraft)
            {
                aircraft.onSetGear -= OnGear;
            }
        }
    }

    private void OnDestroy()
    {
        if ((bool)aircraft)
        {
            aircraft.onSetGear -= OnGear;
        }
        if ((bool)gear)
        {
            gear.onGearBreak -= Break;
        }
    }

    private void OnGear(Aircraft.OnSetGear e)
    {
        phase = e.gearState;
        phaseStart = Time.time;
        base.enabled = phase != LandingGear.GearState.LockedRetracted;
        if (phase == LandingGear.GearState.LockedExtended)
        {
            Pose(0f);
            Doors(1f);
        }
        if (phase == LandingGear.GearState.LockedRetracted)
        {
            Pose(1f);
            Doors(0f);
        }
    }

    private static Vector3 FromModel(float x, float along, float up)
    {
        return new Vector3(x, up - 3.9f, along + 5.33f) * 0.9847095f;
    }

    private static Transform Pivot(Transform parent, Transform ac, string name, Vector3 point)
    {
        Transform obj = new GameObject(name).transform;
        obj.SetParent(parent, worldPositionStays: false);
        obj.SetPositionAndRotation(ac.TransformPoint(point), ac.rotation);
        return obj;
    }

    internal static void Install(Aircraft ac, Model shape, AeroPart forwardBody)
    {
        LandingGear[] componentsInChildren = ac.GetComponentsInChildren<LandingGear>(includeInactive: true);
        foreach (LandingGear landingGear in componentsInChildren)
        {
            bool num = landingGear.name.EndsWith("_F");
            int num2 = ((!landingGear.name.EndsWith("_L")) ? 1 : (-1));
            Transform transform = Plugin.Get<Transform>(landingGear, "gearHinge");
            if (!num)
            {
                Transform parent = transform.parent;
                LandingGear componentInChildren = Object.Instantiate(parent.gameObject, parent.parent, worldPositionStays: false).GetComponentInChildren<LandingGear>(includeInactive: true);
                Setup(ac, shape, componentInChildren, (num2 < 0) ? "BL" : "BR", (num2 < 0) ? (-1.85f) : 1.75f, (num2 < 0) ? (-5.8f) : (-5.25f), 0.14f, 0.95f, 1.35f, Vector3.right);
            }
            if (num)
            {
                Setup(ac, shape, landingGear, "N", 0f, 21.92f, 0.22f, 0.85f, 1.5f, Vector3.left, forwardBody);
            }
            else
            {
                Setup(ac, shape, landingGear, (num2 < 0) ? "WL" : "WR", (num2 < 0) ? (-5.3f) : 5.22f, (num2 < 0) ? (-2.58f) : (-2.02f), 0.85f, 1.1f, 1.64f, -num2 * Vector3.forward);
            }
        }
    }

    private static void Setup(Aircraft ac, Model shape, LandingGear native, string id, float x, float along, float doorY, float half, float pivotY, Vector3 foldAxis, AeroPart doorOwner = null)
    {
        Transform transform = ac.transform;
        bool flag = id == "N";
        bool flag2 = id[0] == 'W';
        Transform obj = Plugin.Get<Transform>(native, "gearHinge");
        Transform[] array = Plugin.Get<Transform[]>(native, "wheels");
        Vector3 vector = array.Aggregate(Vector3.zero, (Vector3 a, Transform w) => a + w.position) / array.Length;
        Vector3 vector2 = FromModel(x, along, flag ? (-1.42f) : ((x < 0f) ? (-1.33f) : (-1.41f)));
        obj.position += transform.TransformPoint(vector2) - vector;
        Transform transform2 = Plugin.Get<Transform>(native, "castPoint") ?? Plugin.Get<GameObject>(native, "bumpStop").transform;
        float num = 0.585f;
        transform2.position = transform.TransformPoint(vector2 + Vector3.up * (Plugin.Get<float>(native, "suspensionTravel") - num));
        Plugin.Set(native, "wheelRadius", num);
        Plugin.Set(native, "foldSpeed", Mathf.Abs(Plugin.Get<float>(native, "foldDegrees")) / 3.3f);
        if (!flag)
        {
            Plugin.Set(native, "springRate", Plugin.Get<float>(native, "springRate") * 0.5f);
            Plugin.Set(native, "dampingRate", Plugin.Get<float>(native, "dampingRate") * 0.5f);
            Plugin.Set(native, "extendedDrag", Plugin.Get<float>(native, "extendedDrag") * 0.5f);
        }
        AeroPart aeroPart = Plugin.Get<AeroPart>(native, "attachedPart");
        TransportGear transportGear = Pivot(aeroPart.transform, transform, "YAL-1 gear " + id, Vector3.zero).gameObject.AddComponent<TransportGear>();
        transportGear.aircraft = ac;
        transportGear.gear = native;
        transportGear.contactOrigin = transform2;
        transportGear.travel = Plugin.Get<float>(native, "suspensionTravel");
        transportGear.axis = foldAxis;
        transportGear.nose = flag;
        transportGear.leg = Pivot(transportGear.transform, transform, "truck hinge", FromModel(x, along, pivotY));
        transportGear.home = transportGear.leg.localPosition;
        transportGear.translation = Vector3.up * (flag2 ? 0.88f : 1.04f);
        transportGear.bogie = Pivot(transportGear.leg, transform, "oleo piston", FromModel(x, along, pivotY));
        transportGear.upperRenderer = shape.Install("$strut" + id, transform, transportGear.leg, "upper strut " + id);
        transportGear.legRenderer = shape.Install("$gear" + id, transform, transportGear.bogie, "truck " + id);
        float num2 = ((!flag2) ? x : ((x < 0f) ? (-4.49f) : 4.46f));
        float along2 = (flag ? 22.58f : (along - (flag2 ? 0f : 0.38f)));
        half = (flag2 ? 1.47f : (flag ? 0.85f : 0.94f));
        doorY = (flag2 ? 1.05f : (flag ? 0.6f : 0.18f));
        AeroPart aeroPart2 = (doorOwner ? doorOwner : aeroPart);
        Transform parent = (doorOwner ? Pivot(aeroPart2.transform, transform, "YAL-1 nose bay hinges", Vector3.zero) : transportGear.transform);
        transportGear.leftDoor = Pivot(parent, transform, "left bay hinge", FromModel(num2 - half, along2, doorY));
        transportGear.rightDoor = Pivot(parent, transform, "right bay hinge", FromModel(num2 + half, along2, doorY));
        shape.BindDamage(aeroPart2, "$door" + id + "l", transform, shape.Install("$door" + id + "l", transform, transportGear.leftDoor, "bay door"));
        shape.BindDamage(aeroPart2, "$door" + id + "r", transform, shape.Install("$door" + id + "r", transform, transportGear.rightDoor, "bay door"));
        transportGear.Pose(0f);
        transportGear.Doors(1f);
    }

    public void Pose(float fraction)
    {
        if (!leg)
        {
            return;
        }
        float num = Mathf.Clamp01(fraction);
        if (num != last)
        {
            last = num;
            float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.025f, 0.97f, num));
            leg.localPosition = home + translation * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.96f, num));
            leg.localRotation = Quaternion.AngleAxis(94f * num2, axis);
            Renderer renderer = upperRenderer;
            bool flag = (legRenderer.enabled = num < 0.999f);
            bool flag3 = flag;
            renderer.enabled = flag3;
        }
        float a = (gear ? Mathf.Clamp((float)Compression.GetValue(gear), 0f, 0.87f) : 0f);
        if ((bool)aircraft && aircraft.remoteSim && aircraft.NetId != 0 && num < 0.02f && aircraft.radarAlt < 14f && (bool)contactOrigin)
        {
            int layerMask = ~((int)PhysicsLayers.ExclusionZonesMask | (int)PhysicsLayers.IgnoreCollisionsMask);
            if (Physics.Raycast(contactOrigin.position, -contactOrigin.up, out var hitInfo, travel, layerMask, QueryTriggerInteraction.Ignore))
            {
                a = Mathf.Clamp(travel - hitInfo.distance, 0f, 0.87f);
            }
        }
        float num3 = Mathf.Lerp(a, 0.4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.42f, num)));
        bogie.localPosition = Vector3.up * num3;
        float angle = ((nose && (bool)gear) ? ((float)Steering.GetValue(gear) * (1f - num)) : 0f);
        bogie.localRotation = Quaternion.AngleAxis(angle, Vector3.up);
    }

    private void Doors(float open)
    {
        open = Mathf.Clamp01(open);
        if (open != previousDoor)
        {
            previousDoor = open;
            float num = Mathf.SmoothStep(0f, 1f, open);
            leftDoor.localRotation = Quaternion.AngleAxis(-82f * num, Vector3.forward);
            rightDoor.localRotation = Quaternion.AngleAxis(82f * num, Vector3.forward);
        }
    }

    private void LateUpdate()
    {
        if ((bool)gear)
        {
            Pose((float)Fold.GetValue(gear));
            float value = Time.time - phaseStart;
            switch (phase)
            {
                case LandingGear.GearState.Retracting:
                    Doors(1f - Mathf.InverseLerp(3.3f, 4.27f, value));
                    break;
                case LandingGear.GearState.Extending:
                    Doors(Mathf.InverseLerp(0f, 0.94f, value));
                    break;
            }
        }
    }
}
