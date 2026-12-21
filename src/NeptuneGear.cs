using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class NeptuneGear : MonoBehaviour
{
    public LandingGear gear;

    public Transform leg;

    public Transform bogie;

    public Transform wheel;

    public Transform[] doors;

    public Vector3[] doorAxes;

    public Vector3[] doorPositions;

    public Vector3 doorTravel;

    public Quaternion[] doorRest;

    public Vector3 axleRest;

    public Transform jackBase;

    public Transform jackEnd;

    public Transform jackRod;

    public Quaternion legRest;

    public bool nose;

    public int side;

    private static readonly FieldInfo Fold = AccessTools.Field(typeof(LandingGear), "foldAmount");

    private static readonly FieldInfo Compression = AccessTools.Field(typeof(LandingGear), "compressionDistance");

    private static readonly FieldInfo Steering = AccessTools.Field(typeof(LandingGear), "steeringAngle");

    private static readonly FieldInfo Speed = AccessTools.Field(typeof(LandingGear), "wheelSpeed");

    internal static void Fit(Aircraft ac, LandingGear native, Model shell, Model fittings, Model gearPaint, Dictionary<string, AeroPart> parts)
    {
        Transform transform = ac.transform;
        bool flag = native.name.Contains("_F");
        int num = ((!native.name.Contains("_L")) ? 1 : (-1));
        string text = (flag ? "N" : ((num < 0) ? "L" : "R"));
        float x = (flag ? 0f : (3.005f * (float)num));
        Vector3 vector = new Vector3(x, flag ? (-3.495f) : (-3.508f), flag ? 12.945f : (-2.45f));
        Vector3 vector2 = new Vector3(x, flag ? (-1.2f) : (-1.17f), flag ? 13.07f : (-2.45f));
        Transform obj = Plugin.Get<Transform>(native, "gearHinge");
        Transform[] array = Plugin.Get<Transform[]>(native, "wheels");
        Vector3 vector3 = array.Aggregate(Vector3.zero, (Vector3 sum, Transform w) => sum + w.position) / array.Length;
        obj.position += transform.TransformPoint(vector) - vector3;
        float num2 = (flag ? 0.37f : 0.51f);
        (Plugin.Get<Transform>(native, "castPoint") ?? Plugin.Get<GameObject>(native, "bumpStop").transform).position = transform.TransformPoint(vector + Vector3.up * (Plugin.Get<float>(native, "suspensionTravel") - num2));
        Plugin.Set(native, "wheelRadius", num2);
        Plugin.Set(native, "rollingResistance", Plugin.Get<float>(native, "rollingResistance") * 0.92f);
        if (flag)
        {
            Plugin.Set(native, "steering", true);
            Plugin.Set(native, "steeringLock", 52f);
            Plugin.Set(native, "steeringSpeed", 72f);
        }
        Transform parent = Plugin.Get<AeroPart>(native, "attachedPart").transform;
        Transform transform2 = Neptune.Pivot(transform, parent, "P-5 landing gear " + text, vector2);
        NeptuneGear neptuneGear = transform2.gameObject.AddComponent<NeptuneGear>();
        neptuneGear.gear = native;
        neptuneGear.nose = flag;
        neptuneGear.side = num;
        neptuneGear.leg = Neptune.Pivot(transform, transform2, "trunnion " + text, vector2);
        neptuneGear.legRest = neptuneGear.leg.localRotation;
        fittings.Install("barrel " + text, transform, neptuneGear.leg, "upper strut " + text);
        neptuneGear.bogie = Neptune.Pivot(transform, neptuneGear.leg, "sliding axle " + text, new Vector3(x, vector.y, vector2.z));
        neptuneGear.axleRest = neptuneGear.bogie.localPosition;
        fittings.Install("fork " + text, transform, neptuneGear.bogie, "piston and axle fork " + text);
        neptuneGear.wheel = Neptune.Pivot(transform, neptuneGear.bogie, "wheel axle " + text, vector);
        shell.Install("$wheels" + text, transform, neptuneGear.wheel, "wheels " + text);
        Transform transform3 = parts[flag ? "cockpit" : ("gearbay_" + text)].transform;
        fittings.Install("well " + text, transform, transform3, "wheel well " + text);
        neptuneGear.doors = new Transform[flag ? 2 : 3];
        neptuneGear.doorAxes = new Vector3[neptuneGear.doors.Length];
        neptuneGear.doorPositions = new Vector3[neptuneGear.doors.Length];
        neptuneGear.doorRest = new Quaternion[neptuneGear.doors.Length];
        neptuneGear.doorTravel = transform3.InverseTransformVector(transform.TransformVector(Vector3.back * 0.017f));
        if (flag)
        {
            for (int num3 = 0; num3 < 2; num3++)
            {
                string text2 = text + num3;
                Vector3 station = new Vector3((num3 == 0) ? (-0.575f) : 0.575f, (num3 == 0) ? (-1.704329f) : (-1.700671f), 13.89f);
                Transform transform4 = Neptune.Pivot(transform, transform3, "P-5 nose door " + text2, station);
                neptuneGear.SetLeaf(num3, transform4, new Vector3(0f, (num3 == 0) ? 0.2108592f : 0.2089734f, 1f));
                gearPaint.Install("$door " + text2, transform, transform4, "nose door " + text2);
                fittings.Install("door back " + text2, transform, transform4, "nose door inner face " + text2);
            }
        }
        else
        {
            gearPaint.Install("$fixed surround " + text, transform, transform3, "open wheel well surround " + text);
            fittings.Install("hub " + text, transform, neptuneGear.wheel, "outboard wheel hubcap " + text);
            Quaternion rotation = Quaternion.AngleAxis((float)(-num) * 79f, Vector3.forward);
            Vector3 station2 = vector2 + Quaternion.Inverse(rotation) * (new Vector3((float)num * 2.025f, -1.5180744f, -2.45f) - vector2);
            Transform transform5 = Neptune.Pivot(transform, neptuneGear.leg, "fixed strut cover " + text, vector2);
            Transform leaf = Neptune.Pivot(transform, transform5, "hinged strut cover " + text, station2);
            Transform leaf2 = Neptune.Pivot(transform, transform3, "wing door " + text, new Vector3((float)num * 3.46f, -1.201304f, -2.45f));
            neptuneGear.SetLeaf(0, leaf, new Vector3((float)num * 0.08965344f, -0.01742686f, 0.9958205f));
            neptuneGear.SetLeaf(1, transform5, Vector3.forward);
            neptuneGear.SetLeaf(2, leaf2, new Vector3(0f, -0.106f, 1f));
            for (int num4 = 0; num4 < 3; num4++)
            {
                string text3 = text + num4;
                gearPaint.Install("$strut cover " + text3, transform, neptuneGear.doors[num4], "strut fairing " + text3);
                fittings.Install("cover back " + text3, transform, neptuneGear.doors[num4], "inner fairing " + text3);
            }
            fittings.Install("trunnion blocks " + text, transform, transform2, "trunnion bearings " + text);
            fittings.Install("door brackets " + text, transform, transform5, "door mounting brackets " + text);
            Vector3 station3 = new Vector3((float)num * 2.13f, -1.08f, -2.12f);
            Vector3 station4 = vector2 + new Vector3(0f, -0.67f, 0.33f);
            neptuneGear.jackBase = Neptune.Pivot(transform, transform2, "retraction jack " + text, station3);
            neptuneGear.jackEnd = Neptune.Pivot(transform, neptuneGear.leg, "strut lug " + text, station4);
            neptuneGear.jackRod = Neptune.Pivot(transform, neptuneGear.jackEnd, "piston rod " + text, station4);
            fittings.Install("gear jack barrel", neptuneGear.jackBase, neptuneGear.jackBase, "jack cylinder " + text);
            fittings.Install("gear jack rod", neptuneGear.jackRod, neptuneGear.jackRod, "jack piston " + text);
        }
        neptuneGear.Pose(0f, 0f, 0f);
    }

    private void SetLeaf(int i, Transform leaf, Vector3 axis)
    {
        doors[i] = leaf;
        doorAxes[i] = axis.normalized;
        doorRest[i] = leaf.localRotation;
        doorPositions[i] = leaf.localPosition;
    }

    private void OnEnable()
    {
        if ((bool)gear)
        {
            gear.onGearBreak += GearLost;
        }
    }

    private void OnDisable()
    {
        if ((bool)gear)
        {
            gear.onGearBreak -= GearLost;
        }
    }

    private void GearLost(LandingGear lost)
    {
        leg.SetParent(Plugin.Get<Transform>(lost, "gearHinge"), worldPositionStays: true);
        base.enabled = false;
    }

    private static float Phase(float f, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, f));
    }

    internal void Pose(float f, float suspension, float steering)
    {
        float num = (nose ? Phase(f, 0.07f, 0.88f) : Phase(f, 0f, 1f));
        float t = Phase(f, 0.025f, 0.49f);
        if (nose)
        {
            float num2 = 1f - Phase(f, 0.48f, 0.99f);
            for (int i = 0; i < 2; i++)
            {
                doors[i].localRotation = doorRest[i] * Quaternion.AngleAxis(((i == 0) ? (-92f) : 92f) * num2, doorAxes[i]);
                doors[i].localPosition = doorPositions[i] + doorTravel * Mathf.Sin(MathF.PI * num2);
            }
        }
        else
        {
            doors[0].localRotation = doorRest[0] * Quaternion.AngleAxis((float)side * 44f * (1f - num), doorAxes[0]);
            doors[2].localRotation = doorRest[2] * Quaternion.AngleAxis((float)side * 82f * (1f - num), doorAxes[2]);
        }
        Vector3 axis = (nose ? Vector3.left : (-side * Vector3.forward));
        leg.localRotation = legRest * Quaternion.AngleAxis(num * (nose ? 99f : 79f), axis);
        float num3 = Mathf.Lerp(Mathf.Clamp(suspension, 0f, 0.68f), nose ? 0.52f : 0.23f, t);
        bogie.localPosition = axleRest + Vector3.up * num3;
        bogie.localRotation = Quaternion.AngleAxis(nose ? (steering * (1f - Phase(f, 0f, 0.07f))) : 0f, Vector3.up);
        if (!nose)
        {
            Vector3 vector = jackEnd.position - jackBase.position;
            if (vector.sqrMagnitude > 1E-05f)
            {
                jackBase.rotation = Quaternion.LookRotation(vector, base.transform.up);
                jackRod.rotation = Quaternion.LookRotation(-vector, base.transform.up);
                float magnitude = vector.magnitude;
                jackBase.localScale = new Vector3(1f, 1f, Mathf.Min(0.52f, magnitude * 0.79f) / 0.52f);
                jackRod.localScale = new Vector3(1f, 1f, Mathf.Min(0.71f, magnitude * 0.71f) / 0.71f);
            }
        }
    }

    private void LateUpdate()
    {
        if ((bool)gear)
        {
            Pose((float)Fold.GetValue(gear), (float)Compression.GetValue(gear), (float)Steering.GetValue(gear));
            wheel.Rotate(Vector3.right, (float)Speed.GetValue(gear) * 57.29578f * Time.deltaTime / (nose ? 0.37f : 0.51f), Space.Self);
        }
    }
}
