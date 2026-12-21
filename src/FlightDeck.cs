using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace PoeingPack;

internal static class FlightDeck
{
    private const float SeatShift = -0.28f;

    private const float ColumnShift = -0.11f;

    internal static void Install(Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(Aircraft), "SetCockpitRenderers"), null, new HarmonyMethod(typeof(FlightDeck), "ViewChanged"));
    }

    private static void ViewChanged(Aircraft __instance, bool __0)
    {
        if ((bool)__instance.cockpit && __instance.cockpit.TryGetComponent<NeptuneWindscreen>(out var component))
        {
            component.glass.enabled = !__0;
            NeptuneFlightDeck component2 = component.GetComponent<NeptuneFlightDeck>();
            component2.interior = __0;
            if (__0 && (bool)__instance.cockpit.rb)
            {
                component2.RefreshControls();
                component2.RefreshScreens();
            }
        }
        if ((bool)__instance.cockpit && __instance.cockpit.TryGetComponent<ExteriorFlightDeck>(out var component3))
        {
            component3.View(__0);
        }
    }

    internal static Material[] WindshieldMaterials(Material surface)
    {
        Material material = new Material(surface)
        {
            name = "YAL-1 inner windshield tint"
        };
        material.mainTexture = null;
        if (material.HasProperty("_BaseMap"))
        {
            material.SetTexture("_BaseMap", null);
        }
        material.SetInt("_Cull", 2);
        material.SetShaderPassEnabled("ShadowCaster", enabled: false);
        Material material2 = new Material(material)
        {
            name = "YAL-1 opaque exterior windshield"
        };
        material2.SetInt("_Cull", 2);
        material2.SetShaderPassEnabled("ShadowCaster", enabled: false);
        Color color = (material2.color = new Color(0.14f, 0.19f, 0.22f, 1f));
        Color value = color;
        if (material2.HasProperty("_BaseColor"))
        {
            material2.SetColor("_BaseColor", value);
        }
        material2.SetOverrideTag("RenderType", "Opaque");
        material2.renderQueue = 2000;
        material2.SetInt("_ZWrite", 1);
        material2.SetInt("_SrcBlend", 1);
        material2.SetInt("_DstBlend", 0);
        if (material2.HasProperty("_Smoothness"))
        {
            material2.SetFloat("_Smoothness", 0.68f);
        }
        if (material2.HasProperty("_Glossiness"))
        {
            material2.SetFloat("_Glossiness", 0.68f);
        }
        color = (material.color = new Color(0.085f, 0.115f, 0.135f, 0.39f));
        Color value2 = color;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", value2);
        }
        material.SetOverrideTag("RenderType", "Transparent");
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
        }
        if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 2f);
        }
        material.SetInt("_SrcBlend", 5);
        material.SetInt("_DstBlend", 10);
        material.SetInt("_ZWrite", 0);
        material.SetFloat("_Smoothness", 0.48f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
        return new Material[2] { material2, material };
    }

    private static Transform Child(Transform parent, string name, Vector3 position, int layer)
    {
        Transform transform = new GameObject(name).transform;
        transform.gameObject.layer = layer;
        transform.SetParent(parent, worldPositionStays: false);
        transform.localPosition = position;
        return transform;
    }

    private static Vector3 Station(float x, float y, float z)
    {
        return new Vector3(x * 0.0145f, (y - 101f) * 0.0122f, (z + 177f) * -0.015f);
    }

    private static void Controls(Cockpit cockpit, string field, Transform[] pivots, float range, bool throttle)
    {
        Type elementType = Plugin.Field(cockpit, field).FieldType.GetElementType();
        Array array = Array.CreateInstance(elementType, pivots.Length);
        for (int i = 0; i < pivots.Length; i++)
        {
            object obj = Activator.CreateInstance(elementType, nonPublic: true);
            Plugin.Set(obj, "transform", pivots[i]);
            Plugin.Set(obj, "range", range);
            if (throttle)
            {
                Plugin.Set(obj, "rotation", true);
            }
            array.SetValue(obj, i);
        }
        Plugin.Set(cockpit, field, array);
    }

    internal static void Fit(Aircraft ac)
    {
        Cockpit componentInChildren = ac.cockpit.GetComponentInChildren<Cockpit>(includeInactive: true);
        Renderer renderer = Plugin.Get<Renderer>(componentInChildren, "tacScreenRender");
        Model model = new Model("cabin.bin", "cabin.png");
        int layer = componentInChildren.gameObject.layer;
        Renderer[] array = Plugin.Get<Renderer[]>(ac, "cockpitRenderers");
        foreach (Renderer renderer2 in array)
        {
            if ((bool)renderer2 && renderer2.name == "cockpit_int")
            {
                layer = renderer2.gameObject.layer;
            }
        }
        Transform transform = Child(componentInChildren.transform, "YAL-1 flight deck", Vector3.zero, layer);
        transform.rotation = ac.transform.rotation;
        transform.position = ac.transform.TransformPoint(new Vector3(0f, 2.52f, 27.88f));
        for (int j = 0; j < ac.pilots.Length; j++)
        {
            Pilot pilot = ac.pilots[j];
            if ((bool)pilot)
            {
                pilot.transform.position = transform.TransformPoint(new Vector3((j == 0) ? (-0.91f) : 0.91f, -0.69f, -0.22f));
            }
        }
        ac.cockpitViewPoint.position = transform.TransformPoint(new Vector3(-0.91f, 0f, -0.28f));
        List<Renderer> list = new List<Renderer>();
        list.Add(model.CabinPart("flight deck", transform, transform));
        Model model2 = new Model("deck747.bin", "deck747.jpg");
        string[] array2 = new string[14]
        {
            "747 main instrument panel", "747 overhead console", "747 overhead controls", "747 gear selector", "747 side consoles", "747 rudder pedals", "747 centre pedestal", "747 pedestal controls", "747 primary display bezels", "747 navigation displays",
            "747 carpet and footwells", "747 crew seats", "747 tactical MFD bezel", "747 damage MFD bezel"
        };
        foreach (string text in array2)
        {
            Renderer renderer3 = model2.CabinPart(text, transform, transform);
            if (text == "747 crew seats")
            {
                renderer3.transform.localPosition += Vector3.forward * -0.28f;
            }
            list.Add(renderer3);
        }
        Renderer renderer4 = model.CabinPart("attitude", transform, transform);
        list.Add(renderer4);
        renderer4.gameObject.AddComponent<YalHorizon>().airframe = ac.transform;
        Renderer renderer5 = model.CabinPart("tactical MFD", transform, transform);
        renderer5.sharedMaterial = renderer.sharedMaterial;
        renderer5.gameObject.layer = renderer.gameObject.layer;
        Plugin.Set(componentInChildren, "tacScreenRender", renderer5);
        list.Add(renderer5);
        GameObject gameObject = UnityEngine.Object.Instantiate(Plugin.Get<GameObject>(componentInChildren, "tacScreenUIPrefab"), ac.transform.parent, worldPositionStays: false);
        gameObject.name = "YAL-1 tactical layout";
        RectTransform[] componentsInChildren = gameObject.GetComponentsInChildren<RectTransform>(includeInactive: true);
        var mainFrame = Displays.Frame(Displays.MainPanel(gameObject.transform), gameObject.GetComponentInChildren<Canvas>(true).transform);
        foreach (RectTransform rectTransform in componentsInChildren)
        {
            if (rectTransform.name == "BasicFlightInstrument" || rectTransform.name == "StatusPanel" || rectTransform.name == "EngPanel" || rectTransform.name == "StatusGauges" || rectTransform.name.StartsWith("Engine Panel", StringComparison.Ordinal) || rectTransform.name == "EnginePanel" || rectTransform.name == "SystemStatus")
            {
                rectTransform.gameObject.SetActive(value: false);
            }
            if (rectTransform == mainFrame)
            {
                Vector2 vector = (rectTransform.pivot = new Vector2(0f, 0.5f));
                Vector2 anchorMin = (rectTransform.anchorMax = vector);
                rectTransform.anchorMin = anchorMin;
                rectTransform.anchoredPosition = new Vector2(8f, 0f);
                rectTransform.localScale = new Vector3(1.34f, 1.34f, 1f);
            }
        }
        Plugin.Set(componentInChildren, "tacScreenUIPrefab", gameObject);
        Renderer renderer6 = model.CabinPart("airframe MFD", transform, transform);
        YalAirframeMfd.Fit(ac, renderer6);
        list.Add(renderer6);
        Transform[] array3 = new Transform[2];
        for (int k = 0; k < array3.Length; k++)
        {
            string text2 = ((k == 0) ? "L" : "R");
            float x = ((k == 0) ? (-62f) : 60.5f);
            array3[k] = Child(transform, "yoke input " + text2, Vector3.zero, layer);
            Transform transform2 = Child(transform, "column pivot " + text2, Station(x, -33f, -240f), layer);
            Transform transform3 = Child(transform2, "wheel pivot " + text2, Vector3.zero, layer);
            transform3.position = transform.TransformPoint(Station(x, 52.66f, -223.8f));
            YalControlColumn yalControlColumn = transform2.gameObject.AddComponent<YalControlColumn>();
            yalControlColumn.input = array3[k];
            yalControlColumn.wheel = transform3;
            list.Add(model2.CabinPart("747 control column " + text2, transform, transform2));
            list.Add(model2.CabinPart("747 yoke " + text2, transform, transform3));
            transform2.localPosition += Vector3.forward * -0.11f;
        }
        Transform[] array4 = new Transform[4];
        float[] array5 = new float[4] { -0.1069f, -0.02225f, 0.0201f, 0.0836f };
        for (int l = 0; l < array4.Length; l++)
        {
            string text3 = "747 throttle " + (l + 1);
            array4[l] = Child(transform, text3 + " pivot", new Vector3(array5[l], -1.549f, 0.4197f), layer);
            list.Add(model2.CabinPart(text3, transform, array4[l]));
        }
        Controls(componentInChildren, "joysticks", array3, 19f, throttle: false);
        Controls(componentInChildren, "throttles", array4, 16.25f, throttle: true);
        YalDeckMotion.Fit(ac, model2, transform, list);
        TransportInstruments.Fit(ac, model, transform, list);
        Transform transform4 = Child(ac.cockpit.transform, "YAL-1 detached flight deck", Vector3.zero, ac.cockpit.gameObject.layer);
        transform4.SetPositionAndRotation(transform.position, transform.rotation);
        List<Renderer> list2 = new List<Renderer>();
        foreach (Renderer item in list)
        {
            Transform transform5 = Child(transform4, "wreck " + item.name, Vector3.zero, transform4.gameObject.layer);
            transform5.SetPositionAndRotation(item.transform.position, item.transform.rotation);
            transform5.gameObject.AddComponent<MeshFilter>().sharedMesh = model.ExteriorCabinMesh(item.name.Substring("YAL-1 ".Length), transform, transform5, item.GetComponent<MeshFilter>().sharedMesh);
            MeshRenderer meshRenderer = transform5.gameObject.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = item.sharedMaterial;
            if (!item.name.StartsWith("YAL-1 747 ") && !(item.name == "YAL-1 flight deck") && !(item.name == "YAL-1 attitude") && !(item.name == "YAL-1 tactical MFD"))
            {
                list2.Add(meshRenderer);
            }
        }
        ExteriorFlightDeck exteriorFlightDeck = ac.cockpit.gameObject.AddComponent<ExteriorFlightDeck>();
        exteriorFlightDeck.shell = transform4.gameObject;
        exteriorFlightDeck.closeDetails = list2.ToArray();
        exteriorFlightDeck.View(inside: false);
        ac.cockpit.GetComponent<DamageSkin>().wreckDeck = transform4.gameObject;
        foreach (Renderer item2 in list)
        {
            item2.enabled = false;
        }
        Plugin.Set(ac, "cockpitRenderers", list.ToArray());
    }
}
