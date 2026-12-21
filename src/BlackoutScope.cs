using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PoeingPack;

public sealed class BlackoutScope : MaskableGraphic
{
    private Aircraft owner;

    private BlackoutDome dome;

    private Radar sensor;

    private const float Radius = 138f;

    private static readonly Color32 Grid = new Color32(27, 107, 130, 220);

    private static readonly Color32 Sweep = new Color32(65, 210, 231, 245);

    private static readonly Color32 Echo = new Color32(209, 247, 248, byte.MaxValue);

    internal static void Fit(GameObject layout)
    {
        TacScreen component = layout.GetComponent<TacScreen>();
        var canvas = layout.GetComponentInChildren<Canvas>(true).transform;
        var panel = Displays.MainPanel(canvas);
        // MainPanel's horizontal layout contains a strip of soft keys and the map.
        // A third child is positioned in its own column beyond the map's centre.
        Transform map = panel ? panel.Find("centerArea") : null;
        Transform transform = map ? map : panel ? panel : canvas;
        // Native 1024 x 512 target, fitted to a portrait 193 x 244 mm glass.
        // The PFDs and central display handle the other readouts.
        var frame = Displays.Frame(panel, canvas);
        if (frame)
        {
            frame.pivot = frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f);
            frame.anchoredPosition = Vector2.zero;
            frame.localScale = new Vector3(1.73f, 1.46f, 1f);
            foreach (Transform other in canvas)
                if (other.name == "EngPanel" || other.name == "StatusPanel" || other.name == "BasicFlightInstrument" ||
                    other.name == "WeaponCMStatus" || other.name == "weaponPanel")
                    other.gameObject.SetActive(false);
        }
        var radar = Plugin.Get<Transform>(component, "radarCenter");
        if (radar && radar.parent && radar.parent != transform && !transform.IsChildOf(radar.parent))
            radar.parent.gameObject.SetActive(false);
        else if (radar)
            radar.gameObject.SetActive(false);
        GameObject gameObject = new GameObject("Blackout 400 km PPI", typeof(RectTransform), typeof(CanvasRenderer), typeof(BlackoutScope), typeof(LayoutElement));
        gameObject.GetComponent<LayoutElement>().ignoreLayout = true;
        gameObject.layer = transform.gameObject.layer;
        BlackoutScope component2 = gameObject.GetComponent<BlackoutScope>();
        RectTransform rectTransform = component2.rectTransform;
        rectTransform.SetParent(transform, worldPositionStays: false);
        Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
        Vector2 anchorMin = (rectTransform.anchorMax = vector);
        rectTransform.anchorMin = anchorMin;
        rectTransform.sizeDelta = new Vector2(280f, 280f);
        rectTransform.anchoredPosition = Vector2.zero;
        // Leave a margin inside the 501-unit map. Account for the 2:1 render
        // target, the enclosing frame scale and the tilted navigation glass.
        const float sx = 1.68f;
        const float sy = sx * (1.73f / 1.46f) * (.19344f / .24351f) * .5f;
        rectTransform.localScale = new Vector3(sx, sy, 1f);
        component2.raycastTarget = false;
        TextMeshProUGUI textMeshProUGUI = Plugin.Get<TextMeshProUGUI>(component, "timeDisplay");
        for (int i = 1; i <= 4; i++)
        {
            TextMeshProUGUI component3 = new GameObject("Range " + i * 100, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
            {
                layer = gameObject.layer
            }.GetComponent<TextMeshProUGUI>();
            component3.rectTransform.SetParent(rectTransform, worldPositionStays: false);
            component3.rectTransform.sizeDelta = new Vector2(57f, 13f);
            component3.rectTransform.anchoredPosition = new Vector2(-Radius * i * .25f + 10f, 7f);
            if (textMeshProUGUI)
                component3.font = textMeshProUGUI.font;
            component3.fontSize = 9f;
            component3.alignment = TextAlignmentOptions.Center;
            component3.color = new Color32(123, 179, 187, byte.MaxValue);
            component3.raycastTarget = false;
            component3.text = ((i == 4) ? "400 km" : (i * 100).ToString());
        }
        RectTransform obj = (RectTransform)Plugin.Get<Transform>(component, "iconLayer");
        obj.SetParent(rectTransform, worldPositionStays: false);
        obj.sizeDelta = Vector2.one * 276f;
        obj.anchoredPosition = Vector2.zero;
        Plugin.Set(component, "displaySize", 800000f);
    }

    internal static void Install(Harmony patch)
    {
        patch.Patch(AccessTools.Method(typeof(TacScreen), "Initialize"), null, new HarmonyMethod(typeof(BlackoutScope), "Bind"));
        patch.Patch(AccessTools.Method(typeof(TacScreen), "TacScreen_OnRadarScan"), new HarmonyMethod(typeof(BlackoutScope), "UseStockEchoes"));
        patch.Patch(AccessTools.Method(typeof(TacScreen), "ScanRadar"), new HarmonyMethod(typeof(BlackoutScope), "UseStockEchoes"));
        patch.Patch(AccessTools.Method(typeof(TacScreen), "UpdateMissileWarning"), new HarmonyMethod(typeof(BlackoutScope), "UseStockEchoes"));
        patch.Patch(AccessTools.Method(typeof(TacScreen), "TacScreen_OnRadarWarning"), new HarmonyMethod(typeof(BlackoutScope), "BeforeWarning"), new HarmonyMethod(typeof(BlackoutScope), "PlaceRadarWarning"));
        patch.Patch(AccessTools.Method(typeof(Radar), "AttachToUnit"), null, new HarmonyMethod(typeof(BlackoutScope), "Connect"));
        patch.Patch(AccessTools.Method(typeof(Radar), "Update"), new HarmonyMethod(typeof(BlackoutScope), "Drive"));
    }

    private static void Connect(Radar __instance, Unit unit)
    {
        if (unit is Aircraft aircraft && __instance.TryGetComponent<BlackoutDome>(out var component))
        {
            component.Attach(aircraft);
        }
    }

    private static bool Drive(Radar __instance)
    {
        if (__instance.TryGetComponent<BlackoutDome>(out var component))
        {
            return component.Running;
        }
        return true;
    }

    private static void Bind(TacScreen __instance, Aircraft aircraft)
    {
        if (!(aircraft.definition != Eagle.Plane))
        {
            BlackoutScope componentInChildren = __instance.GetComponentInChildren<BlackoutScope>(includeInactive: true);
            if ((bool)componentInChildren)
            {
                componentInChildren.owner = aircraft;
            }
        }
    }

    private static bool UseStockEchoes(Aircraft ___aircraft)
    {
        if ((bool)___aircraft)
        {
            return ___aircraft.definition != Eagle.Plane;
        }
        return true;
    }

    private static void BeforeWarning(Aircraft ___aircraft, Transform ___iconLayer, out int __state)
    {
        __state = (((bool)___aircraft && ___aircraft.definition == Eagle.Plane) ? ___iconLayer.childCount : (-1));
    }

    private static void PlaceRadarWarning(Aircraft ___aircraft, Transform ___iconLayer, int __state, Aircraft.OnRadarWarning source)
    {
        if (__state < 0 || !source.emitter)
        {
            return;
        }
        for (int i = __state; i < ___iconLayer.childCount; i++)
        {
            Transform child = ___iconLayer.GetChild(i);
            if (child.localPosition.sqrMagnitude > 0.0001f)
            {
                child.localPosition = ScreenPoint(___aircraft.transform, source.emitter.transform.position, 400000f);
            }
        }
    }

    private void Update()
    {
        if ((bool)owner)
        {
            if (sensor != owner.radar)
            {
                sensor = owner.radar as Radar;
                dome = (sensor ? sensor.GetComponent<BlackoutDome>() : null);
            }
            SetVerticesDirty();
        }
    }

    internal static Vector2 ScreenPoint(Transform plane, Vector3 contact, float range)
    {
        Vector3 normalized = Vector3.ProjectOnPlane(plane.forward, Vector3.up).normalized;
        Vector3 lhs = contact - plane.position;
        return new Vector2(Vector3.Dot(lhs, Vector3.Cross(Vector3.up, normalized)), Vector3.Dot(lhs, normalized)) * (138f / range);
    }

    private static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 color)
    {
        Vector2 normalized = (b - a).normalized;
        Vector2 vector = new Vector2(0f - normalized.y, normalized.x) * (0.5f * width);
        int currentVertCount = vh.currentVertCount;
        vh.AddVert(a + vector, color, Vector2.zero);
        vh.AddVert(b + vector, color, Vector2.zero);
        vh.AddVert(b - vector, color, Vector2.zero);
        vh.AddVert(a - vector, color, Vector2.zero);
        vh.AddTriangle(currentVertCount, currentVertCount + 1, currentVertCount + 2);
        vh.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 3);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        for (int i = 1; i <= 4; i++)
        {
            float num = 138f * (float)i * 0.25f;
            Vector2 a = Vector2.up * num;
            for (int j = 1; j <= 72; j++)
            {
                float f = (float)j * MathF.PI / 36f;
                Vector2 vector = new Vector2(Mathf.Sin(f), Mathf.Cos(f)) * num;
                Line(vh, a, vector, 0.75f, Grid);
                a = vector;
            }
        }
        Line(vh, Vector2.left * 138f, Vector2.right * 138f, 0.6f, Grid);
        Line(vh, Vector2.down * 138f, Vector2.up * 138f, 0.6f, Grid);
        if ((bool)owner && !owner.disabled)
        {
            MissileWarning missileWarningSystem = owner.GetMissileWarningSystem();
            if ((object)missileWarningSystem != null)
            {
                foreach (Missile knownMissile in missileWarningSystem.knownMissiles)
                {
                    if ((bool)knownMissile && !knownMissile.disabled)
                    {
                        Vector2 vector2 = ScreenPoint(owner.transform, knownMissile.transform.position, 400000f);
                        if (!(vector2.sqrMagnitude > 19044f))
                        {
                            Line(vh, vector2 - Vector2.one * 2f, vector2 + Vector2.one * 2f, 1.3f, new Color32(byte.MaxValue, 157, 72, byte.MaxValue));
                            Line(vh, vector2 + new Vector2(-2f, 2f), vector2 + new Vector2(2f, -2f), 1.3f, new Color32(byte.MaxValue, 157, 72, byte.MaxValue));
                        }
                    }
                }
            }
        }
        if (!sensor || !sensor.activated || !sensor.IsOperational() || !dome || !dome.Running)
        {
            return;
        }
        float f2 = dome.Bearing * (MathF.PI / 180f);
        Line(vh, Vector2.zero, new Vector2(Mathf.Sin(f2), Mathf.Cos(f2)) * 138f, 1.8f, Sweep);
        foreach (Unit detectedTarget in sensor.detectedTargets)
        {
            if ((bool)detectedTarget && !detectedTarget.disabled && !(detectedTarget == owner))
            {
                Vector2 vector3 = ScreenPoint(owner.transform, detectedTarget.transform.position, sensor.GetRadarRange());
                if (vector3.sqrMagnitude <= 19044f)
                {
                    Line(vh, vector3 - Vector2.right * 1.7f, vector3 + Vector2.right * 1.7f, 3.4f, Echo);
                }
            }
        }
    }
}
