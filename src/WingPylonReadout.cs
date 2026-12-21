using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PoeingPack;

public sealed class WingPylonReadout : MonoBehaviour
{
    private Aircraft plane;

    private TextMeshProUGUI[] states;

    private float nextUpdate;

    internal void Bind(Aircraft ac, PylonIndicator display, Image profile)
    {
        plane = ac;
        if (states == null)
        {
            Transform transform = display.transform.Find("weaponStations");
            Transform child = transform.GetChild(0);
            Vector2[] array = new Vector2[5]
            {
                new Vector2(0.5f, 0.45f),
                new Vector2(0.264f, 0.44f),
                new Vector2(0.736f, 0.44f),
                new Vector2(0.13f, 0.46f),
                new Vector2(0.87f, 0.46f)
            };
            string[] array2 = new string[5] { "NOSE", "L INNER", "R INNER", "L OUTER", "R OUTER" };
            Type elementType = Plugin.Get<Array>(display, "pylonElementSets").GetType().GetElementType();
            Array array3 = Array.CreateInstance(elementType, 5);
            RectTransform[] array4 = (from t in profile.GetComponentsInChildren<RectTransform>(includeInactive: true)
                                      where t.parent == profile.transform
                                      select t).ToArray();
            RectTransform[] array5 = array4;
            for (int num = 0; num < array5.Length; num++)
            {
                array5[num].gameObject.SetActive(value: false);
            }
            states = new TextMeshProUGUI[5];
            for (int num2 = 0; num2 < 5; num2++)
            {
                Transform transform2 = ((num2 < transform.childCount) ? transform.GetChild(num2) : UnityEngine.Object.Instantiate(child, transform, worldPositionStays: false));
                RectTransform rectTransform = array4[num2];
                rectTransform.gameObject.SetActive(value: true);
                Vector2 vector = (rectTransform.anchorMax = array[num2]);
                Vector2 anchorMin = vector;
                rectTransform.anchorMin = anchorMin;
                rectTransform.anchoredPosition = Vector2.zero;
                transform2.gameObject.SetActive(value: true);
                TextMeshProUGUI[] componentsInChildren = transform2.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
                componentsInChildren[0].text = num2 + 1 + " " + array2[num2];
                states[num2] = componentsInChildren[1];
                object obj = Activator.CreateInstance(elementType, nonPublic: true);
                Plugin.Set(obj, "pylonImages", new Image[3]
                {
                    transform2.GetComponent<Image>(),
                    transform2.Find("OUTLINE").GetComponent<Image>(),
                    rectTransform.GetComponent<Image>()
                });
                Plugin.Set(obj, "pylonTexts", componentsInChildren);
                array3.SetValue(obj, num2);
            }
            Plugin.Set(display, "pylonElementSets", array3);
            Refresh();
        }
    }

    private void Update()
    {
        if ((bool)plane && Time.unscaledTime >= nextUpdate)
        {
            nextUpdate = Time.unscaledTime + 0.4f;
            Refresh();
        }
    }

    private void Refresh()
    {
        if (!plane || states == null)
        {
            return;
        }
        HardpointSet[] hardpointSets = plane.weaponManager.hardpointSets;
        for (int i = 0; i < states.Length; i++)
        {
            Hardpoint hardpoint = hardpointSets[i].hardpoints[0];
            WeaponMount mount = hardpoint.GetMount().WeaponMount;
            string text = (hardpoint.part.IsDetached() ? "LOST" : ((!mount) ? "EMPTY" : ((mount.jsonKey == "YAL1_ChemicalTank") ? "TANK" : mount.info.shortName)));
            if (states[i].text != text)
            {
                states[i].text = text;
            }
        }
    }
}
