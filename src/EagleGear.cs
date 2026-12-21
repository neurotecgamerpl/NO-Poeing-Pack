using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

public sealed class EagleGear : MonoBehaviour
{
    public LandingGear gear;

    public Transform leg;

    public Transform bogie;

    public Transform[] wheels;

    public Transform[] doors;

    public Quaternion legRest;

    public Quaternion[] doorRest;

    public Vector3 bogieRest;

    public Transform oleo;

    public Transform upperStay;

    public Transform lowerStay;

    public Transform fairingBrackets;

    public Transform strut;

    public Transform[] plates;

    public Vector3[] plateCenters;

    public Vector3[] plateOffsets;

    public Quaternion[] plateAngles;

    public Vector3 upperPin;

    public Vector3 knee;

    public Vector3 lowerPin;

    public Vector3[] doorAxes;

    public Quaternion upperRest;

    public Quaternion lowerRest;

    public int side;

    public bool nose;

    private float visibleFold;

    private bool initialized;

    private static readonly FieldInfo Fold = AccessTools.Field(typeof(LandingGear), "foldAmount");

    private static readonly FieldInfo Compression = AccessTools.Field(typeof(LandingGear), "compressionDistance");

    private static readonly FieldInfo Steering = AccessTools.Field(typeof(LandingGear), "steeringAngle");

    private static readonly FieldInfo Speed = AccessTools.Field(typeof(LandingGear), "wheelSpeed");

    internal static EagleGear Fit(Aircraft ac, Model model, LandingGear native, Dictionary<string, AeroPart> parts)
    {
        Transform transform = ac.transform;
        bool flag = native.name.EndsWith("_F");
        int num = ((!native.name.EndsWith("_L")) ? 1 : (-1));
        string text = (flag ? "_N" : ((num < 0) ? "_L" : "_R"));
        float x = (flag ? 0f : ((float)num * 3.4f));
        float z = (flag ? 16f : (-1.02f));
        Vector3 vector = new Vector3(x, flag ? (-2.8f) : (-2.7f), z);
        Vector3 vector2 = (flag ? new Vector3(0f, -1.23f, 15.81f) : new Vector3((float)num * 3.3f, -0.985f, z));
        AeroPart aeroPart = parts[flag ? "fuselage_FF" : ("wingroot" + text)];
        Plugin.Set(native, "attachedPart", aeroPart);
        Transform transform2 = Plugin.Get<Transform>(native, "gearHinge");
        Transform transform3 = new GameObject("gear rest bearing").transform;
        transform3.SetParent(aeroPart.transform, worldPositionStays: false);
        transform3.SetPositionAndRotation(transform2.position, transform2.rotation);
        transform2.SetParent(transform3, worldPositionStays: true);
        Transform[] array = Plugin.Get<Transform[]>(native, "wheels");
        transform2.position += transform.TransformPoint(vector) - array.Aggregate(Vector3.zero, (Vector3 a, Transform w) => a + w.position) / array.Length;
        Transform obj = Plugin.Get<Transform>(native, "castPoint") ?? Plugin.Get<GameObject>(native, "bumpStop").transform;
        float num2 = (flag ? 0.386f : 0.518f);
        obj.position = transform.TransformPoint(vector + Vector3.up * (Plugin.Get<float>(native, "suspensionTravel") - num2));
        Plugin.Set(native, "wheelRadius", num2);
        Plugin.Set(native, "foldSpeed", Mathf.Abs(Plugin.Get<float>(native, "foldDegrees")) / 4f);
        string[] array2 = new string[3] { "springRate", "dampingRate", "mass" };
        foreach (string text2 in array2)
        {
            Plugin.Set(native, text2, Plugin.Get<float>(native, text2) * 0.48f);
        }
        Transform transform4 = Neptune.Pivot(transform, aeroPart.transform, "E-9 landing gear" + text, vector2);
        EagleGear eagleGear = transform4.gameObject.AddComponent<EagleGear>();
        eagleGear.gear = native;
        eagleGear.side = num;
        eagleGear.nose = flag;
        eagleGear.leg = Neptune.Pivot(transform, transform4, "trunnion", vector2);
        eagleGear.legRest = eagleGear.leg.localRotation;
        eagleGear.strut = (flag ? eagleGear.leg : Neptune.Pivot(transform, eagleGear.leg, "upper strut bearing", vector2));
        model.Install("gear" + text, transform, eagleGear.strut, "original gear strut" + text);
        eagleGear.bogie = Neptune.Pivot(transform, eagleGear.leg, "wheel carriage", vector);
        eagleGear.bogieRest = eagleGear.bogie.localPosition;
        if (flag)
        {
            model.Install("noseWellAft", transform, aeroPart.transform, "nose bay aft casing");
            model.Install("noseWellForward", transform, parts["cockpit"].transform, "nose bay forward casing");
        }
        else
        {
            model.Install("truck" + text, transform, eagleGear.bogie, "original bogie" + text);
            eagleGear.fairingBrackets = Neptune.Pivot(transform, eagleGear.leg, "fairing bracket linkage", vector2);
            model.Install("onleg" + text, transform, eagleGear.fairingBrackets, "original fairing brackets" + text);
            eagleGear.oleo = Neptune.Pivot(transform, eagleGear.leg, "telescoping shock", new Vector3(x, -2.01f, z));
            model.Install("oleo" + text, transform, eagleGear.oleo, "original sliding strut" + text);
            eagleGear.upperPin = new Vector3((float)num * 1.014f, -0.488f, -1.08f) - vector2;
            eagleGear.knee = new Vector3((float)num * 2.038f, -1.28f, -1.08f) - vector2;
            eagleGear.lowerPin = new Vector3((float)num * 3.159f, -2.117f, -1.08f) - vector2;
            eagleGear.upperStay = Neptune.Pivot(transform, transform4, "upper side stay", vector2 + eagleGear.upperPin);
            eagleGear.lowerStay = Neptune.Pivot(transform, transform4, "lower side stay", vector2 + eagleGear.knee);
            eagleGear.upperRest = eagleGear.upperStay.localRotation;
            eagleGear.lowerRest = eagleGear.lowerStay.localRotation;
            model.Install("upperStay" + text, transform, eagleGear.upperStay, "original upper side stay" + text);
            model.Install("lowerStay" + text, transform, eagleGear.lowerStay, "original lower side stay" + text);
            if (model.Has("stayMount" + text))
            {
                model.Install("stayMount" + text, transform, transform4, "original stay bearings" + text);
            }
            eagleGear.FitCovers(transform, model, text);
        }
        eagleGear.wheels = new Transform[flag ? 1 : 2];
        for (int num4 = 0; num4 < eagleGear.wheels.Length; num4++)
        {
            Transform transform5 = Neptune.Pivot(transform, eagleGear.bogie, "rolling axle", vector + Vector3.forward * (flag ? 0f : ((num4 == 0) ? 0.69f : (-0.69f))));
            model.Install(flag ? "wheel_N" : (((num4 == 0) ? "wheelFront" : "wheelBack") + text), transform, transform5, "wheel pair" + text + num4);
            eagleGear.wheels[num4] = transform5;
        }
        eagleGear.doors = new Transform[flag ? 4 : 2];
        eagleGear.doorRest = new Quaternion[eagleGear.doors.Length];
        eagleGear.doorAxes = new Vector3[eagleGear.doors.Length];
        for (int num5 = 0; num5 < eagleGear.doors.Length; num5++)
        {
            int num6 = (flag ? ((num5 >= 2) ? 1 : (-1)) : num);
            bool flag2 = num5 % 2 == 0;
            Vector3 station = ((!flag) ? (flag2 ? new Vector3((float)num * 0.435f, -1.972f, -1.035f) : new Vector3((float)num * 1.424f, -1.828f, -1.035f)) : (flag2 ? new Vector3((float)num6 * 0.418f, -1.756f, 16.435f) : new Vector3((float)num6 * 0.265f, -1.825f, 15.91f)));
            string text3 = (flag ? (flag2 ? "noseLong" : "noseShort") : (flag2 ? "leafBase" : "leafTip")) + ((num6 < 0) ? "_L" : "_R");
            Transform parent = (flag ? (flag2 ? parts["cockpit"].transform : aeroPart.transform) : (flag2 ? parts["FastBomber1"].transform : eagleGear.doors[0]));
            Transform transform6 = Neptune.Pivot(transform, parent, text3 + " hinge", station);
            model.Install(text3, transform, transform6, "original " + text3);
            eagleGear.doors[num5] = transform6;
            eagleGear.doorRest[num5] = transform6.localRotation;
            eagleGear.doorAxes[num5] = (flag ? new Vector3((float)num6 * (flag2 ? (-0.002f) : 0.006f), flag2 ? 0.164f : 0.075f, 1f).normalized : Vector3.forward);
        }
        eagleGear.Pose(0f, 0f, 0f);
        return eagleGear;
    }

    private void FitCovers(Transform root, Model model, string tag)
    {
        plates = new Transform[4];
        plateCenters = new Vector3[plates.Length];
        plateAngles = new Quaternion[plates.Length];
        plateOffsets = new Vector3[plates.Length];
        plateCenters[0] = new Vector3((float)side * 3.634409f, -1.4913055f, -0.8638289f);
        plateOffsets[0] = new Vector3((float)side * 0.06096935f, -0.1420002f, 4.2E-07f);
        plateAngles[0] = new Quaternion(-0.0016473f, (float)side * 0.00068124f, (float)side * -0.04069676f, 0.99916995f);
        plateCenters[1] = new Vector3((float)side * 3.7216978f, -2.1034207f, -0.88829195f);
        plateOffsets[1] = new Vector3((float)side * 0.36535788f, 0.19812512f, 1.8E-07f);
        plateAngles[1] = new Quaternion(0.00018693f, (float)side * -0.00038797f, (float)side * 0.7063872f, 0.7078254f);
        plateCenters[2] = new Vector3((float)side * 3.5954845f, -0.9852254f, -0.53955644f);
        plateOffsets[2] = new Vector3((float)side * 0.35915995f, -0.33831292f, 0f);
        plateAngles[2] = new Quaternion(-0.00070299f, (float)side * -0.0020906f, (float)side * 0.735741f, -0.6772594f);
        plateCenters[3] = new Vector3((float)side * 3.549086f, -0.891733f, -1.086923f);
        plateOffsets[3] = new Vector3((float)side * 0.2026496f, -0.4999997f, 6E-07f);
        plateAngles[3] = new Quaternion(-0.00068696f, (float)side * 0.0020745f, (float)side * -0.04016983f, 0.9991905f);
        string[] array = new string[4] { "plateMid", "plateInner", "plateOuter", "plateAft" };
        for (int i = 0; i < plates.Length; i++)
        {
            Transform transform = Neptune.Pivot(root, leg, array[i] + " gear hinge", plateCenters[i]);
            model.Install(array[i] + tag, root, transform, "attached wing slot cover " + array[i] + tag);
            plates[i] = transform;
            plateCenters[i] = transform.localPosition;
        }
    }

    private static float Phase(float value, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
    }

    public void Pose(float fold, float compression, float steer)
    {
        float num = Phase(fold, 0.29f, 0.75f);
        float num2 = Phase(fold, 0.015f, 0.24f) * (1f - Phase(fold, 0.82f, 0.985f));
        leg.localRotation = legRest * Quaternion.AngleAxis((nose ? (-89f) : (-90f * (float)side)) * num, nose ? Vector3.right : Vector3.forward);
        float num3 = Mathf.Clamp(compression, 0f, 0.32f) * (1f - Phase(fold, 0.02f, 0.28f)) + (nose ? 0.26f : (-0.575f)) * num - (nose ? 0f : 0.03f) * Mathf.Sin(MathF.PI * num);
        bogie.localPosition = bogieRest + num3 * Vector3.up;
        bogie.localRotation = (nose ? Quaternion.Euler(0f, steer * (1f - Phase(fold, 0f, 0.24f)), 0f) : Quaternion.AngleAxis(3f * Mathf.Sin(MathF.PI * num), Vector3.right));
        if (!nose)
        {
            oleo.localScale = new Vector3(1f, 1f - num3 / 0.7f, 1f);
            PoseStays(num);
            float num4 = Phase(fold, 0.5f, 0.69f);
            Vector3 vector = Quaternion.Inverse(leg.localRotation) * Vector3.up;
            strut.localPosition = vector * (0.045f * Phase(fold, 0.5f, 0.68f));
            float num5 = Mathf.Clamp01(compression / 0.32f) * (1f - Phase(fold, 0.02f, 0.28f));
            fairingBrackets.localPosition = vector * (0.205f * num4);
            float num6 = 1f - Phase(num, 0.16f, 0.96f);
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i].localPosition = plateCenters[i] + num6 * plateOffsets[i];
                plates[i].localRotation = Quaternion.Slerp(Quaternion.identity, plateAngles[i], num6);
                if (i == 0)
                {
                    plates[i].localPosition += Vector3.up * (0.04f * num5);
                }
                if (i == 1)
                {
                    Vector3 vector2 = new Vector3((float)side * 0.456f, -0.935f, 0.12f);
                    Quaternion quaternion = Quaternion.AngleAxis((float)side * 37f * num5, Vector3.forward);
                    plates[i].localPosition = vector2 + quaternion * (plates[i].localPosition - vector2) + Vector3.up * (0.075f * num5);
                    plates[i].localRotation = quaternion * plates[i].localRotation;
                }
                if (i >= 2)
                {
                    plates[i].localPosition -= vector * (0.012f * Phase(fold, 0.5f, 0.65f));
                }
                if (i == 3)
                {
                    plates[i].localPosition -= vector * (0.05f * Phase(fold, 0.5f, 0.581f) * (1f - Phase(fold, 0.64f, 0.71f)));
                }
            }
        }
        for (int j = 0; j < doors.Length; j++)
        {
            int num7 = (nose ? ((j >= 2) ? 1 : (-1)) : side);
            float num8 = (nose ? ((j % 2 == 0) ? (90f * num2) : (-85f * Phase(fold, 0.82f, 0.985f))) : ((j == 0) ? (-99f * num2) : (113f * Phase(num2, 0.25f, 1f))));
            doors[j].localRotation = doorRest[j] * Quaternion.AngleAxis((float)num7 * num8, doorAxes[j]);
        }
    }

    private void PoseStays(float swing)
    {
        Vector3 vector = leg.localRotation * (lowerPin + Vector3.right * ((float)side * 0.13f * swing));
        Vector3 vector2 = vector - upperPin;
        float magnitude = vector2.magnitude;
        Vector3 vector3 = vector2 / magnitude;
        float magnitude2 = (knee - upperPin).magnitude;
        float magnitude3 = (lowerPin - knee).magnitude;
        float num = (magnitude2 * magnitude2 - magnitude3 * magnitude3 + magnitude * magnitude) / (2f * magnitude);
        Vector3 vector4 = new Vector3((0f - vector3.y) * (float)side, vector3.x * (float)side, 0f) * Mathf.Cos(swing * 0.99f) - Vector3.forward * Mathf.Sin(swing * 0.99f);
        Vector3 vector5 = upperPin + vector3 * num - vector4 * Mathf.Sqrt(Mathf.Max(0f, magnitude2 * magnitude2 - num * num));
        upperStay.localRotation = Quaternion.FromToRotation(knee - upperPin, vector5 - upperPin) * upperRest;
        lowerStay.localPosition = vector5;
        lowerStay.localRotation = Quaternion.FromToRotation(lowerPin - knee, vector - vector5) * lowerRest;
    }

    private void OnEnable()
    {
        if ((bool)gear)
        {
            gear.onGearBreak += ReleaseLeg;
        }
    }

    private void OnDisable()
    {
        if ((bool)gear)
        {
            gear.onGearBreak -= ReleaseLeg;
        }
    }

    private void ReleaseLeg(LandingGear broken)
    {
        Transform parent = Plugin.Get<Transform>(broken, "gearHinge");
        leg.SetParent(parent, worldPositionStays: true);
        if ((bool)lowerStay)
        {
            lowerStay.SetParent(parent, worldPositionStays: true);
        }
        base.enabled = false;
    }

    private void LateUpdate()
    {
        if ((bool)gear)
        {
            float num = Mathf.Clamp01((float)Fold.GetValue(gear));
            visibleFold = (initialized ? Mathf.MoveTowards(visibleFold, num, Time.deltaTime * 0.28f) : num);
            initialized = true;
            Pose(visibleFold, (float)Compression.GetValue(gear), (float)Steering.GetValue(gear));
            float angle = (float)Speed.GetValue(gear) * 57.29578f * Time.deltaTime / (nose ? 0.386f : 0.518f);
            Transform[] array = wheels;
            for (int i = 0; i < array.Length; i++)
            {
                array[i].Rotate(Vector3.right, angle, Space.Self);
            }
        }
    }
}
