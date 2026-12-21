using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace PoeingPack;

internal static class Displays
{
    private static readonly Dictionary<string, Sprite> regions = new Dictionary<string, Sprite>();

    private static readonly Dictionary<string, Sprite> patrolRegions = new Dictionary<string, Sprite>();

    private static readonly Dictionary<string, Sprite> eagleRegions = new Dictionary<string, Sprite>();

    internal static RectTransform MainPanel(Transform canvas)
    {
        foreach (var panel in canvas.GetComponentsInChildren<RectTransform>(true))
            if (panel.name == "MainPanel")
                return panel;
        return null;
    }

    internal static RectTransform Frame(RectTransform panel, Transform canvas)
    {
        return panel && panel.parent != canvas && panel.parent is RectTransform frame &&
               (frame.name == "MainFront" || frame.name == "FrontPanel") ? frame : panel;
    }

    internal static void Prepare(AircraftParameters parameters, Transform holder)
    {
        Prepare(parameters, holder, regions, "panels.png", "regions.txt", "YAL1", "FastBomber1", "YAL1");
        parameters.StatusDisplay.AddComponent<NeptuneStatus>();
    }

    internal static void PrepareEagle(AircraftParameters parameters, Transform holder)
    {
        Prepare(parameters, holder, eagleRegions, "eagle-status.png", "eagle-status.txt", "E-9", "FastBomber1", "E9_Blackout");
        parameters.StatusDisplay.AddComponent<NeptuneStatus>();
    }

    internal static void PrepareNeptune(AircraftParameters parameters, Transform holder)
    {
        Prepare(parameters, holder, patrolRegions, "neptune-status.png", "neptune-status.txt", "P-5", "Darkreach", "P5_Mako");
        parameters.StatusDisplay.AddComponent<NeptuneStatus>();
    }

    internal static void FitStandby(NeptuneScreen screen, Aircraft aircraft, bool eagle)
    {
        screen.FitAirframe(aircraft, eagle ? eagleRegions : patrolRegions, eagle ? "FastBomber1" : "Darkreach");
    }

    private static void Prepare(AircraftParameters parameters, Transform holder, Dictionary<string, Sprite> regions, string atlas, string index, string title, string root, string key)
    {
        Assembly assembly = typeof(Displays).Assembly;
        if (regions.Count == 0)
        {
            Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
            using (Stream stream = assembly.GetManifestResourceStream(atlas))
            {
                using MemoryStream memoryStream = new MemoryStream();
                stream.CopyTo(memoryStream);
                if (!texture2D.LoadImage(memoryStream.ToArray()))
                {
                    throw new InvalidDataException("HUD atlas");
                }
            }
            texture2D.wrapMode = TextureWrapMode.Clamp;
            texture2D.filterMode = FilterMode.Bilinear;
            using StreamReader streamReader = new StreamReader(assembly.GetManifestResourceStream(index));
            int num = 0;
            string text;
            while ((text = streamReader.ReadLine()) != null)
            {
                Rect rect = new Rect(num % 6 * 256, texture2D.height - (num / 6 + 1) * 256, 256f, 256f);
                Sprite sprite = Sprite.Create(texture2D, rect, new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
                sprite.name = title + " " + text;
                regions.Add(text, sprite);
                num++;
            }
        }
        GameObject gameObject = Object.Instantiate(parameters.StatusDisplay, holder, worldPositionStays: false);
        gameObject.name = title + " damage display";
        StatusDisplay component = gameObject.GetComponent<StatusDisplay>();
        Image image = Plugin.Get<Image>(component, "aircraftBackground");
        image.sprite = regions["top"];
        image.preserveAspect = true;
        List<PartStatusDisplay> list = Plugin.Get<List<PartStatusDisplay>>(component, "statusDisplays");
        foreach (PartStatusDisplay item in list)
        {
            if ((bool)item.partImage)
            {
                item.partImage.gameObject.SetActive(value: false);
            }
        }
        list.Clear();
        foreach (KeyValuePair<string, Sprite> region in regions)
        {
            if (!(region.Key == "top") && !(region.Key == "front"))
            {
                Image component2 = new GameObject((region.Key == root) ? key : region.Key, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                {
                    layer = image.gameObject.layer
                }.GetComponent<Image>();
                RectTransform rectTransform = component2.rectTransform;
                rectTransform.SetParent(image.rectTransform, worldPositionStays: false);
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                Vector2 vector = (rectTransform.offsetMax = Vector2.zero);
                Vector2 offsetMin = vector;
                rectTransform.offsetMin = offsetMin;
                component2.sprite = region.Value;
                component2.preserveAspect = true;
                component2.raycastTarget = false;
                component2.color = new Color(1f, 1f, 0f, 0f);
                list.Add(new PartStatusDisplay
                {
                    partImage = component2,
                    redStatusThreshold = 20f,
                    displayCondition = 1f
                });
            }
        }
        parameters.StatusDisplay = gameObject;
    }

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(StatusDisplay), "Initialize"), new HarmonyMethod(typeof(Displays), "BindRoot"), new HarmonyMethod(typeof(Displays), "RestoreCondition"));
        h.Patch(AccessTools.Method(typeof(PartStatusDisplay), "StatusDisplay_OnDetach"), new HarmonyMethod(typeof(Displays), "OnDetached"));
        h.Patch(AccessTools.Method(typeof(TacScreen), "Initialize"), new HarmonyMethod(typeof(Displays), "Front"));
    }

    private static void BindRoot(StatusDisplay __instance, Aircraft __0)
    {
        if (!__instance.GetComponent<NeptuneStatus>())
        {
            return;
        }
        foreach (PartStatusDisplay item in Plugin.Get<List<PartStatusDisplay>>(__instance, "statusDisplays"))
        {
            if (item.partImage.sprite.name == "P-5 Darkreach" || item.partImage.sprite.name == "E-9 FastBomber1" || item.partImage.sprite.name == "YAL1 FastBomber1")
            {
                item.partImage.gameObject.name = __0.gameObject.name;
            }
        }
    }

    private static void RestoreCondition(StatusDisplay __instance)
    {
        if (!__instance.GetComponent<NeptuneStatus>())
        {
            return;
        }
        foreach (PartStatusDisplay item in Plugin.Get<List<PartStatusDisplay>>(__instance, "statusDisplays"))
        {
            UnitPart unitPart = Plugin.Get<UnitPart>(item, "unitPart");
            if ((bool)unitPart)
            {
                bool flag = unitPart.IsDetached();
                if (flag || !(unitPart.hitPoints >= 100f))
                {
                    item.displayCondition = (flag ? 0f : Mathf.Clamp01((unitPart.hitPoints - item.redStatusThreshold) / (100f - item.redStatusThreshold)));
                    item.partImage.color = (flag ? new Color(0.7f, 0f, 0.25f) : new Color(1f, Mathf.Min(item.displayCondition * 2f, 1f), 0f, 1f - item.displayCondition));
                    __instance.DisplayDamage();
                }
            }
        }
    }

    private static void OnDetached(PartStatusDisplay __instance)
    {
        if ((bool)__instance.partImage && (bool)__instance.partImage.GetComponentInParent<NeptuneStatus>(includeInactive: true))
        {
            __instance.displayCondition = 0f;
        }
    }

    private static void Front(TacScreen __instance, Aircraft __0)
    {
        bool flag = (bool)Neptune.Plane && __0.definition == Neptune.Plane;
        if (flag && __instance.TryGetComponent<MakoTacticalDisplay>(out var component))
        {
            component.Bind(__0);
        }
        bool flag2 = (bool)Eagle.Plane && __0.definition == Eagle.Plane;
        if (!flag2 && !flag && (!Plugin.Plane || __0.definition != Plugin.Plane))
        {
            return;
        }
        PylonIndicator[] componentsInChildren = __instance.GetComponentsInChildren<PylonIndicator>(includeInactive: true);
        foreach (PylonIndicator pylonIndicator in componentsInChildren)
        {
            Image image = pylonIndicator.transform.Find("frontProfile")?.GetComponent<Image>();
            if ((bool)image)
            {
                image.sprite = (flag2 ? eagleRegions : (flag ? patrolRegions : regions))["front"];
                image.preserveAspect = true;
                if (!flag && !flag2)
                {
                    (pylonIndicator.GetComponent<WingPylonReadout>() ?? pylonIndicator.gameObject.AddComponent<WingPylonReadout>()).Bind(__0, pylonIndicator, image);
                }
            }
        }
    }
}
