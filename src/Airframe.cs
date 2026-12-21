using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PoeingPack;

internal static class Airframe
{
    private static Vector3 Point(string name, Vector3 original)
    {
        int num = ((!name.EndsWith("_L")) ? 1 : (-1));
        return ((name.EndsWith("_L") || name.EndsWith("_R")) ? name.Substring(0, name.Length - 2) : name) switch
        {
            "fuselage_F" => new Vector3(0f, 0f, 9f),
            "fuselage_FF" => new Vector3(0f, 0.15f, 23.5f),
            "cockpit" => new Vector3(0f, 3.8f, 27.7f),
            "nose" => new Vector3(0f, 0.05f, 32.15f),
            "fuselage_R" => new Vector3(0f, 0f, -12f),
            "tail" => new Vector3(0f, 1.3f, -24.5f),
            "wingroot" => new Vector3((float)num * 4.5f, -0.5f, -0.5f),
            "wing1" => new Vector3((float)num * 12.7f, -0.32f, -2.5f),
            "wing2" => new Vector3((float)num * 23.4f, 1f, -8.4f),
            "wingtip" => new Vector3((float)num * 31.4f, 2.4f, -12.1f),
            "aileron" => new Vector3((float)num * 26.2f, 1.26f, -12.3f),
            "flap" => new Vector3((float)num * 15.3f, -0.12f, -9.6f),
            "engines" => new Vector3((float)num * 11.7f, -3.43f, 8.73f),
            "intake" => new Vector3((float)num * 20.69f, -2.5f, -0.2f),
            "gearbay" => new Vector3((float)num * 3.1f, -3.86f, -4.8f),
            "elevator" => new Vector3((float)num * 6.6f, 1.65f, -26.25f),
            "nozzles" => new Vector3((float)num * 3f, -0.65f, -11f),
            "rudder" => new Vector3((float)num * 0.23f, 4.7f, -28.3f),
            _ => Vector3.Scale(original, new Vector3(1.13f, 1.2f, 2.2f)),
        };
    }

    internal static Dictionary<string, AeroPart> Fit(Aircraft ac, Model shape, bool eagle = false)
    {
        Transform root = ac.transform;
        Dictionary<string, AeroPart> dictionary = ac.GetComponentsInChildren<AeroPart>(includeInactive: true).ToDictionary((AeroPart p) => p.name);
        AeroPart component = ac.GetComponent<AeroPart>();
        dictionary.Remove(component.name);
        dictionary["FastBomber1"] = component;
        component.name = "FastBomber1";
        Dictionary<AeroPart, Vector3> dictionary2 = dictionary.Values.ToDictionary((AeroPart p) => p, (AeroPart p) => root.InverseTransformPoint(p.transform.position));
        float num = dictionary.Values.Sum((AeroPart p) => p.mass);
        float num2 = 166000f / num;
        AeroPart[] componentsInChildren = ac.GetComponentsInChildren<AeroPart>(includeInactive: true);
        foreach (AeroPart aeroPart in componentsInChildren)
        {
            if (aeroPart != component)
            {
                aeroPart.transform.position = root.TransformPoint(Point(aeroPart.name, dictionary2[aeroPart]));
            }
            aeroPart.mass *= num2;
            aeroPart.SetWingArea(aeroPart.WingArea * num2);
            aeroPart.dragArea *= num2;
            PartJoint[] joints = aeroPart.Joints;
            foreach (PartJoint partJoint in joints)
            {
                partJoint.breakForce *= num2 * 3f;
                partJoint.breakTorque *= num2 * 4f;
                partJoint.solverIterations = Math.Min(19, Math.Max(14, partJoint.solverIterations));
            }
        }
        FuelTank[] componentsInChildren2 = ac.GetComponentsInChildren<FuelTank>(includeInactive: true);
        foreach (FuelTank fuelTank in componentsInChildren2)
        {
            Plugin.Set(fuelTank, "fuelCapacity", fuelTank.FuelCapacity * num2);
        }
        SwingWingController[] componentsInChildren3 = ac.GetComponentsInChildren<SwingWingController>(includeInactive: true);
        for (int num5 = 0; num5 < componentsInChildren3.Length; num5++)
        {
            UnityEngine.Object.DestroyImmediate(componentsInChildren3[num5]);
        }
        string[] array = new string[2] { "_L", "_R" };
        foreach (string text in array)
        {
            dictionary["wing1" + text].Joints = new PartJoint[1]
            {
                new PartJoint
                {
                    connectedPart = dictionary["wingroot" + text],
                    breakForce = 53000000f,
                    breakTorque = 73000000f,
                    solverIterations = 18
                }
            };
            AeroPart aeroPart2 = dictionary["rudder" + text];
            if (aeroPart2.Joints.Length == 0)
            {
                aeroPart2.Joints = new PartJoint[1]
                {
                    new PartJoint
                    {
                        connectedPart = dictionary["tail"],
                        breakForce = 4000000f,
                        breakTorque = 5000000f,
                        solverIterations = 14
                    }
                };
            }
        }
        Structure.Fit(ac, dictionary);
        Fracture.Fit(dictionary);
        root.Find("gearhinge_F").position += root.TransformVector(new Vector3(0f, -2.65f, 15.7f));
        LandingGear[] componentsInChildren4 = ac.GetComponentsInChildren<LandingGear>(includeInactive: true);
        foreach (LandingGear o in componentsInChildren4)
        {
            Plugin.Set(o, "springRate", Plugin.Get<float>(o, "springRate") * num2);
            Plugin.Set(o, "dampingRate", Plugin.Get<float>(o, "dampingRate") * num2);
            Plugin.Set(o, "mass", Plugin.Get<float>(o, "mass") * num2);
        }
        Turbofan[] componentsInChildren5 = ac.GetComponentsInChildren<Turbofan>(includeInactive: true);
        foreach (Turbofan turbofan in componentsInChildren5)
        {
            int num6 = turbofan.name[turbofan.name.Length - 1] - 48;
            bool flag = num6 == 1 || num6 == 4;
            string text2 = ((num6 < 3) ? "_L" : "_R");
            AeroPart aeroPart3 = dictionary[(flag ? "intake" : "engines") + text2];
            turbofan.transform.SetParent(aeroPart3.transform, worldPositionStays: true);
            turbofan.transform.position = aeroPart3.transform.position;
            turbofan.staticThrust = 238000f;
            Plugin.Set(turbofan, "part", aeroPart3);
            Plugin.Set(turbofan, "throttleRemap", new Vector2(0f, 1f));
            Plugin.Set(turbofan, "thrustVectoring", Vector3.zero);
            Plugin.EmptyArray(turbofan, "vectoringTransforms");
            Plugin.Set(turbofan, "fuelConsumptionMax", Plugin.Get<float>(turbofan, "fuelConsumptionMax") * num2);
            foreach (object item in Plugin.Get<Array>(turbofan, "criticalParts"))
            {
                Plugin.Set(item, "part", aeroPart3);
            }
            JetNozzle[] array2 = Plugin.Get<JetNozzle[]>(turbofan, "nozzles");
            foreach (JetNozzle jetNozzle in array2)
            {
                jetNozzle.transform.SetParent(aeroPart3.transform, worldPositionStays: true);
                jetNozzle.transform.position = aeroPart3.transform.position + root.TransformVector(new Vector3(0f, 0f, -2.9f));
                Plugin.Set(jetNozzle, "part", aeroPart3);
                foreach (object item2 in Plugin.Get<Array>(jetNozzle, "afterburners"))
                {
                    Renderer renderer = Plugin.Get<Renderer>(item2, "flameRenderer");
                    if ((bool)renderer)
                    {
                        renderer.enabled = false;
                    }
                    AudioSource audioSource = Plugin.Get<AudioSource>(item2, "source");
                    if ((bool)audioSource)
                    {
                        audioSource.enabled = false;
                    }
                }
                Plugin.EmptyArray(jetNozzle, "afterburners");
                Plugin.Get<Transform>(jetNozzle, "thrustTransform").rotation = root.rotation;
            }
        }
        MeshFilter[] componentsInChildren6 = ac.GetComponentsInChildren<MeshFilter>(includeInactive: true);
        foreach (MeshFilter meshFilter in componentsInChildren6)
        {
            Renderer component2 = meshFilter.GetComponent<Renderer>();
            if ((bool)component2 && (bool)component2.sharedMaterial)
            {
                string name = component2.sharedMaterial.name;
                if (!name.Contains("parachute") && (!(name == "GroundSupportEquipment") || !(meshFilter.name == "chocks")))
                {
                    meshFilter.sharedMesh = null;
                }
            }
        }
        if (eagle)
        {
            Eagle.Fit(ac, shape, dictionary);
            return dictionary;
        }
        foreach (KeyValuePair<string, AeroPart> item3 in dictionary)
        {
            shape.FitPart(item3.Value, root, item3.Key);
        }
        CrewDoors.Fit(ac, shape, dictionary["fuselage_FF"]);
        Renderer renderer2 = shape.Install("$glass", root, dictionary["cockpit"].transform, "flight deck windows");
        renderer2.sharedMaterials = FlightDeck.WindshieldMaterials(renderer2.sharedMaterial);
        shape.Install("$windshieldFrame", root, dictionary["cockpit"].transform, "flight deck window surround");
        shape.BindDamage(dictionary["cockpit"], "$glass", root, renderer2);
        shape.FitMechanisms(ac, dictionary);
        Plugin.Set(ac, "exteriorRenderers", Plugin.Get<Renderer[]>(ac, "exteriorRenderers").Concat(shape.Exterior.Where((Renderer r) => r.name.Contains("internal frames") || r.name == "YAL-1 inner skin cockpit")).ToArray());
        TransportGear.Install(ac, shape, dictionary["fuselage_FF"]);
        shape.FitLights(ac);
        FlareEjector[] componentsInChildren7 = ac.GetComponentsInChildren<FlareEjector>(includeInactive: true);
        for (int num7 = 0; num7 < componentsInChildren7.Length; num7++)
        {
            componentsInChildren7[num7].ammo = 256 / componentsInChildren7.Length + ((num7 < 256 % componentsInChildren7.Length) ? 1 : 0);
        }
        FlightDeck.Fit(ac);
        LODGroup[] componentsInChildren8 = ac.GetComponentsInChildren<LODGroup>(includeInactive: true);
        foreach (LODGroup lODGroup in componentsInChildren8)
        {
            LOD[] lODs = lODGroup.GetLODs();
            for (int num8 = 0; num8 < lODs.Length; num8++)
            {
                lODs[num8].renderers = lODs[num8].renderers.Concat(shape.Exterior).Distinct().ToArray();
            }
            lODGroup.SetLODs(lODs);
            lODGroup.RecalculateBounds();
        }
        return dictionary;
    }
}
