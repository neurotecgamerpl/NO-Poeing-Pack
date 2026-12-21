using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

internal static class PackDamage
{
    internal static void Fit(Dictionary<string, AeroPart> sections, AircraftDefinition donor)
    {
        Dictionary<string, AeroPart> dictionary = donor.unitPrefab.GetComponentsInChildren<AeroPart>(includeInactive: true).ToDictionary((AeroPart part) => part.name);
        foreach (KeyValuePair<string, AeroPart> section in sections)
        {
            string key = section.Key;
            if (!dictionary.TryGetValue(key, out var value))
            {
                string text = (key.EndsWith("_R") ? "_R" : "_L");
                string key2 = (key.StartsWith("pylon") ? ("intake" + text) : (key.StartsWith("stabilizer") ? ("elevator" + text) : "tail"));
                value = dictionary[key2];
            }
            AeroPart value2 = section.Value;
            Plugin.Set(value2, "armorProperties", JsonUtility.FromJson<ArmorProperties>(JsonUtility.ToJson(value.GetArmorProperties())));
            Plugin.Set(value2, "structuralThreshold", value.GetStructuralThreshold());
            Plugin.Set(value2, "integrityThreshold", Plugin.Get<float>(value, "integrityThreshold"));
        }
    }
}
