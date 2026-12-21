using System.Text;
using TMPro;
using UnityEngine;

namespace PoeingPack;

public sealed class MakoTacticalDisplay : MonoBehaviour
{
    public TextMeshProUGUI inventory;

    private Aircraft aircraft;

    private readonly StringBuilder lines = new StringBuilder(160);

    private float nextUpdate;

    internal static void Fit(Aircraft plane, Cockpit cockpit)
    {
        GameObject gameObject = Object.Instantiate(Plugin.Get<GameObject>(cockpit, "tacScreenUIPrefab"), plane.transform.parent, worldPositionStays: false);
        gameObject.name = "P-5 tactical layout";
        Transform transform = gameObject.GetComponentInChildren<Canvas>(includeInactive: true).transform;
        string[] array = new string[7] { "BasicFlightInstrument", "StatusGauges", "Engine Panel", "SystemStatus", "TopRightPanel", "TimePanel", "weaponPanel" };
        foreach (string n in array)
        {
            foreach (var child in transform.GetComponentsInChildren<RectTransform>(true))
                if (child.name == n || (n == "Engine Panel" && (child.name.StartsWith(n) || child.name == "EnginePanel")))
                    child.gameObject.SetActive(false);
        }
        RectTransform obj = Displays.Frame(Displays.MainPanel(transform), transform);
        if (!obj)
        {
            Object.DestroyImmediate(gameObject);
            return;
        }
        Vector2 vector = (obj.pivot = new Vector2(0.5f, 1f));
        Vector2 anchorMin = (obj.anchorMax = vector);
        obj.anchorMin = anchorMin;
        obj.anchoredPosition = new Vector2(0f, -6f);
        obj.localScale = new Vector3(1.68f, 0.895f, 1f);
        GameObject obj2 = new GameObject("P-5 stores readout", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
        {
            layer = transform.gameObject.layer
        };
        RectTransform obj3 = (RectTransform)obj2.transform;
        obj3.SetParent(transform, worldPositionStays: false);
        vector = (obj3.pivot = new Vector2(0.5f, 0f));
        anchorMin = (obj3.anchorMax = vector);
        obj3.anchorMin = anchorMin;
        obj3.anchoredPosition = new Vector2(0f, 6f);
        obj3.sizeDelta = new Vector2(570f, 171f);
        obj3.localScale = new Vector3(1.68f, 1f, 1f);
        TextMeshProUGUI component = obj2.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI textMeshProUGUI = Plugin.Get<TextMeshProUGUI>(gameObject.GetComponent<TacScreen>(), "timeDisplay");
        if (textMeshProUGUI)
        {
            component.font = textMeshProUGUI.font;
            component.color = textMeshProUGUI.color;
        }
        component.alignment = TextAlignmentOptions.TopLeft;
        component.enableAutoSizing = true;
        component.fontSizeMin = 12f;
        component.fontSizeMax = 25f;
        component.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        component.raycastTarget = false;
        component.text = "STORES";
        gameObject.AddComponent<MakoTacticalDisplay>().inventory = component;
        Plugin.Set(cockpit, "tacScreenUIPrefab", gameObject);
    }

    internal void Bind(Aircraft plane)
    {
        aircraft = plane;
        nextUpdate = 0f;
        Refresh(plane);
    }

    private void LateUpdate()
    {
        if ((bool)aircraft && !(Time.unscaledTime < nextUpdate))
        {
            nextUpdate = Time.unscaledTime + 0.2f;
            Refresh(aircraft);
        }
    }

    public void Refresh(Aircraft plane)
    {
        lines.Clear();
        lines.Append("STORES");
        foreach (WeaponStation weaponStation in plane.weaponStations)
        {
            if (weaponStation != null && (bool)weaponStation.WeaponInfo && !weaponStation.Cargo)
            {
                WeaponInfo weaponInfo = weaponStation.WeaponInfo;
                bool flag = (bool)plane.weaponManager && plane.weaponManager.currentWeaponStation == weaponStation;
                lines.Append(flag ? "\n> " : "\n   ").Append(string.IsNullOrEmpty(weaponInfo.shortName) ? weaponInfo.weaponName : weaponInfo.shortName);
                lines.Append("   ").Append(weaponStation.GetAmmoReadout());
            }
        }
        if (lines.Length == 6)
        {
            lines.Append("\n   EMPTY");
        }
        string text = lines.ToString();
        if (inventory.text != text)
        {
            inventory.text = text;
        }
    }
}
